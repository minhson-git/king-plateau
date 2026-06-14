using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOCore;
using IOCore.Annotation;

namespace IOApp.Pages;

[BindingProxy]
internal partial class DiskInfoDialog : BaseInfoDialog
{
    public DiskItem? DiskItem { get; set => SetAndNotify(ref field, value); }

    public DiskInfoDialog(WindowEx window, DiskItem diskItem) : base(window)
    {
        InitializeComponent();

        DiskItem = diskItem;
    }

    [RelayCommand]
    void Optimize()
    {
        if (Status.IsBusy || DiskItem is null)
            return;

        //DialogService.From(this)?.Open(_ => new FormatVolumeDialog(_, "NTFS", DiskItem.DiskInfo.Number));
    }
}