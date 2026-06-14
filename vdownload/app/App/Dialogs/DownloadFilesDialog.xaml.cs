using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOCore;
using IOCore.Annotation;
using IOCore.Collections;
using IOCore.Dialogs;
using System;
using System.Collections.Generic;

namespace IOApp.Dialogs;

[NotifyPropertyChanged]
internal sealed partial class DownloadFilesDialog : DialogEx
{
    public ObservableCollectionEx<DownloadItem> DownloadItems { get; set; } = [];

    public Action<List<DownloadItem>>? OnDownload = null;

    public DownloadFilesDialog(WindowEx window, List<DownloadItem> items) : base(window)
    {
        InitializeComponent();

        DownloadItems.ReplaceRange(items);

        Notify(nameof(DownloadItems));
    }

    [RelayCommand]
    void Download()
    {
        OnDownload?.Invoke([.. DownloadItems]);
        DialogService.From(this)?.Close();
    }
}