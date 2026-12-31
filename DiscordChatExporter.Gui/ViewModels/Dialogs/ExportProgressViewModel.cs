using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiscordChatExporter.Core.Discord;
using DiscordChatExporter.Gui.Framework;
using DiscordChatExporter.Gui.Utils.Extensions;

namespace DiscordChatExporter.Gui.ViewModels.Dialogs;

public partial class ExportProgressChannelItem(string name) : ObservableObject
{
    private const int BarWidth = 40;

    public string Name { get; } = name;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    [NotifyPropertyChangedFor(nameof(ProgressBarText))]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; } = "Pending";

    public string ProgressText => $"{Math.Clamp((int)Math.Round(Progress), 0, 100), 3}%";

    public string ProgressBarText
    {
        get
        {
            var clamped = Math.Clamp(Progress, 0, 100);
            var filled = (int)Math.Round(clamped / 100.0 * BarWidth);
            return new string('-', filled) + new string(' ', BarWidth - filled);
        }
    }
}

public partial class ExportProgressViewModel : DialogViewModelBase
{
    private const int MaxLogLines = 400;

    private readonly ConcurrentQueue<string> _pendingLogs = new();
    private readonly Queue<string> _logLines = new();
    private readonly DispatcherTimer _uiTimer;

    private ExportTelemetry? _telemetry;

    public ExportProgressViewModel()
    {
        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _uiTimer.Tick += (_, _) => FlushTelemetry();
    }

    public ObservableCollection<ExportProgressChannelItem> Channels { get; } = [];

    public CancellationTokenSource CancellationTokenSource { get; } = new();

    [ObservableProperty]
    public partial string Title { get; set; } = "Exporting...";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelExportCommand))]
    [NotifyCanExecuteChangedFor(nameof(CloseDialogCommand))]
    public partial bool IsRunning { get; set; } = true;

    [ObservableProperty]
    public partial string StatusSummary { get; set; } = "Preparing export...";

    [ObservableProperty]
    public partial string RequestsText { get; set; } = "0 (API: 0 | Media: 0)";

    [ObservableProperty]
    public partial string BytesSavedText { get; set; } = "0 B";

    [ObservableProperty]
    public partial string BytesSentText { get; set; } = "0 B";

    [ObservableProperty]
    public partial string BytesReceivedText { get; set; } = "0 B";

    [ObservableProperty]
    public partial string RateLimitWaitsText { get; set; } = "0";

    [ObservableProperty]
    public partial string LogText { get; set; } = "";

    public void Initialize(IReadOnlyList<string> channelNames, ExportTelemetry telemetry)
    {
        _telemetry = telemetry;
        _telemetry.OnLog = message => _pendingLogs.Enqueue(message);

        Channels.Clear();
        foreach (var name in channelNames)
            Channels.Add(new ExportProgressChannelItem(name));

        StatusSummary = $"Exporting {channelNames.Count} channel(s)...";
        _uiTimer.Start();
    }

    public void AppendLog(string message) =>
        _pendingLogs.Enqueue($"[{DateTime.Now:HH:mm:ss}] {message}");

    public void MarkCompleted(int succeededCount, int totalCount, bool wasCanceled = false)
    {
        Dispatcher.UIThread.Post(() =>
        {
            FlushTelemetry();
            _uiTimer.Stop();

            IsRunning = false;
            Title = wasCanceled ? "Export canceled" : "Export completed";
            StatusSummary = wasCanceled
                ? $"Canceled after {succeededCount}/{totalCount} channel(s)."
                : $"Successfully exported {succeededCount}/{totalCount} channel(s).";

            if (_telemetry is not null)
                _telemetry.OnLog = null;
        });
    }

    private void FlushTelemetry()
    {
        if (_telemetry is not null)
        {
            RequestsText =
                $"{_telemetry.TotalRequests} (API: {_telemetry.ApiRequests} | Media: {_telemetry.MediaRequests})";
            BytesSavedText = ExportTelemetry.FormatBytes(_telemetry.BytesSaved);
            BytesSentText = ExportTelemetry.FormatBytes(_telemetry.BytesSent);
            BytesReceivedText = ExportTelemetry.FormatBytes(_telemetry.BytesReceived);
            RateLimitWaitsText = _telemetry.RateLimitWaits.ToString();
        }

        var appended = false;
        while (_pendingLogs.TryDequeue(out var line))
        {
            _logLines.Enqueue(line);
            while (_logLines.Count > MaxLogLines)
                _logLines.Dequeue();
            appended = true;
        }

        if (appended)
            LogText = string.Join(Environment.NewLine, _logLines);
    }

    private bool CanCancelExport() => IsRunning && !CancellationTokenSource.IsCancellationRequested;

    [RelayCommand(CanExecute = nameof(CanCancelExport))]
    private void CancelExport()
    {
        StatusSummary = "Canceling export...";
        CancellationTokenSource.Cancel();
        CancelExportCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task CopyLogAsync()
    {
        var clipboard = Application.Current?.ApplicationLifetime?.TryGetTopLevel()?.Clipboard;
        if (clipboard is not null && !string.IsNullOrEmpty(LogText))
            await clipboard.SetTextAsync(LogText);
    }

    private bool CanCloseDialog() => !IsRunning;

    [RelayCommand(CanExecute = nameof(CanCloseDialog))]
    private void CloseDialog() => Close(true);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _uiTimer.Stop();
            if (_telemetry is not null)
                _telemetry.OnLog = null;
            CancellationTokenSource.Dispose();
        }

        base.Dispose(disposing);
    }
}
