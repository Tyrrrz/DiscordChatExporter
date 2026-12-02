using System.Diagnostics;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using PowerKit.Extensions;

namespace DiscordChatExporter.Gui.Views.Controls;

public partial class HyperLink : UserControl
{
    public HyperLink() => InitializeComponent();

    [GeneratedStyledProperty(AddOwnerFrom = typeof(TextBlock))]
    public partial string? Text { get; set; }

    [GeneratedStyledProperty(AddOwnerFrom = typeof(Button))]
    public partial ICommand? Command { get; set; }

    [GeneratedStyledProperty(AddOwnerFrom = typeof(Button))]
    public partial object? CommandParameter { get; set; }

    // If Url is set and Command is not set, clicking will open this URL in the default browser
    [GeneratedStyledProperty]
    public partial string? Url { get; set; }

    private void TextBlock_OnPointerReleased(object? sender, PointerReleasedEventArgs args)
    {
        if (Command is not null)
        {
            Command.ExecuteIfCan(CommandParameter);
        }
        else if (!string.IsNullOrWhiteSpace(Url))
        {
            Process.StartShellExecute(Url);
        }
    }
}
