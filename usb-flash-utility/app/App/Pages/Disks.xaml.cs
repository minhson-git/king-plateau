using CommunityToolkit.Mvvm.Input;
using IOApp.Configs;
using IOApp.Dialogs;
using IOApp.Features;
using IOApp.Gens;
using IOApp.Windows;
using IOCore;
using IOCore.Annotation;
using IOCore.Base;
using IOCore.Collections;
using IOCore.Dialogs;
using IOCore.License;
using IOCore.Modules.WMI;
using IOCore.UI;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static IOApp.Features.Share;

namespace IOApp.Pages;

[BindingProxy]
internal partial class Disks : MainWindowPage
{
    public IOStatus<Disks, S> Status { get; }

    public RefinedCollection<DiskItem> RefinedDisks { get; }

    public DiskItem? SelectedDiskItem
    {
        get;
        set
        {
            var oldField = field;

            if (SetAndNotify(ref field, value ?? RefinedDisks.FirstItem))
            {
                oldField?.IsSelected = false;
                field?.IsSelected = true;
            }
        }
    }

    public Disks()
    {
        InitializeComponent();

        Status = new(this);
        Status.PropertyChanged += (_, _) =>
        {
            if (Status.IsProcessed)
                _ = AskSaver.I.ToRate(Window, null, 0, true, TimeSpan.FromDays(2));

            Window.Cover.ShowLoading(Status.IsBusy, Cover.CanvasType.Opacity);
            Window.SetBusy(Status.IsBusy);
        };

        RefinedDisks = [];
    }

    protected override void OnNavigatedToEx(NavigationEventArgs e)
    {
        DriveManager.I.Execute(Build);

        Window.Cover.ShowLoading(Status.IsBusy, Cover.CanvasType.Opacity);
        Status.NotifyAll();
    }

    public void Build(DriveData data)
    {
        var newRefinedDisks = data.Disks.Select(disk => new DiskItem(disk)).ToList();

        RefinedDisks.RemoveAll(oldDisk => !newRefinedDisks.Any(newDisk => newDisk.DiskInfo.DeviceID == oldDisk.DiskInfo.DeviceID));
        RefinedDisks.AddRange(newRefinedDisks.Where(newDisk => !RefinedDisks.Any(oldDisk => oldDisk.DiskInfo.DeviceID == newDisk.DiskInfo.DeviceID)));

        foreach (var newDisk in newRefinedDisks)
        {
            var existingDisk = RefinedDisks.FirstOrDefault(d => d.DiskInfo.DeviceID == newDisk.DiskInfo.DeviceID);

            if (existingDisk is null)
                RefinedDisks.Add(newDisk);
            else
            {
                existingDisk.VolumeItems.SyncData(newDisk.VolumeItems, i => $"{i.DiskInfo.DeviceID}_{i.Name}", (dstVolume, srcVolume) =>
                    dstVolume.Refresh(
                       srcVolume.ManagementObject,
                       srcVolume.DiskInfo.Caption
                    ));

                NotifyAll();
            }
        }

        if (SelectedDiskItem is null && RefinedDisks.Count > 0)
            SelectedDiskItem = RefinedDisks.FirstItem;
    }

    public async void EjectVolumeItems(IEnumerable<VolumeItem> items)
    {
        if (!items.Any())
            return;

        if (Status.IsBusy)
            return;

        Status.SetAndNotify(S.Processing);

        DriveManager.I.Stop();

        foreach (var v in items)
            try
            {
                await Task.Run(() => DriveUtils.Eject(v.Path));

                v.Status.SetAndNotify(StorageItem.S.Processed);
            }
            catch (Exception ex)
            {
                if (ex is ArgumentOutOfRangeException)
                {
                    v.Message = string.Format(T.BatchLimit, Constants.BATCH_LIMIT);
                    v.Status.SetAndNotify(StorageItem.S.ProcessStopped);
                }
                else
                {
                    v.Message = ex.Message;
                    v.Status.SetAndNotify(StorageItem.S.ProcessFailed);
                }
            }

        DriveManager.I.Start(true);

        Status.SetAndNotify(S.Processed);
    }

    void ExecuteSelectedItemIfWithinLimit(DiskItem? diskItem, Func<DiskItem, object> dialogFactory)
    {
        //if (diskItem is null)
        //    return;

        bool isOverLimit = diskItem.VolumeItems.Count > Constants.BATCH_LIMIT;

        if (IOLicense.I.Status.IsTrial && isOverLimit)
            Tip.Message(Window, string.Format(T.BatchLimit, Constants.BatchTrialText));
        else
        {
            var dialog = dialogFactory(diskItem);
            DialogService.From(this)?.Open(_ => (DialogEx)dialog);
        }
    }

    [RelayCommand]
    void Eject(DiskItem item)
    {
        if (item is null)
            return;

        var volumes = item.VolumeItems;

        EjectVolumeItems(volumes);
    }

    [RelayCommand]
    void EjectAll()
    {
        var volumes = new List<VolumeItem>();

        foreach (var disk in RefinedDisks)
            volumes.AddRange(disk.VolumeItems);

        EjectVolumeItems(volumes);
    }

    [RelayCommand]
    void CleanUSBDialog() => ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, diskItem => new CleanVolumeDialog(Window, null, diskItem.VolumeItems));

    [RelayCommand]
    void CopyFromPcToVolume() => ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, diskItem => new CopyFromPcToVolumeDialog(Window, null, diskItem.VolumeItems));

    [RelayCommand]
    void CopyFromVolumeToPc() => ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, diskItem => new CopyFromVolumeToPcDialog(Window, null, diskItem.VolumeItems));

    [RelayCommand]
    void SecureVolume() => ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, diskItem => new SecureVolumeDialog(Window, null, diskItem.VolumeItems));

    [RelayCommand]
    void SettingsVolume(VolumeItem item)
    {
        if (item is null)
            return;

        ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, diskItem => new SettingUSBDialog(Window, item, []));
    }

    [RelayCommand]
    void SyncVolumes(VolumeItem item)
    {
        if (item is null)
            return;

        ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, diskItem => new SyncVolumeDialog(Window, item, diskItem.VolumeItems.Where(i => i != item)));
    }

    [RelayCommand]
    void DetailDisk() => ExecuteSelectedItemIfWithinLimit(SelectedDiskItem, item => new DiskInfoDialog(Window, item));
}