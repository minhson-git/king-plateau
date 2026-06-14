using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOCore;
using IOCore.Annotation;

namespace IOApp.Pages;

[BindingProxy]
internal partial class VolumeInfoDialog : BaseInfoDialog
{
    public VolumeItem? VolumeItem { get; set => SetAndNotify(ref field, value); }

    public VolumeInfoDialog(WindowEx window, VolumeItem volumeItem) : base(window)
    {
        InitializeComponent();
        VolumeItem = volumeItem;
    }

    [RelayCommand]
    void Clean()
    {
        if (Status.IsBusy || VolumeItem is null)
            return;

        //DialogService.From(this)?.Open(_ => new CleanVolumeDialog(_, VolumeItem));
    }
}