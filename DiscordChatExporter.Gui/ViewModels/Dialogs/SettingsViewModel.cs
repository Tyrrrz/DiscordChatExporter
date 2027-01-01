using System;
using System.Collections.Generic;
using DiscordChatExporter.Core.Discord;
using DiscordChatExporter.Gui.Framework;
using DiscordChatExporter.Gui.Localization;
using DiscordChatExporter.Gui.Models;
using DiscordChatExporter.Gui.Services;
using PowerKit;
using PowerKit.Extensions;

namespace DiscordChatExporter.Gui.ViewModels.Dialogs;

public class SettingsViewModel : DialogViewModelBase
{
    private readonly SettingsService _settingsService;

    private readonly IDisposable _eventSubscription;

    public SettingsViewModel(
        SettingsService settingsService,
        LocalizationManager localizationManager
    )
    {
        _settingsService = settingsService;
        LocalizationManager = localizationManager;

        _eventSubscription = Disposable.Merge(
            _settingsService.WatchAllProperties(OnAllPropertiesChanged)
        );
    }

    public LocalizationManager LocalizationManager { get; }

    public IReadOnlyList<ThemeVariant> AvailableThemes { get; } = Enum.GetValues<ThemeVariant>();

    public ThemeVariant Theme
    {
        get => _settingsService.Theme;
        set => _settingsService.Theme = value;
    }

    public IReadOnlyList<Language> AvailableLanguages { get; } = Enum.GetValues<Language>();

    public Language Language
    {
        get => _settingsService.Language;
        set => _settingsService.Language = value;
    }

    public bool IsAutoUpdateAvailable { get; } =
        OperatingSystem.IsWindows() && StartOptions.Current.IsAutoUpdateAllowed;

    public bool IsAutoUpdateEnabled
    {
        get => _settingsService.IsAutoUpdateEnabled;
        set => _settingsService.IsAutoUpdateEnabled = value;
    }

    public bool IsTokenPersisted
    {
        get => _settingsService.IsTokenPersisted;
        set => _settingsService.IsTokenPersisted = value;
    }

    public IReadOnlyList<RateLimitPreference> AvailableRateLimitPreferences { get; } =
        Enum.GetValues<RateLimitPreference>();

    public RateLimitPreference RateLimitPreference
    {
        get => _settingsService.RateLimitPreference;
        set => _settingsService.RateLimitPreference = value;
    }

    public IReadOnlyList<ThreadInclusionMode> AvailableThreadInclusionModes { get; } =
        Enum.GetValues<ThreadInclusionMode>();

    public ThreadInclusionMode ThreadInclusionMode
    {
        get => _settingsService.ThreadInclusionMode;
        set => _settingsService.ThreadInclusionMode = value;
    }

    // These items have to be non-nullable because Avalonia ComboBox doesn't allow a null value to be selected
    public IReadOnlyList<string> AvailableLocales { get; } =
    [
        // Current locale (maps to null downstream)
        "",
        // Locales supported by the Discord app
        "da-DK",
        "de-DE",
        "en-GB",
        "en-US",
        "es-ES",
        "fr-FR",
        "hr-HR",
        "it-IT",
        "lt-LT",
        "hu-HU",
        "nl-NL",
        "no-NO",
        "pl-PL",
        "pt-BR",
        "ro-RO",
        "fi-FI",
        "sv-SE",
        "vi-VN",
        "tr-TR",
        "cs-CZ",
        "el-GR",
        "bg-BG",
        "ru-RU",
        "uk-UA",
        "th-TH",
        "zh-CN",
        "ja-JP",
        "zh-TW",
        "ko-KR",
    ];

    // This has to be non-nullable because Avalonia ComboBox doesn't allow a null value to be selected
    public string Locale
    {
        get => _settingsService.Locale ?? "";
        // Important to reduce empty strings to nulls, because empty strings don't correspond to valid cultures
        set => _settingsService.Locale = value.NullIfWhiteSpace();
    }

    public bool IsUtcNormalizationEnabled
    {
        get => _settingsService.IsUtcNormalizationEnabled;
        set => _settingsService.IsUtcNormalizationEnabled = value;
    }

