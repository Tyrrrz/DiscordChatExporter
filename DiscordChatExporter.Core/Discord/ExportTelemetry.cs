using System;
using System.Threading;

namespace DiscordChatExporter.Core.Discord;

public sealed class ExportTelemetry
{
    private long _apiRequests;
    private long _mediaRequests;
    private long _rateLimitWaits;
    private long _bytesSent;
    private long _bytesReceived;
    private long _bytesSaved;

    public long ApiRequests => Interlocked.Read(ref _apiRequests);

    public long MediaRequests => Interlocked.Read(ref _mediaRequests);

    public long TotalRequests => ApiRequests + MediaRequests;

    public long RateLimitWaits => Interlocked.Read(ref _rateLimitWaits);

    public long BytesSent => Interlocked.Read(ref _bytesSent);

    public long BytesReceived => Interlocked.Read(ref _bytesReceived);

    public long BytesSaved => Interlocked.Read(ref _bytesSaved);

    public Action<string>? OnLog { get; set; }

    public void RecordRequest(bool isMedia, long estimatedBytesSent)
    {
        if (isMedia)
            Interlocked.Increment(ref _mediaRequests);
        else
            Interlocked.Increment(ref _apiRequests);

        if (estimatedBytesSent > 0)
            Interlocked.Add(ref _bytesSent, estimatedBytesSent);
    }

    public void RecordBytesReceived(long bytes)
    {
        if (bytes > 0)
            Interlocked.Add(ref _bytesReceived, bytes);
    }

    public void RecordBytesSaved(long bytes)
    {
        if (bytes > 0)
            Interlocked.Add(ref _bytesSaved, bytes);
    }

    public void RecordRateLimitWait() => Interlocked.Increment(ref _rateLimitWaits);

    public void Log(string message) => OnLog?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";

        string[] units = ["KB", "MB", "GB", "TB"];
        double value = bytes;
        var unitIndex = -1;

        while (value >= 1024 && unitIndex < units.Length - 1)
        {
            value /= 1024;
            unitIndex++;
        }

        return $"{value:0.##} {units[unitIndex]}";
    }
}
