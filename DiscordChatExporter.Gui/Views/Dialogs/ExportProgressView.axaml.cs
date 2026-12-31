using System;
using DiscordChatExporter.Gui.Framework;
using DiscordChatExporter.Gui.ViewModels.Dialogs;

namespace DiscordChatExporter.Gui.Views.Dialogs;

public partial class ExportProgressView : UserControl<ExportProgressViewModel>
{
    public ExportProgressView()
    {
        InitializeComponent();

        LogTextBox.PropertyChanged += (_, args) =>
        {
            if (args.Property.Name == nameof(LogTextBox.Text))
            {
                LogTextBox.CaretIndex = LogTextBox.Text?.Length ?? 0;
            }
        };
    }
}
