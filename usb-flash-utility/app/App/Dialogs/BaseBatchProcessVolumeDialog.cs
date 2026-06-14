using IOApp.Configs;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Annotation;
using IOCore.Base;
using IOCore.Collections;
using IOCore.Dialogs;
using IOCore.License;
using IOCore.Modules.WMI;
using IOCore.Types;
using IOCore.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static IOApp.Features.Share;

namespace IOApp.Dialogs;

[NotifyPropertyChanged]
internal partial class BaseBatchProcessVolumeDialog : DialogEx
{
    public IOStatus<BaseBatchProcessVolumeDialog, S> Status { get; }

    public VolumeItem? VolumeItem { get; set => SetAndNotify(ref field, value); }

    public CheckableCollection<VolumeItem> VolumeChecklist { get; } = new((source, isChecked) => new VolumeCheckableItem(source, isChecked));
    public bool HasUnprocessedItems => VolumeChecklist.CheckedItems.Any(i => i.Status.IsNotProcessed);
    public Action<List<VolumeItem>>? OnProcessed;
    protected int _count = 0;

    public BaseBatchProcessVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window)
    {
        Status = new(this);
        Status.PropertyChanged += (_, _) =>
        {
            if (Status.IsProcessing)
                DriveManager.I.Stop();
            else if (Status.IsProcessed)
            {
                DriveManager.I.Start(true);
                _ = AskSaver.I.ToRate(Window, null, 0, true, TimeSpan.FromDays(2));
            }

            Window.SetBusy(Status.IsBusy);
        };

        VolumeChecklist.CheckChanged += (_, _) => Notify(nameof(HasUnprocessedItems));
        VolumeChecklist.CollectionChanged += (_, _) => Notify(nameof(HasUnprocessedItems));

        //

        VolumeItem = item;

        VolumeChecklist.ReplaceRange(items);

        foreach (var v in VolumeChecklist)
        {
            if (item is null)
                v.IsChecked = true;
            else
            {
                if (v.Source.DiskInfo.DeviceID == item.DiskInfo.DeviceID && v.Source.Name == item.Name)
                    v.IsChecked = true;
            }

            v.Source.Status.SetAndNotify(StorageItem.S.Ready);
        }
    }

    public virtual void Build(DriveData data)
    {
        var diskMap = data.Disks.ToDictionary(d => d.DeviceID);

        var newVolumeItems = data.Volumes
            .Select(v => diskMap.TryGetValue(v.DiskDeviceId, out var disk) ? new VolumeItem(disk, v) : null)
            .Where(item => item is not null)
            .Cast<VolumeItem>()
            .ToList();

        if (VolumeItem is not null)
            newVolumeItems.FirstOrDefault(newItem => VolumeItem.DiskInfo.DeviceID == newItem.DiskInfo.DeviceID && VolumeItem.Name == newItem.Name).Let(_ => VolumeItem = _);

        VolumeChecklist.RemoveAll(oldItem => !newVolumeItems.Any(newItem => oldItem.Source.DiskInfo.DeviceID == newItem.DiskInfo.DeviceID && oldItem.Source.Name == newItem.Name));

        VolumeChecklist.SourceItems.SyncData(newVolumeItems, i => $"{i.DiskInfo.DeviceID}_{i.Name}", (oldItem, newItem) =>
            oldItem.Refresh(
                newItem.ManagementObject,
                newItem.DiskInfo.Caption
                /*,
                newItem.DiskInfo.SerialNumber,
                newItem.DiskInfo.DeviceID*/)
        );
    }

    protected async Task ProcessItemsAsync(Func<VolumeItem, Task> action, Action<IOStatus<BaseBatchProcessVolumeDialog, S>, List<VolumeItem>>? processedAction)
    {
        if (Status.IsBusy)
            return;

        foreach (var item in VolumeChecklist.CheckedItems)
            if (item.Status.IsNotProcessed)
            {
                item.Message = string.Empty;
                item.Status.SetAndNotify(StorageItem.S.ProcessInQueue);
            }

        Status.SetAndNotify(S.Processing);

        var processedItems = new List<VolumeItem>();

        Notify(nameof(HasUnprocessedItems));

        foreach (var item in VolumeChecklist.CheckedItems)
        {
            try
            {
                if (IOLicense.I.Status.IsTrial)
                    ArgumentOutOfRangeException.ThrowIfGreaterThan(++_count, Constants.BATCH_LIMIT);

                if (item.Status.IsNotProcessInQueue)
                    continue;

                item.Status.SetAndNotify(StorageItem.S.Processing);

                await action(item);
                processedItems.Add(item);

                item.Status.SetAndNotify(StorageItem.S.Processed);
            }
            catch (Exception ex)
            {
                if (ex is ArgumentOutOfRangeException)
                {
                    item.Message = string.Format(T.BatchLimit, Constants.BATCH_LIMIT);
                    item.Status.SetAndNotify(StorageItem.S.ProcessStopped);
                }
                else
                {
                    item.Message = ex.Message;
                    item.Status.SetAndNotify(StorageItem.S.ProcessFailed);
                }
            }
        }

        Notify(nameof(HasUnprocessedItems));

        Status.SetAndNotify(VolumeChecklist.CheckedItems.Any(i => i.Status.S is StorageItem.S.ProcessFailed) ? S.ProcessFailed : S.Processed);
        processedAction?.Invoke(Status, processedItems);
    }
}