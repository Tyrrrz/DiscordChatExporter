using System.Collections.Generic;
using System.Text.Json.Serialization;
using Cogwheel;
using CommunityToolkit.Mvvm.ComponentModel;
using DiscordChatExporter.Core.Discord;
using DiscordChatExporter.Core.Exporting;
using DiscordChatExporter.Gui.Framework;
using DiscordChatExporter.Gui.Localization;
using DiscordChatExporter.Gui.Models;

namespace DiscordChatExporter.Gui.Services;

[ObservableObject]
public partial class SettingsService()
    : SettingsBase(StartOptions.Current.SettingsPath, SettingsSerializerContext.Default)
{
    [ObservableProperty]
    public partial bool IsUkraineSupportMessageEnabled { get; set; } = true;

    [ObservableProperty]
    public partial ThemeVariant Theme { get; set; }

    [ObservableProperty]
    public partial Language Language { get; set; }

    [ObservableProperty]
    public partial bool IsAutoUpdateEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool IsTokenPersisted { get; set; } = true;

    [ObservableProperty]
    public partial RateLimitPreference RateLimitPreference { get; set; } =
        RateLimitPreference.RespectAll;

    [ObservableProperty]
    public partial ThreadInclusionMode ThreadInclusionMode { get; set; }

    [ObservableProperty]
    public partial string? Locale { get; set; }

    [ObservableProperty]
    public partial bool IsUtcNormalizationEnabled { get; set; }

    [ObservableProperty]
    public partial int ParallelLimit { get; set; } = 1;

    [ObservableProperty]
    public partial string HeaderPreset { get; set; } = "None";

    [ObservableProperty]
    public partial string? UserAgent { get; set; }

    [ObservableProperty]
    public partial string? SuperProperties { get; set; }

    [ObservableProperty]
    public partial string? DiscordLocale { get; set; }

    [ObservableProperty]
    public partial string? Referer { get; set; }

    [ObservableProperty]
    public partial int MinRequestDelayMs { get; set; }

    [ObservableProperty]
    public partial int MaxRequestDelayMs { get; set; }

    [ObservableProperty]
    public partial bool DeferAssetDownloads { get; set; }

    [ObservableProperty]
    public partial bool ResolveMembers { get; set; } = true;

    [ObservableProperty]
    public partial bool ResolveThreadStarterMessages { get; set; } = true;

    [ObservableProperty]
    [JsonConverter(typeof(TokenEncryptionConverter))]
    public partial string? LastToken { get; set; }

    [ObservableProperty]
    public partial List<SavedAccount> SavedAccounts { get; set; } = [];

    [ObservableProperty]
    public partial ExportFormat LastExportFormat { get; set; } = ExportFormat.HtmlDark;

    [ObservableProperty]
    public partial string? LastPartitionLimitValue { get; set; }

    [ObservableProperty]
    public partial string? LastMessageFilterValue { get; set; }

    [ObservableProperty]
    public partial bool LastIsReverseMessageOrder { get; set; }

    [ObservableProperty]
    public partial bool LastShouldFormatMarkdown { get; set; } = true;

    [ObservableProperty]
    public partial bool LastShouldDownloadAssets { get; set; }

    [ObservableProperty]
    public partial bool LastShouldReuseAssets { get; set; }

    [ObservableProperty]
    public partial string? LastAssetsDirPath { get; set; }

    public override void Save()
    {
        // Clear tokens if they are not supposed to be persisted
        var lastToken = LastToken;
        var savedAccounts = SavedAccounts;
        if (!IsTokenPersisted)
        {
            LastToken = null;
            SavedAccounts = [];
        }

        base.Save();

        LastToken = lastToken;
        SavedAccounts = savedAccounts;
    }
}

public partial class SettingsService
{
    [JsonSerializable(typeof(SettingsService))]
    [JsonSourceGenerationOptions(UseStringEnumConverter = true)]
    private partial class SettingsSerializerContext : JsonSerializerContext;
}
