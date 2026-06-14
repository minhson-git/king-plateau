using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Dialogs;
using IOCore.Types.Items;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static IOApp.Features.Share;
using static IOCore.Utils.DriveTypes;

namespace IOApp.Dialogs;

internal sealed partial class FormatVolumeDialog : BaseBatchProcessVolumeDialog
{
    public SelectionSource<FileSystem> FileSystemSelection { get; }
    public FileSystemInfo FileSystemInfo { get; set => SetAndNotify(ref field, value); }

    public FormatVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();

        FileSystemSelection = new(FileSystem.NTFS, (_) => FileSystemInfo = FILE_SYSTEMS[_.SelectedKeyOrDefault]);
        FileSystemSelection.Reset(FILE_SYSTEMS.Select(i => new OptionItem<FileSystem>(i.Key, i.Value.Name)), FILE_SYSTEMS.FirstOrDefault(x => x.Value.Name == item?.FileSystem).Key);
    }

    [RelayCommand]
    void Format()
    {
        var itemsToProcess = VolumeChecklist.CheckedItems?.ToList();

        if (itemsToProcess is null || itemsToProcess.Count == 0)
            return;

        if (Status.IsBusy)
            return;

        Tip.Confirm(Window, T.ChangeFormat, T.ChangeFormatDesc,
            async () =>
            {
                Status.SetAndNotify(S.Processing);
                var targetFileSystem = FILE_SYSTEMS[FileSystemSelection.SelectedKeyOrDefault];

                var formatTasks = itemsToProcess.Select(async item =>
                {
                    if (item.FileSystem == FileSystemInfo.Name)
                    {
                        item.Status.SetAndNotify(StorageItem.S.Processed);
                        return;
                    }

                    try
                    {
                        item.Status.SetAndNotify(StorageItem.S.Processing);

                        await Task.Run(() =>
                        {
                            DriveUtils.FormatUSB(item.Letter, FileSystemInfo.Name, item.Name);
                        });

                        item.Status.SetAndNotify(StorageItem.S.Processed);
                    }
                    catch (Exception ex)
                    {
                        item.Message = ex.Message;
                        item.Status.SetAndNotify(StorageItem.S.ProcessFailed);
                    }
                });

                await Task.WhenAll(formatTasks);

                var anyError = itemsToProcess.Any(i => i.Status.S is StorageItem.S.ProcessFailed);

                Status.SetAndNotify(anyError ? S.ProcessFailed : S.Processed);
                Tip.Message(Window, Status.T);

                DialogService.From(this)?.Close();
            });
    }
}