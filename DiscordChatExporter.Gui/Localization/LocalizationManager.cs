using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using DiscordChatExporter.Gui.Services;
using PowerKit;
using PowerKit.Extensions;

namespace DiscordChatExporter.Gui.Localization;

public partial class LocalizationManager : ObservableObject, IDisposable
{
    private readonly IDisposable _eventSubscription;

    public LocalizationManager(SettingsService settingsService)
    {
        _eventSubscription = Disposable.Merge(
            settingsService.WatchProperty(o => o.Language, v => Language = v, true),
            this.WatchProperty(
                o => o.Language,
                _ =>
                {
                    foreach (var propertyName in EnglishLocalization.Keys)
                        OnPropertyChanged(propertyName);
                }
            )
        );
    }

    [ObservableProperty]
    public partial Language Language { get; set; } = Language.System;

    private string Get([CallerMemberName] string? key = null)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var localization = Language switch
        {
            Language.System =>
                CultureInfo.CurrentUICulture.ThreeLetterISOLanguageName.ToLowerInvariant() switch
                {
                    "ukr" => UkrainianLocalization,
                    "deu" => GermanLocalization,
                    "fra" => FrenchLocalization,
                    "spa" => SpanishLocalization,
                    _ => EnglishLocalization,
                },
            Language.Ukrainian => UkrainianLocalization,
            Language.German => GermanLocalization,
            Language.French => FrenchLocalization,
            Language.Spanish => SpanishLocalization,
            _ => EnglishLocalization,
        };

        if (
            localization.TryGetValue(key, out var value)
            // English is used as a fallback
            || EnglishLocalization.TryGetValue(key, out value)
        )
        {
            return value;
        }

        return $"Missing localization for '{key}'";
    }

    public void Dispose() => _eventSubscription.Dispose();
}

public partial class LocalizationManager
{
    // ---- Dashboard ----

    public string PullGuildsTooltip => Get();
    public string SettingsTooltip => Get();
    public string LastMessageSentTooltip => Get();
    public string TokenPlaceholderText => Get();
    public string SavedAccountsPlaceholder => Get();
    public string SavedAccountsTooltip => Get();
    public string RemoveSavedAccountTooltip => Get();

    // Token instructions (personal account)
    public string TokenPersonalHeader => Get();
    public string TokenPersonalTosWarning => Get();
    public string Edition => Get();
    public string TokenPersonalInstructions => Get();

    // Token instructions (bot)
    public string TokenBotHeader => Get();
    public string TokenBotInstructions => Get();
    public string TokenHelpText => Get();

    // ---- Settings ----

    public string SettingsTitle => Get();
    public string ThemeLabel => Get();
    public string ThemeTooltip => Get();
    public string LanguageLabel => Get();
    public string LanguageTooltip => Get();
    public string AutoUpdateLabel => Get();
    public string AutoUpdateTooltip => Get();
    public string PersistTokenLabel => Get();
    public string PersistTokenTooltip => Get();
    public string RateLimitPreferenceLabel => Get();
    public string RateLimitPreferenceTooltip => Get();
    public string ShowThreadsLabel => Get();
    public string ShowThreadsTooltip => Get();
    public string LocaleLabel => Get();
    public string LocaleTooltip => Get();
    public string NormalizeToUtcLabel => Get();
    public string NormalizeToUtcTooltip => Get();
    public string ParallelLimitLabel => Get();
    public string ParallelLimitTooltip => Get();
    public string RequestHardeningHeader => Get();
    public string HeaderPresetLabel => Get();
    public string HeaderPresetTooltip => Get();
    public string UserAgentLabel => Get();
    public string UserAgentTooltip => Get();
    public string SuperPropertiesLabel => Get();
    public string SuperPropertiesTooltip => Get();
    public string DiscordLocaleLabel => Get();
    public string DiscordLocaleTooltip => Get();
    public string RefererLabel => Get();
    public string RefererTooltip => Get();
    public string MinRequestDelayLabel => Get();
    public string MinRequestDelayTooltip => Get();
    public string MaxRequestDelayLabel => Get();
    public string MaxRequestDelayTooltip => Get();
    public string DeferAssetDownloadsLabel => Get();
    public string DeferAssetDownloadsTooltip => Get();
    public string ResolveMembersLabel => Get();
    public string ResolveMembersTooltip => Get();
    public string ResolveThreadStartersLabel => Get();
    public string ResolveThreadStartersTooltip => Get();

    // ---- Export Setup ----

    public string ChannelsSelectedText => Get();
    public string OutputPathLabel => Get();
    public string OutputPathTooltip => Get();
    public string FormatLabel => Get();
    public string FormatTooltip => Get();
    public string AfterDateLabel => Get();
    public string AfterDateTooltip => Get();
    public string BeforeDateLabel => Get();
    public string BeforeDateTooltip => Get();
    public string AfterTimeLabel => Get();
    public string AfterTimeTooltip => Get();
    public string BeforeTimeLabel => Get();
    public string BeforeTimeTooltip => Get();
    public string PartitionLimitLabel => Get();
    public string PartitionLimitTooltip => Get();
    public string MessageFilterLabel => Get();
    public string MessageFilterTooltip => Get();
    public string ReverseMessageOrderLabel => Get();
    public string ReverseMessageOrderTooltip => Get();
    public string FormatMarkdownLabel => Get();
    public string FormatMarkdownTooltip => Get();
    public string DownloadAssetsLabel => Get();
    public string DownloadAssetsTooltip => Get();
    public string ReuseAssetsLabel => Get();
    public string ReuseAssetsTooltip => Get();
    public string AssetsDirPathLabel => Get();
    public string AssetsDirPathTooltip => Get();
    public string AdvancedOptionsTooltip => Get();
    public string ExportButton => Get();

    // ---- Common buttons ----

    public string CloseButton => Get();
    public string CancelButton => Get();

    // ---- Dialog messages ----

    public string UkraineSupportTitle => Get();
    public string UkraineSupportMessage => Get();
    public string LearnMoreButton => Get();
    public string UnstableBuildTitle => Get();
    public string UnstableBuildMessage => Get();
    public string SeeReleasesButton => Get();
    public string UpdateDownloadingMessage => Get();
    public string UpdateReadyMessage => Get();
    public string UpdateInstallNowButton => Get();
    public string UpdateFailedMessage => Get();
    public string ErrorPullingGuildsTitle => Get();
    public string ErrorPullingChannelsTitle => Get();
    public string ErrorExportingTitle => Get();
    public string SuccessfulExportMessage => Get();
}