    public int ParallelLimit
    {
        get => _settingsService.ParallelLimit;
        set => _settingsService.ParallelLimit = Math.Clamp(value, 1, 10);
    }

    public IReadOnlyList<string> AvailableHeaderPresets { get; } =
    ["None", "Chrome (Windows)", "Firefox (Windows)", "Safari (macOS)", "Custom"];

    public string HeaderPreset
    {
        get => _settingsService.HeaderPreset;
        set
        {
            if (_settingsService.HeaderPreset == value)
                return;

            _settingsService.HeaderPreset = value;

            var defaultLocale = string.IsNullOrWhiteSpace(_settingsService.Locale)
                ? "en-US"
                : _settingsService.Locale;

            switch (value)
            {
                case "None":
                    _settingsService.UserAgent = null;
                    _settingsService.SuperProperties = null;
                    _settingsService.DiscordLocale = null;
                    _settingsService.Referer = null;
                    break;

                case "Chrome (Windows)":
                    _settingsService.UserAgent =
                        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/134.0.0.0 Safari/537.36";
                    _settingsService.DiscordLocale = defaultLocale;
                    _settingsService.Referer = "https://discord.com/channels/@me";
                    break;

                case "Firefox (Windows)":
                    _settingsService.UserAgent =
                        "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:136.0) Gecko/20100101 Firefox/136.0";
                    _settingsService.DiscordLocale = defaultLocale;
                    _settingsService.Referer = "https://discord.com/channels/@me";
                    break;

                case "Safari (macOS)":
                    _settingsService.UserAgent =
                        "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.3 Safari/605.1.15";
                    _settingsService.DiscordLocale = defaultLocale;
                    _settingsService.Referer = "https://discord.com/channels/@me";
                    break;
            }
        }
    }

    public string UserAgent
    {
        get => _settingsService.UserAgent ?? "";
        set
        {
            _settingsService.UserAgent = value.NullIfWhiteSpace();
            if (_settingsService.HeaderPreset != "Custom")
                _settingsService.HeaderPreset = "Custom";
        }
    }

    public string SuperProperties
    {
        get => _settingsService.SuperProperties ?? "";
        set
        {
            _settingsService.SuperProperties = value.NullIfWhiteSpace();
            if (_settingsService.HeaderPreset != "Custom")
                _settingsService.HeaderPreset = "Custom";
        }
    }

    public string DiscordLocale
    {
        get => _settingsService.DiscordLocale ?? "";
        set
        {
            _settingsService.DiscordLocale = value.NullIfWhiteSpace();
            if (_settingsService.HeaderPreset != "Custom")
                _settingsService.HeaderPreset = "Custom";
        }
    }

    public string Referer
    {
        get => _settingsService.Referer ?? "";
        set
        {
            _settingsService.Referer = value.NullIfWhiteSpace();
            if (_settingsService.HeaderPreset != "Custom")
                _settingsService.HeaderPreset = "Custom";
        }
    }

    public int MinRequestDelayMs
    {
        get => _settingsService.MinRequestDelayMs;
        set
        {
            var clamped = Math.Clamp(value, 0, 60_000);
            _settingsService.MinRequestDelayMs = clamped;
            if (_settingsService.MaxRequestDelayMs < clamped)
                _settingsService.MaxRequestDelayMs = clamped;
        }
    }

    public int MaxRequestDelayMs
    {
        get => _settingsService.MaxRequestDelayMs;
        set
        {
            var clamped = Math.Clamp(value, 0, 60_000);
            _settingsService.MaxRequestDelayMs = clamped;
            if (_settingsService.MinRequestDelayMs > clamped)
                _settingsService.MinRequestDelayMs = clamped;
        }
    }

    public bool DeferAssetDownloads
    {
        get => _settingsService.DeferAssetDownloads;
        set => _settingsService.DeferAssetDownloads = value;
    }

    public bool ResolveMembers
    {
        get => _settingsService.ResolveMembers;
        set => _settingsService.ResolveMembers = value;
    }

    public bool ResolveThreadStarterMessages
    {
        get => _settingsService.ResolveThreadStarterMessages;
        set => _settingsService.ResolveThreadStarterMessages = value;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _eventSubscription.Dispose();
        }

        base.Dispose(disposing);
    }
}
