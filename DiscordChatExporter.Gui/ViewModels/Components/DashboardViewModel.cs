using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordChatExporter.Core.Discord;
using DiscordChatExporter.Core.Discord.Data;
using DiscordChatExporter.Core.Exceptions;
using DiscordChatExporter.Core.Exporting;
using DiscordChatExporter.Core.Utils;
using DiscordChatExporter.Gui.Framework;
using DiscordChatExporter.Gui.Localization;
using DiscordChatExporter.Gui.Models;
using DiscordChatExporter.Gui.Services;
using Gress;
using Gress.Completable;
using PowerKit;
using PowerKit.Extensions;

namespace DiscordChatExporter.Gui.ViewModels.Components;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly ViewModelManager _viewModelManager;
    private readonly SnackbarManager _snackbarManager;
    private readonly DialogManager _dialogManager;
    private readonly SettingsService _settingsService;

    private readonly IDisposable _eventSubscription;
    private readonly AutoResetProgressMuxer _progressMuxer;

    private DiscordClient? _discord;
    private bool _isSyncingSelectedAccount;

    public DashboardViewModel(
        ViewModelManager viewModelManager,
        DialogManager dialogManager,
        SnackbarManager snackbarManager,
        SettingsService settingsService,
        LocalizationManager localizationManager
    )
    {
        _viewModelManager = viewModelManager;
        _dialogManager = dialogManager;
        _snackbarManager = snackbarManager;
        _settingsService = settingsService;
        LocalizationManager = localizationManager;

        _progressMuxer = Progress.CreateMuxer().WithAutoReset();

        _eventSubscription = Disposable.Merge(
            Progress.WatchProperty(
                o => o.Current,
                _ => OnPropertyChanged(nameof(IsProgressIndeterminate))
            ),
            SelectedChannels.WatchProperty(
                o => o.Count,
                _ => ExportCommand.NotifyCanExecuteChanged()
            )
        );
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProgressIndeterminate))]
    [NotifyCanExecuteChangedFor(nameof(PullGuildsCommand))]
    [NotifyCanExecuteChangedFor(nameof(PullChannelsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial bool IsBusy { get; set; }

    public LocalizationManager LocalizationManager { get; }

    public ProgressContainer<Percentage> Progress { get; } = new();

    public bool IsProgressIndeterminate => IsBusy && Progress.Current.Fraction is <= 0 or >= 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PullGuildsCommand))]
    public partial string? Token { get; set; }

    public ObservableCollection<SavedAccount> SavedAccounts { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveSavedAccountCommand))]
    public partial SavedAccount? SelectedSavedAccount { get; set; }

    partial void OnSelectedSavedAccountChanged(SavedAccount? value)
    {
        if (_isSyncingSelectedAccount || value?.Token is null)
            return;

        Token = value.Token;
    }

    [ObservableProperty]
    public partial IReadOnlyList<Guild>? AvailableGuilds { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PullChannelsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial Guild? SelectedGuild { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<ChannelConnection>? AvailableChannels { get; set; }

    public ObservableCollection<ChannelConnection> SelectedChannels { get; } = [];

    public override Task InitializeAsync()
    {
        if (_settingsService.IsTokenPersisted)
        {
            SavedAccounts.Clear();
            foreach (
                var account in _settingsService.SavedAccounts.Where(a =>
                    !string.IsNullOrWhiteSpace(a.Token)
                )
            )
            {
                SavedAccounts.Add(account);
            }

            if (!string.IsNullOrWhiteSpace(_settingsService.LastToken))
            {
                Token = _settingsService.LastToken;

                _isSyncingSelectedAccount = true;
                try
                {
                    SelectedSavedAccount = SavedAccounts.FirstOrDefault(a =>
                        string.Equals(a.Token, Token, StringComparison.Ordinal)
                    );
                }
                finally
                {
                    _isSyncingSelectedAccount = false;
                }
            }
        }

        return Task.CompletedTask;
    }

    private bool CanRemoveSavedAccount() => !IsBusy && SelectedSavedAccount is not null;

    [RelayCommand(CanExecute = nameof(CanRemoveSavedAccount))]
    private void RemoveSavedAccount()
    {
        var account = SelectedSavedAccount;
        if (account is null)
            return;

        var removedToken = account.Token;
        account.InvalidateAvatarBitmap();
        SavedAccounts.Remove(account);
        _settingsService.SavedAccounts = [.. SavedAccounts];

        if (string.Equals(_settingsService.LastToken, removedToken, StringComparison.Ordinal))
            _settingsService.LastToken = null;

        if (string.Equals(Token, removedToken, StringComparison.Ordinal))
            Token = null;

        _isSyncingSelectedAccount = true;
        try
        {
            SelectedSavedAccount = null;
        }
        finally
        {
            _isSyncingSelectedAccount = false;
        }

        _settingsService.Save();
    }

    private async Task SaveAccountAsync(DiscordClient discord, string token)
    {
        try
        {
            var user = await discord.GetCurrentUserAsync();
            var userId = user.Id.ToString();

            var existing = SavedAccounts.FirstOrDefault(a =>
                string.Equals(a.Id, userId, StringComparison.Ordinal)
                || string.Equals(a.Token, token, StringComparison.Ordinal)
            );

            var avatarBase64 = existing?.AvatarBase64;
            var shouldDownloadAvatar =
                string.IsNullOrWhiteSpace(avatarBase64)
                || !string.Equals(existing?.AvatarUrl, user.AvatarUrl, StringComparison.Ordinal);

            if (shouldDownloadAvatar && !string.IsNullOrWhiteSpace(user.AvatarUrl))
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, user.AvatarUrl);
                    discord.RequestOptions.ApplyTo(request, includeDiscordHeaders: false);

                    using var response = await Http.Client.SendAsync(request);
                    if (response.IsSuccessStatusCode)
                    {
                        var bytes = await response.Content.ReadAsByteArrayAsync();
                        if (bytes.Length is > 0 and < 5 * 1024 * 1024)
                            avatarBase64 = Convert.ToBase64String(bytes);
                    }
                }
                catch
                {
                    // Keep existing avatar or fall back to placeholder icon if CDN fetch fails
                }
            }

            if (existing is null)
            {
                existing = new SavedAccount
                {
                    Id = userId,
                    Username = user.FullName,
                    DisplayName = user.DisplayName,
                    IsBot = user.IsBot,
                    AvatarUrl = user.AvatarUrl,
                    AvatarBase64 = avatarBase64,
                    Token = token,
                };
                SavedAccounts.Insert(0, existing);
            }
            else
            {
                existing.Id = userId;
                existing.Username = user.FullName;
                existing.DisplayName = user.DisplayName;
                existing.IsBot = user.IsBot;
                existing.AvatarUrl = user.AvatarUrl;
                existing.Token = token;

                if (!string.Equals(existing.AvatarBase64, avatarBase64, StringComparison.Ordinal))
                {
                    existing.AvatarBase64 = avatarBase64;
                    existing.InvalidateAvatarBitmap();
                }

                // Move recently used account to the top of the list
                var idx = SavedAccounts.IndexOf(existing);
                if (idx > 0)
                    SavedAccounts.Move(idx, 0);
            }

            _settingsService.SavedAccounts = [.. SavedAccounts];

            _isSyncingSelectedAccount = true;
            try
            {
                SelectedSavedAccount = existing;
            }
            finally
            {
                _isSyncingSelectedAccount = false;
            }

            if (_settingsService.IsTokenPersisted)
                _settingsService.Save();
        }
        catch
        {
            // Do not fail pulling guilds if caching account metadata fails
        }
    }

    [RelayCommand]
    private async Task ShowSettingsAsync() =>
        await _dialogManager.ShowDialogAsync(_viewModelManager.GetSettingsViewModel());

    private bool CanPullGuilds() => !IsBusy && !string.IsNullOrWhiteSpace(Token);

    [RelayCommand(CanExecute = nameof(CanPullGuilds))]
    private async Task PullGuildsAsync()
    {
        IsBusy = true;
        var progress = _progressMuxer.CreateInput();

        try
        {
            var token = Token?.Trim('"', ' ');
            if (string.IsNullOrWhiteSpace(token))
                return;

            AvailableGuilds = null;
            SelectedGuild = null;
            AvailableChannels = null;
            SelectedChannels.Clear();

            _discord = new DiscordClient(
                token,
                _settingsService.RateLimitPreference,
                new DiscordRequestOptions
                {
                    UserAgent = _settingsService.UserAgent,
                    SuperProperties = _settingsService.SuperProperties,
                    DiscordLocale = _settingsService.DiscordLocale,
                    Referer = _settingsService.Referer,
                    MinRequestDelayMs = _settingsService.MinRequestDelayMs,
                    MaxRequestDelayMs = _settingsService.MaxRequestDelayMs,
                    DeferAssetDownloads = _settingsService.DeferAssetDownloads,
                    ResolveMembers = _settingsService.ResolveMembers,
                    ResolveThreadStarterMessages = _settingsService.ResolveThreadStarterMessages,
                }
            );
            _settingsService.LastToken = token;

            var guilds = await _discord.GetUserGuildsAsync();

            await SaveAccountAsync(_discord, token);

            AvailableGuilds = guilds;
            SelectedGuild = guilds.FirstOrDefault();

            await PullChannelsAsync();
        }
        catch (DiscordChatExporterException ex) when (!ex.IsFatal)
        {
            _snackbarManager.Notify(ex.Message.TrimEnd('.'));
        }
        catch (Exception ex)
        {
            var dialog = _viewModelManager.GetMessageBoxViewModel(
                LocalizationManager.ErrorPullingGuildsTitle,
                ex is DiscordChatExporterException ? ex.Message : ex.ToString()
            );

            await _dialogManager.ShowDialogAsync(dialog);
        }
        finally
        {
            progress.ReportCompletion();
            IsBusy = false;
        }
    }

    private bool CanPullChannels() => !IsBusy && _discord is not null && SelectedGuild is not null;

    [RelayCommand(CanExecute = nameof(CanPullChannels))]
    private async Task PullChannelsAsync()
    {
        IsBusy = true;
        var progress = _progressMuxer.CreateInput();

        try
        {
            if (_discord is null || SelectedGuild is null)
                return;

            AvailableChannels = null;
            SelectedChannels.Clear();

            var channels = new List<Channel>();

            // Regular channels
            await foreach (var channel in _discord.GetGuildChannelsAsync(SelectedGuild.Id))
                channels.Add(channel);

            // Threads
            if (_settingsService.ThreadInclusionMode != ThreadInclusionMode.None)
            {
                await foreach (
                    var thread in _discord.GetGuildThreadsAsync(
                        SelectedGuild.Id,
                        _settingsService.ThreadInclusionMode == ThreadInclusionMode.All
                    )
                )
                {
                    channels.Add(thread);
                }
            }

            // Build a hierarchy of channels
            var channelTree = ChannelConnection.BuildTree(
                channels
                    .OrderByDescending(c => c.IsDirect ? c.LastMessageId : null)
                    .ThenBy(c => c.Position)
                    .ToArray()
            );

            AvailableChannels = channelTree;
            SelectedChannels.Clear();
        }
        catch (DiscordChatExporterException ex) when (!ex.IsFatal)
        {
            _snackbarManager.Notify(ex.Message.TrimEnd('.'));
        }
        catch (Exception ex)
        {
            var dialog = _viewModelManager.GetMessageBoxViewModel(
                LocalizationManager.ErrorPullingChannelsTitle,
                ex is DiscordChatExporterException ? ex.Message : ex.ToString()
            );

            await _dialogManager.ShowDialogAsync(dialog);
        }
        finally
        {
            progress.ReportCompletion();
            IsBusy = false;
        }
    }

    private bool CanExport() =>
        !IsBusy && _discord is not null && SelectedGuild is not null && SelectedChannels.Any();

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        IsBusy = true;

        try
        {
            if (_discord is null || SelectedGuild is null || !SelectedChannels.Any())
                return;

            var dialog = _viewModelManager.GetExportSetupViewModel(
                SelectedGuild,
                SelectedChannels.Select(c => c.Channel).ToArray()
            );

            if (await _dialogManager.ShowDialogAsync(dialog) != true)
                return;

            var exporter = new ChannelExporter(_discord);
            var telemetry = new ExportTelemetry();
            var progressDialog = _viewModelManager.GetExportProgressViewModel();

            var exportChannels = dialog.Channels!;
            progressDialog.Initialize(exportChannels.Select(c => c.Name).ToArray(), telemetry);

            _discord.Telemetry = telemetry;

            var channelPairs = exportChannels
                .Select(
                    (c, i) =>
                        new
                        {
                            Channel = c,
                            Progress = _progressMuxer.CreateInput(),
                            Item = progressDialog.Channels[i],
                        }
                )
                .ToArray();

            var successfulExportCount = 0;
            var wasCanceled = false;

            var exportTask = Task.Run(async () =>
            {
                try
                {
                    progressDialog.AppendLog(
                        $"Starting export of {channelPairs.Length} channel(s) (parallel={_settingsService.ParallelLimit}, delay={_settingsService.MinRequestDelayMs}-{_settingsService.MaxRequestDelayMs}ms, shuffleMedia={_settingsService.DeferAssetDownloads})"
                    );

                    await Parallel.ForEachAsync(
                        channelPairs,
                        new ParallelOptions
                        {
                            MaxDegreeOfParallelism = Math.Max(1, _settingsService.ParallelLimit),
                            CancellationToken = progressDialog.CancellationTokenSource.Token,
                        },
                        async (pair, cancellationToken) =>
                        {
                            var channel = pair.Channel;
                            var progress = pair.Progress;
                            var item = pair.Item;

                            Dispatcher.UIThread.Post(() => item.Status = "Exporting");
                            progressDialog.AppendLog(
                                $"Exporting channel '{channel.Name}' ({channel.Id})..."
                            );

                            var channelProgress = new Progress<Percentage>(p =>
                            {
                                progress.Report(p);
                                Dispatcher.UIThread.Post(() => item.Progress = p.Fraction * 100);
                            });

                            try
                            {
                                var request = new ExportRequest(
                                    dialog.Guild!,
                                    channel,
                                    dialog.OutputPath!,
                                    dialog.AssetsDirPath,
                                    dialog.SelectedFormat,
                                    dialog.After?.Pipe(Snowflake.FromDate),
                                    dialog.Before?.Pipe(Snowflake.FromDate),
                                    dialog.PartitionLimit,
                                    dialog.MessageFilter,
                                    dialog.IsReverseMessageOrder,
                                    dialog.ShouldFormatMarkdown,
                                    dialog.ShouldDownloadAssets,
                                    dialog.ShouldReuseAssets,
                                    _settingsService.Locale,
                                    _settingsService.IsUtcNormalizationEnabled
                                );

                                await exporter.ExportChannelAsync(
                                    request,
                                    channelProgress,
                                    cancellationToken
                                );

                                Interlocked.Increment(ref successfulExportCount);
                                Dispatcher.UIThread.Post(() =>
                                {
                                    item.Progress = 100;
                                    item.Status = "Done";
                                });
                                progressDialog.AppendLog($"Completed '{channel.Name}'.");
                            }
                            catch (ChannelEmptyException ex)
                            {
                                Dispatcher.UIThread.Post(() =>
                                {
                                    item.Progress = 100;
                                    item.Status = "Empty";
                                });
                                progressDialog.AppendLog($"Warning [{channel.Name}]: {ex.Message}");
                                _snackbarManager.Notify(ex.Message.TrimEnd('.'));
                            }
                            catch (OperationCanceledException)
                            {
                                wasCanceled = true;
                                Dispatcher.UIThread.Post(() => item.Status = "Canceled");
                                progressDialog.AppendLog($"Canceled '{channel.Name}'.");
                            }
                            catch (DiscordChatExporterException ex) when (!ex.IsFatal)
                            {
                                Dispatcher.UIThread.Post(() => item.Status = "Error");
                                progressDialog.AppendLog($"Error [{channel.Name}]: {ex.Message}");
                                _snackbarManager.Notify(ex.Message.TrimEnd('.'));
                            }
                            catch (Exception ex)
                            {
                                Dispatcher.UIThread.Post(() => item.Status = "Error");
                                progressDialog.AppendLog(
                                    $"Fatal error [{channel.Name}]: {ex.Message}"
                                );
                                throw;
                            }
                            finally
                            {
                                progress.ReportCompletion();
                            }
                        }
                    );
                }
                catch (OperationCanceledException)
                {
                    wasCanceled = true;
                    progressDialog.AppendLog("Export canceled by user.");
                }
                finally
                {
                    _discord.Telemetry = null;
                    progressDialog.MarkCompleted(
                        successfulExportCount,
                        channelPairs.Length,
                        wasCanceled
                    );
                }
            });

            await _dialogManager.ShowDialogAsync(progressDialog);
            await exportTask;

            // Notify of the overall completion
            if (successfulExportCount > 0)
            {
                _snackbarManager.Notify(
                    string.Format(
                        LocalizationManager.SuccessfulExportMessage,
                        successfulExportCount
                    )
                );
            }
        }
        catch (Exception ex)
        {
            var dialog = _viewModelManager.GetMessageBoxViewModel(
                LocalizationManager.ErrorExportingTitle,
                ex is DiscordChatExporterException
                && ex.GetBaseException() is DiscordChatExporterException
                    ? ex.Message
                    : ex.ToString()
            );

            await _dialogManager.ShowDialogAsync(dialog);
        }
        finally
        {
            IsBusy = false;
        }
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
