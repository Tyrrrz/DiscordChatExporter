using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using AsyncKeyedLock;
using DiscordChatExporter.Core.Discord;
using DiscordChatExporter.Core.Utils;
using PowerKit.Extensions;

namespace DiscordChatExporter.Core.Exporting;

internal partial class ExportAssetDownloader(string workingDirPath, bool reuse)
{
    private static readonly AsyncKeyedLocker<string> Locker = new();

    // File paths of the previously downloaded assets
    private readonly Dictionary<string, string> _previousPathsByUrl = new(StringComparer.Ordinal);

    public string GetTargetFilePath(string url) =>
        Path.Combine(workingDirPath, GetFileNameFromUrl(url));

    public async ValueTask<string> DownloadAsync(
        string url,
        DiscordRequestOptions? requestOptions = null,
        ExportTelemetry? telemetry = null,
        CancellationToken cancellationToken = default
    )
    {
        var fileName = GetFileNameFromUrl(url);
        var filePath = Path.Combine(workingDirPath, fileName);

        using var _ = await Locker.LockAsync(filePath, cancellationToken);

        if (_previousPathsByUrl.TryGetValue(url, out var cachedFilePath))
            return cachedFilePath;

        // Reuse existing files if we're allowed to
        if (reuse && File.Exists(filePath))
        {
            telemetry?.Log($"MEDIA REUSE {fileName}");
            return _previousPathsByUrl[url] = filePath;
        }

        // Check for a file cached by the legacy naming scheme (5-char hash) and rename it
        // to the new naming scheme to preserve backwards compatibility with existing exports.
        // This will catch both the 5-char lowercase hash and the 5-char uppercase hash variants.
        if (reuse)
        {
            var legacyFileNames = GetLegacyFileNamesFromUrl(url);
            foreach (var legacyFileName in legacyFileNames)
            {
                var legacyFilePath = Path.Combine(workingDirPath, legacyFileName);
                if (File.Exists(legacyFilePath))
                {
                    // Overwrite in case the destination file was created concurrently between our
                    // earlier existence check and this move operation
                    try
                    {
                        File.Move(legacyFilePath, filePath, true);
                        return _previousPathsByUrl[url] = filePath;
                    }
                    catch (IOException)
                    {
                        // The legacy file was moved or deleted concurrently or something else happened.
                        // Upgrading old files is not crucial, so we can just move on.
                    }
                }
            }
        }

        Directory.CreateDirectory(workingDirPath);

        await Http.ResiliencePipeline.ExecuteAsync(
            async innerCancellationToken =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                requestOptions?.ApplyTo(request, includeDiscordHeaders: false);

                telemetry?.RecordRequest(isMedia: true, url.Length + 64);
                telemetry?.Log($"MEDIA GET {fileName}");

                // Download the file
                using var response = await Http.Client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    innerCancellationToken
                );

                response.EnsureSuccessStatusCode();

                await using var input = await response.Content.ReadAsStreamAsync(
                    innerCancellationToken
                );
                await using var output = File.Create(filePath);

                if (telemetry is null)
                {
                    await input.CopyToAsync(output, innerCancellationToken);
                }
                else
                {
                    var buffer = new byte[81920];
                    int read;
                    long total = 0;
                    while ((read = await input.ReadAsync(buffer, innerCancellationToken)) > 0)
                    {
                        await output.WriteAsync(buffer.AsMemory(0, read), innerCancellationToken);
                        total += read;
                    }

                    telemetry.RecordBytesReceived(total);
                    telemetry.RecordBytesSaved(total);
                    telemetry.Log($"MEDIA SAVED {fileName} ({ExportTelemetry.FormatBytes(total)})");
                }
            },
            cancellationToken
        );

        return _previousPathsByUrl[url] = filePath;
    }
}

internal partial class ExportAssetDownloader
{
    private static string NormalizeUrl(string url)
    {
        // Remove signature parameters from Discord CDN/media URLs to normalize them
        var uri = new Uri(url);

        if (
            !string.Equals(uri.Host, "cdn.discordapp.com", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(uri.Host, "media.discordapp.net", StringComparison.OrdinalIgnoreCase)
        )
        {
            return url;
        }

        var query = HttpUtility.ParseQueryString(uri.Query);
        query.Remove("ex");
        query.Remove("is");
        query.Remove("hm");

        return uri.GetLeftPart(UriPartial.Path) + query;
    }

    private static string GetFileNameFromUrl(string url, string urlHash)
    {
        // Try to extract the file name from URL
        var fileName = new Uri(url, UriKind.RelativeOrAbsolute).TryGetFileName();

        // If it's not there, just use the URL hash as the file name
        if (string.IsNullOrWhiteSpace(fileName))
            return urlHash;

        // Otherwise, use the original file name but inject the hash in the middle
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        var fileExtension = Path.GetExtension(fileName);

        // Probably not a file extension, just a dot in a long file name
        // https://github.com/Tyrrrz/DiscordChatExporter/pull/812
        if (fileExtension.Length > 41)
        {
            fileNameWithoutExtension = fileName;
            fileExtension = "";
        }

        return Path.EscapeFileName(
            fileNameWithoutExtension.Truncate(42) + '-' + urlHash + fileExtension
        );
    }

    private static string GetFileNameFromUrl(string url) =>
        GetFileNameFromUrl(
            url,
            // 16 chars = 64 bits, reaches 1% collision probability at ~609 million files
            SHA256
                .HashData(Encoding.UTF8.GetBytes(NormalizeUrl(url)))
                .Pipe(Convert.ToHexStringLower)
                .Truncate(16)
        );

    // Legacy naming used a 5-char hash, kept for backwards compatibility with existing exports
    private static IReadOnlyList<string> GetLegacyFileNamesFromUrl(string url)
    {
        var hashData = SHA256.HashData(Encoding.UTF8.GetBytes(NormalizeUrl(url)));

        return
        [
            // Lowercase variant (introduced in 2.46.1)
            GetFileNameFromUrl(url, Convert.ToHexStringLower(hashData).Truncate(5)),
            // Uppercase variant (original)
            GetFileNameFromUrl(url, Convert.ToHexString(hashData).Truncate(5)),
        ];
    }
}
