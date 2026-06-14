using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.UI.Behaviors;
using Microsoft.UI.Xaml;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Win32;

namespace IOApp.Dialogs;

internal sealed partial class RenameVolumeDialog : BaseBatchProcessVolumeDialog
{
    public string VolumeName { get; private set => SetAndNotify(ref field, value); } = string.Empty;

    public RenameVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();
    }

    [RelayCommand]
    void RenameTarget(object sender) => Tip.Confirm(sender as FrameworkElement,
        string.Format(T.RenameVolumeTitle, string.Empty), string.Format(T.RenameVolumeTitleDesc, string.Join(", ", VolumeChecklist.CheckedItems.Select(i => i.Path))),
        () => _ = ProcessItemsAsync(
            item =>
            {
                PInvoke.SetVolumeLabel(item.Path, VolumeName);
                return Task.CompletedTask;
            },
            (status, _) => Tip.Message(Window, status.T))
        );
}