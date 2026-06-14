using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Dialogs;
using IOCore.Helpers;
using IOCore.Types.Items;
using IOCore.UI.Behaviors;
using Microsoft.UI.Xaml;
using System.Collections.Generic;
using System.Linq;
using RoboSharp;
using static IOApp.Configs.AppTypes;

namespace IOApp.Dialogs;

internal sealed partial class SyncVolumeDialog : BaseBatchProcessVolumeDialog
{
    public SelectionSource<SyncMode> SyncModeSelection { get; }

    public SyncVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();

        SyncModeSelection = new(SyncMode.Sync);
        SyncModeSelection.Reset(SYNC_MODES.Select(i => new OptionItem<SyncMode>(i.Key, T.S(i.Value))), SyncModeSelection.DefaultSelectedKey);
    }

    [RelayCommand]
    void SyncTarget(object sender)
    {
        if (VolumeItem is null)
            return;

        Tip.Confirm(sender as FrameworkElement,
            string.Format(T.SyncTitle, VolumeItem.Path, string.Join(", ", VolumeChecklist.CheckedItems.Select(i => i.Path))), string.Format(T.SyncDesc, VolumeItem.Path),
            () => _ = ProcessItemsAsync(
                async item =>
                {
                    if (SyncModeSelection.SelectedKeyOrDefault is SyncMode.Sync)
                        await RCHelper.FastCopyDirectory(VolumeItem.Path, item.Path, true, false, name => DispatcherQueue.UI(() => item.Text = name));

                    DialogService.From(this)?.Close();
                },
                (status, _) => Tip.Message(Window, status.T)));
    }
}