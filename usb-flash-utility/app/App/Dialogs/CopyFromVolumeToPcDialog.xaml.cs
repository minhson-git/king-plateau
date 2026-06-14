using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOCore;
using IOCore.Files;
using IOCore.Helpers;
using IOCore.UI.Behaviors;
using RoboSharp;
using System;
using System.Collections.Generic;
using System.IO;

namespace IOApp.Dialogs;

internal sealed partial class CopyFromVolumeToPcDialog : BaseBatchProcessVolumeDialog
{
    public CopyFromVolumeToPcDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();
    }

    [RelayCommand]
    void Copy() => _ = ProcessItemsAsync(
        async item =>
        {
            foreach (var v in VolumeChecklist.CheckedItems)
            {
                if (v.Status.IsNotProcessInQueue)
                    continue;
                var dir = Path.Combine(AppData.I.OutputPath, v.Letter);
                await RCHelper.FastCopyDirectory(v.Path, dir, false, false, name => DispatcherQueue.UI(() => v.Text = name));

                FileUtils.SetAttributes(dir, File.GetAttributes(dir) & ~FileAttributes.Hidden, true);
            }
        }, (status, _) => Tip.Message(Window, status.T)
    );
}