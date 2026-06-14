using CommunityToolkit.Mvvm.Input;
using IOApp.Configs;
using IOApp.Dialogs;
using IOApp.Features;
using IOApp.Gens;
using IOApp.Windows;
using IOCore;
using IOCore.Annotation;
using IOCore.Collections;
using IOCore.Dialogs;
using IOCore.License;
using IOCore.Modules.WMI;
using IOCore.Types;
using IOCore.UI;
using IOCore.UI.Behaviors;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Linq;
using static IOApp.Features.Share;

namespace IOApp.Pages;

[BindingProxy]
internal partial class Volumes : MainWindowPage
{
    public IOStatus<Volumes, S> Status { get; }

    public RefinedCollection<VolumeItem> RefinedVolumes { get; }

    public VolumeItem? SelectedVolumeItem
    {
        get;
        set
        {
            var oldField = field;

            if (SetAndNotify(ref field, value ?? RefinedVolumes.FirstItem))
            {
                oldField?.IsSelected = false;
                field?.IsSelected = true;
            }
        }
    }

    public CheckableMenuFlyout<Common.Secure> SecureFilterRadioMenuFlyout { get; }

    public Volumes()
    {
        InitializeComponent();

        Status = new(this);
        Status.PropertyChanged += (_, _) => Window.SetBusy(Status.IsBusy);

        //

        RefinedVolumes = new()
        {
            Filter = (_, i) =>
            {
                var key = SecureFilterRadioMenuFlyout?.CheckedKeyOrDefault;

                if (key is Common.Secure.Secured)
                    return i.SecureType is not SecureType.Unsecured;

                if (key is Common.Secure.Unsecured)
                    return i.SecureType is SecureType.Unsecured;

                return true;
            }
        };

        SecureFilterRadioMenuFlyout = new(Common.Secure.All, _ => RefinedVolumes.Apply());

        foreach (var i in Common.SECURES)
            SecureFilterRadioMenuFlyout.Add(i.Key, i.Value.Item1, IOCore.Gens.T.S(i.Value.Item2), i.Key is Common.Secure.All);
    }

    protected override void OnNavigatedToEx(NavigationEventArgs e)
    {
        DriveManager.I.Execute(Build);

        Window.Cover.ShowLoading(Status.IsLoading);
        Window.SetBusy(Status.IsBusy);
    }

    public void Build(DriveData data)
    {
        var diskDict = data.Disks.ToDictionary(d => d.DeviceID);

        var newVolumeItems = data.Volumes
            .Where(v => diskDict.ContainsKey(v.DiskDeviceId))
            .Select(v => new VolumeItem(diskDict[v.DiskDeviceId], v))
            .ToList();

        var removingCount = RefinedVolumes.RemoveAll(oldItem => !newVolumeItems.Any(newItem => oldItem.DiskInfo.DeviceID == newItem.DiskInfo.DeviceID && oldItem.Name == newItem.Name));
        var addingItems = RefinedVolumes.AddRange(newVolumeItems.Where(newItem => !RefinedVolumes.Any(oldItem => oldItem.Name == newItem.Name && oldItem.DiskInfo.DeviceID == newItem.DiskInfo.DeviceID)));

        RefinedVolumes.SyncData(newVolumeItems, i => $"{i.DiskInfo.DeviceID}_{i.Name}", (oldItem, newItem) =>
            oldItem.Refresh(
                newItem.ManagementObject,
                newItem.DiskInfo.Caption
            ));

        if (SelectedVolumeItem is null && RefinedVolumes.Count > 0)
            SelectedVolumeItem = RefinedVolumes.FirstItem;

        if (addingItems > 0)
            Window.Activate();
    }

    void ExecuteSelectedItemIfWithinLimit(VolumeItem? volumeItem, Func<VolumeItem, object> dialogFactory)
    {
        //if (volumeItem is null)
        //    return;

        if (IOLicense.I.Status.IsTrial && RefinedVolumes.Count > Constants.BATCH_LIMIT)
            Tip.Message(Window, string.Format(T.BatchLimit, Constants.BATCH_LIMIT));
        else
            DialogService.From(this)?.Open(_ => (DialogEx)dialogFactory(volumeItem));
    }

    [RelayCommand]
    void CleanVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new CleanVolumeDialog(Window, item, RefinedVolumes));

    [RelayCommand]
    void CopyFromPcToVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new CopyFromPcToVolumeDialog(Window, item, RefinedVolumes));

    [RelayCommand]
    void CopyFromVolumeToPc() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new CopyFromVolumeToPcDialog(Window, item, RefinedVolumes));

    [RelayCommand]
    void SecureVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new SecureVolumeDialog(Window, item, RefinedVolumes));

    [RelayCommand]
    void RenameVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new RenameVolumeDialog(Window, item, RefinedVolumes));

    [RelayCommand]
    void FormatVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new FormatVolumeDialog(Window, item, RefinedVolumes));

    [RelayCommand]
    void VolumeSettings() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new SettingUSBDialog(Window, item, []));

    [RelayCommand]
    void SyncVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new SyncVolumeDialog(Window, item, RefinedVolumes.Where(i => i != SelectedVolumeItem)));

    [RelayCommand]
    void DetailVolume() => ExecuteSelectedItemIfWithinLimit(SelectedVolumeItem, item => new VolumeInfoDialog(Window, item));
}