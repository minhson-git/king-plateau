using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Annotation;
using IOCore.Dialogs;
using IOCore.Types.Items;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Win32;
using static IOApp.Features.Share;
using static IOCore.Utils.DriveTypes;

namespace IOApp.Dialogs;

[BindingProxy]
internal sealed partial class SettingUSBDialog : BaseBatchProcessVolumeDialog
{
    public FileSystemInfo FileSystemInfo { get; set => SetAndNotify(ref field, value); }
    public SelectionSource<FileSystem> FileSystemSelection { get; }

    public SettingUSBDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();

        NameTextBox.Text = item?.Name;

        FileSystemSelection = new(FileSystem.NTFS, (_) => FileSystemInfo = FILE_SYSTEMS[_.SelectedKeyOrDefault]);
        FileSystemSelection.Reset(FILE_SYSTEMS.Select(i => new OptionItem<FileSystem>(i.Key, i.Value.Name)), FILE_SYSTEMS.FirstOrDefault(x => x.Value.Name == item?.FileSystem).Key);
    }

    [RelayCommand]
    void Save()
    {
        if (VolumeItem is null)
            return;

        if (Status.IsBusy)
            return;

        if (FileSystemInfo.Name != VolumeItem.FileSystem)
        {
            Tip.Confirm(Window, T.ChangeFormat, T.ChangeFormatDesc,
                async () =>
                {
                    Status.SetAndNotify(S.Processing);

                    try
                    {
                        VolumeItem.Status.SetAndNotify(StorageItem.S.Processing);

                        DriveUtils.FormatUSB(VolumeItem.Letter, FileSystemInfo.Name, VolumeItem.Name);

                        if (!string.IsNullOrWhiteSpace(NameTextBox.Text) && NameTextBox.Text != VolumeItem.Name)
                            PInvoke.SetVolumeLabel(VolumeItem.Path, NameTextBox.Text);

                        VolumeItem.Status.SetAndNotify(StorageItem.S.Processed);
                    }
                    catch (Exception ex)
                    {
                        VolumeItem.Message = ex.Message;
                        VolumeItem.Status.SetAndNotify(StorageItem.S.ProcessFailed);
                    }

                    var anyError = VolumeChecklist.CheckedItems.Any(i => i.Status.S is StorageItem.S.ProcessFailed);

                    Status.SetAndNotify(anyError ? S.ProcessFailed : S.Processed);
                    Tip.Message(Window, Status.T);

                    DialogService.From(this)?.Close();
                });
        }
        else
        {
            Status.SetAndNotify(S.Processing);

            try
            {
                VolumeItem.Status.SetAndNotify(StorageItem.S.Processing);

                if (!string.IsNullOrWhiteSpace(NameTextBox.Text) && NameTextBox.Text != VolumeItem.Name)
                    PInvoke.SetVolumeLabel(VolumeItem.Path, NameTextBox.Text);

                VolumeItem.Status.SetAndNotify(StorageItem.S.Processed);
            }
            catch (Exception ex)
            {
                VolumeItem.Message = ex.Message;
                VolumeItem.Status.SetAndNotify(StorageItem.S.ProcessFailed);
            }

            var anyError = VolumeChecklist.CheckedItems.Any(i => i.Status.S is StorageItem.S.ProcessFailed);

            Status.SetAndNotify(anyError ? S.ProcessFailed : S.Processed);
            Tip.Message(Window, Status.T);

            DialogService.From(this)?.Close();
        }
    }
}