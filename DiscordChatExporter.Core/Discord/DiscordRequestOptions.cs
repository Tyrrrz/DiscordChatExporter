using System;
using System.Net.Http;

namespace DiscordChatExporter.Core.Discord;

public sealed class DiscordRequestOptions
{
    public static DiscordRequestOptions Default { get; } = new();

    public string? UserAgent { get; init; }

    public string? SuperProperties { get; init; }

    public string? DiscordLocale { get; init; }

    public string? Referer { get; init; }

    public int MinRequestDelayMs { get; init; }

    public int MaxRequestDelayMs { get; init; }

    public bool DeferAssetDownloads { get; init; }

    public bool ResolveMembers { get; init; } = true;

    public bool ResolveThreadStarterMessages { get; init; } = true;

    public void ApplyTo(HttpRequestMessage request, bool includeDiscordHeaders = true)
    {
        if (!string.IsNullOrWhiteSpace(UserAgent))
        {
            request.Headers.Remove("User-Agent");
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        }

        if (!string.IsNullOrWhiteSpace(Referer))
        {
            request.Headers.Remove("Referer");
            request.Headers.TryAddWithoutValidation("Referer", Referer);
        }

        if (includeDiscordHeaders)
        {
            if (!string.IsNullOrWhiteSpace(SuperProperties))
            {
                request.Headers.Remove("X-Super-Properties");
                request.Headers.TryAddWithoutValidation("X-Super-Properties", SuperProperties);
            }

            if (!string.IsNullOrWhiteSpace(DiscordLocale))
            {
                request.Headers.Remove("X-Discord-Locale");
                request.Headers.TryAddWithoutValidation("X-Discord-Locale", DiscordLocale);
            }
        }
    }

    public TimeSpan GetNextDelay()
    {
        var min = Math.Max(0, MinRequestDelayMs);
        var max = Math.Max(min, MaxRequestDelayMs);

        if (max <= 0)
            return TimeSpan.Zero;

        var delayMs = min == max ? min : Random.Shared.Next(min, max + 1);
        return TimeSpan.FromMilliseconds(delayMs);
    }
}
