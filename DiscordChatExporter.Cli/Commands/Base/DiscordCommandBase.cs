using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using CliFx;
using CliFx.Binding;
using CliFx.Infrastructure;
using DiscordChatExporter.Core.Discord;
using DiscordChatExporter.Core.Utils;

namespace DiscordChatExporter.Cli.Commands.Base;

public abstract class DiscordCommandBase : ICommand
{
    [CommandOption(
        "token",
        't',
        EnvironmentVariable = "DISCORD_TOKEN",
        Description = "Authentication token."
    )]
    public required string Token { get; set; }

    [CommandOption(
        "bot",
        'b',
        EnvironmentVariable = "DISCORD_TOKEN_BOT",
        Description = "This option doesn't do anything. Kept for backwards compatibility."
    )]
    public bool IsBotToken { get; set; } = false;

    [CommandOption(
        "respect-rate-limits",
        Description = "Whether to respect advisory rate limits. "
            + "If disabled, only hard rate limits (i.e., 429 responses) will be respected."
    )]
    public bool ShouldRespectRateLimits { get; set; } = true;

    [CommandOption(
        "user-agent",
        Description = "Custom User-Agent header to send with API and media requests."
    )]
    public string? UserAgent { get; set; }

    [CommandOption(
        "super-properties",
        Description = "Custom X-Super-Properties header to send with user-token API requests."
    )]
    public string? SuperProperties { get; set; }

    [CommandOption(
        "discord-locale",
        Description = "Custom X-Discord-Locale header to send with user-token API requests."
    )]
    public string? DiscordLocale { get; set; }

    [CommandOption(
        "referer",
        Description = "Custom Referer header to send with API and media requests."
    )]
    public string? Referer { get; set; }

    [CommandOption(
        "min-delay",
        Description = "Minimum delay (in milliseconds) between consecutive requests."
    )]
    public int MinRequestDelayMs { get; set; }

    [CommandOption(
        "max-delay",
        Description = "Maximum delay (in milliseconds) between consecutive requests. "
            + "A random delay between min-delay and max-delay is applied to add jitter."
    )]
    public int MaxRequestDelayMs { get; set; }

    [CommandOption(
        "shuffle-media",
        Description = "Defer media/asset downloads until after message fetching finishes and download them in shuffled order."
    )]
    public bool DeferAssetDownloads { get; set; }

    [CommandOption(
        "skip-members",
        Description = "Skip per-user guild member and user profile API lookups to reduce request bursts."
    )]
    public bool SkipMembers { get; set; }

    [CommandOption(
        "skip-thread-starters",
        Description = "Skip extra API lookups for thread starter message contents to reduce request bursts."
    )]
    public bool SkipThreadStarters { get; set; }

    [field: AllowNull, MaybeNull]
    protected DiscordClient Discord =>
        field ??= new DiscordClient(
            Token,
            ShouldRespectRateLimits
                ? RateLimitPreference.RespectAll
                : RateLimitPreference.IgnoreAll,
            new DiscordRequestOptions
            {
                UserAgent = UserAgent,
                SuperProperties = SuperProperties,
                DiscordLocale = DiscordLocale,
                Referer = Referer,
                MinRequestDelayMs = MinRequestDelayMs,
                MaxRequestDelayMs = MaxRequestDelayMs,
                DeferAssetDownloads = DeferAssetDownloads,
                ResolveMembers = !SkipMembers,
                ResolveThreadStarterMessages = !SkipThreadStarters,
            }
        );

    public virtual ValueTask ExecuteAsync(IConsole console)
    {
#pragma warning disable CS0618
        // Warn if the bot option is used
        if (IsBotToken)
        {
            using (console.WithForegroundColor(ConsoleColor.DarkYellow))
            {
                console.Error.WriteLine(
                    "Warning: The --bot option is deprecated and should not be used. "
                        + "The token type is now inferred automatically. "
                        + "Please update your workflows as this option may be completely removed in a future version."
                );
            }
        }
#pragma warning restore CS0618

        // Note about interactivity for Docker
        if (console.IsOutputRedirected && Docker.IsRunningInContainer)
        {
            console.Error.WriteLine(
                "Note: Output streams are redirected, rich console interactions are disabled. "
                    + "If you are running this command in Docker, consider allocating a pseudo-terminal for better user experience (docker run -it ...)."
            );
        }

        return default;
    }
}
