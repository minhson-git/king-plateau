using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Dialogs;
using IOCore.UI.Behaviors;
using RoboSharp;
using System.Collections.Generic;
using System.Linq;
using static IOApp.Configs.AppTypes;

namespace IOApp.Dialogs;

internal sealed partial class CleanVolumeDialog : BaseBatchProcessVolumeDialog
{
    public CleanVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();
    }

    [RelayCommand]
    void CleanEmptyFolder() => Clean(CleanMode.DeleteEmptyFolders);

    [RelayCommand]
    void CleanAll() => Clean(CleanMode.Empty);

    //

    public void Clean(CleanMode cleanMode)
    {
        var title = cleanMode is CleanMode.Empty ? T.EmptyDriveTitle : T.DeleteEmptyFoldersTitle;
        var desc = cleanMode is CleanMode.Empty ? T.EmptyDriveDesc : T.DeleteEmptyFoldersDesc;

        Tip.Confirm(Window,
            string.Format(title, string.Join(", ", VolumeChecklist.CheckedItems.Select(i => i.Path))),
            string.Format(desc, string.Join(", ", VolumeChecklist.CheckedItems.Select(i => i.Path))),
                () => _ = ProcessItemsAsync(
                    async item =>
                    {
                        if (cleanMode is CleanMode.Empty)
                        {
                            await RCHelper.FastDeleteDirectory(item.Path, true);
                            item.SecureType = SecureType.Unsecured;
                        }
                        else if (cleanMode is CleanMode.DeleteEmptyFolders)
                            await RCHelper.FastMoveDirectory(item.Path, item.Path, true);
                    }, (status, _) => Tip.Message(Window, status.T))
                );

        DialogService.From(this)?.Close();
    }
}