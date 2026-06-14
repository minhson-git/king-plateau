using AngleSharp.Dom;
using CommunityToolkit.Mvvm.Input;
using IOApp.Configs;
using IOApp.Dialogs;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Annotation;
using IOCore.Collections;
using IOCore.Dialogs;
using IOCore.Helpers;
using IOCore.Maths;
using IOCore.Network;
using IOCore.Types;
using IOCore.Types.Items;
using IOCore.UI;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.System;
using XMedia.Tube.Base;
using XMedia.Tube.Controls;
using XMedia.Tube.Items;
using static IOApp.Configs.Profile;

namespace IOApp.Pages;

[BindingProxy]
internal partial class Home : MainWindowPage
{
    public IOStatus<Home, S> Status { get; }

    public string UrlText { get; set => SetAndNotify(ref field, value); } = string.Empty;

    public string? AskingUrl = null;
    public bool AskingCancelled = false;

    public RefinedCollection<DownloadItem> RefinedDownloadingItems { get; }
    public RefinedCollection<DownloadItem> RefinedDownloadedItems { get; }

    public ObservableCollectionEx<OptionItem<AppTypes.ModeType>> ModeTypeItems { get; } = [];
    public int ModeTypeIndex { get; set => SetAndNotify(ref field, value); } = -1;

    public CheckableMenuFlyout<AppTypes.FileType> FilterCheckableMenuFlyout { get; }

    public string SearchTerm
    {
        get;
        set
        {
            if (SetAndNotify(ref field, value))
                RefinedDownloadedItems.SearchQuery = field;
        }
    } = string.Empty;

    public CheckableMenuFlyout<AppTypes.SortType> SortCheckableMenuFlyout { get; }

    public Home() : base()
    {
        InitializeComponent();

        Status = new(this);
        Status.PropertyChanged += (_, _) => Window.SetBusy(Status.IsBusy);

        //

        RefinedDownloadedItems = new()
        {
            Filter = (_, i) =>
            {
                if (i is not DownloadItem item)
                    return false;

                var ext = item.OutputInfo.Extension?.Trim().ToLowerInvariant();
                var filterKey = FilterCheckableMenuFlyout?.CheckedKeyOrDefault ?? AppTypes.FileType.All;

                bool isTypeMatch = false;

                switch (filterKey)
                {
                    case AppTypes.FileType.All:
                        isTypeMatch = true;
                        break;

                    case AppTypes.FileType.Image:
                        isTypeMatch = _IMAGE_FAMILIES.SelectMany(x => x.Value.Extensions).Contains(ext, StringComparer.OrdinalIgnoreCase);
                        break;

                    case AppTypes.FileType.Video:
                        isTypeMatch = _VIDEO_FAMILIES.SelectMany(x => x.Value.Extensions).Contains(ext, StringComparer.OrdinalIgnoreCase);
                        break;

                    case AppTypes.FileType.Audio:
                        isTypeMatch = _AUDIO_FAMILIES.SelectMany(x => x.Value.Extensions).Contains(ext, StringComparer.OrdinalIgnoreCase);
                        break;

                    case AppTypes.FileType.Document:
                        isTypeMatch = _DOCUMENT_FAMILIES.SelectMany(x => x.Value.Extensions).Contains(ext, StringComparer.OrdinalIgnoreCase);
                        break;

                    case AppTypes.FileType.Compressed:
                        isTypeMatch = _COMPRESSED_FAMILIES.SelectMany(x => x.Value.Extensions).Contains(ext, StringComparer.OrdinalIgnoreCase);
                        break;

                    case AppTypes.FileType.Other:
                        var isKnown = _IMAGE_FAMILIES.SelectMany(x => x.Value.Extensions)
                            .Concat(_VIDEO_FAMILIES.SelectMany(x => x.Value.Extensions))
                            .Concat(_AUDIO_FAMILIES.SelectMany(x => x.Value.Extensions))
                            .Concat(_DOCUMENT_FAMILIES.SelectMany(x => x.Value.Extensions))
                            .Concat(_COMPRESSED_FAMILIES.SelectMany(x => x.Value.Extensions))
                            .Contains(ext, StringComparer.OrdinalIgnoreCase);

                        isTypeMatch = !isKnown;
                        break;
                }

                return isTypeMatch;
            },
            SearchBy = i => i.OutputInfo.Name,
            Sort = Comparer<DownloadItem>.Create((a, b) =>
            {
                var sortKey = SortCheckableMenuFlyout?.CheckedKeyOrDefault ?? AppTypes.SortType.Newest;

                return sortKey switch
                {
                    AppTypes.SortType.Newest => b.OutputInfo.CreationTime.CompareTo(a.OutputInfo.CreationTime),
                    AppTypes.SortType.Oldest => a.OutputInfo.CreationTime.CompareTo(b.OutputInfo.CreationTime),
                    AppTypes.SortType.A2Z => a.OutputInfo.Name.CompareTo(b.OutputInfo.Name),
                    AppTypes.SortType.Z2A => b.OutputInfo.Name.CompareTo(a.OutputInfo.Name),
                    _ => 0
                };
            }),
        };

        //Notify(nameof(i.OutputInfo));
        RefinedDownloadedItems.AddRange(DownloaderData.I.DownloadItems);

        RefinedDownloadingItems = new()
        {
            Filter = (_, i) =>
            {
                if (i is not DownloadItem item)
                    return false;
                return item.Status.S is BaseStreamItem.S.Processing;
            }
        };

        FilterCheckableMenuFlyout = new(AppTypes.FileType.All, _ =>
           RefinedDownloadedItems.Apply());

        foreach (var i in AppTypes.FILE_TYPES)
            FilterCheckableMenuFlyout.Add(i.Key, null, T.S(i.Value), i.Key is AppTypes.FileType.All);

        SortCheckableMenuFlyout = new(AppTypes.SortType.Newest, _ =>
            RefinedDownloadedItems.Apply(true, true));

        foreach (var i in AppTypes.SORTS)
            SortCheckableMenuFlyout.Add(i.Key, null, T.S(i.Value), i.Key is AppTypes.SortType.Newest);
    }

    protected override void OnNavigatedToEx(NavigationEventArgs e) => Window.OnClipboardUpdated += OnClipboardUpdated;
    protected override void OnNavigatingFromEx(NavigatingCancelEventArgs e) => Window.OnClipboardUpdated -= OnClipboardUpdated;

    public async void OnClipboardUpdated()
    {
        if (!DownloaderData.I.AutoCaptureLink)
            return;

        var text = await ClipboardUtils.GetText();
        if (AskingUrl == text && AskingCancelled)
            return;

        if (Uri.TryCreate(text, UriKind.Absolute, out var _) || NetUtils.IsValidUrl(text))
        {
            Tip.Confirm(Window, T.AutoCaptureLink, text, () =>
            {
                AskingCancelled = false;

                UrlText = text;
                DownloadCommand.Execute(null);
            },
            () =>
            {
                AskingUrl = text;
                AskingCancelled = true;
            });
        }
    }

    void UrlTextBoxComp_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is VirtualKey.Enter)
            DownloadCommand.Execute(null);
    }

    void DownloadFileCompleted(DownloadItem item)
    {
        DispatcherQueue.UI(() =>
        {
            item.FileName = item.OutputInfo.Name;
            item.NotifyAll();

            RefinedDownloadingItems.Remove(item);

            if (!RefinedDownloadedItems.Contains(item))
                RefinedDownloadedItems.Insert(0, item);

            if (!DownloaderData.I.DownloadItems.Contains(item))
            {
                DownloaderData.I.DownloadItems.Insert(0, item);
                DownloaderData.I.Save();
            }
        });
    }

    async void DownloadAll(List<DownloadItem> downloadItems, bool isTube)
    {
        Status.SetAndNotify(S.Processing);

        RefinedDownloadingItems.AddRange(downloadItems);

        RefinedDownloadingItems.Apply();

        if (isTube)
            foreach (var i in downloadItems)
            {
                await i.DownloadTube(new(TubeData.I.OutputPath, MathUtils.InterpolateValue(TubeData.I.DownloadSpeed, 1, 10, -2, 3), true), null, (status, ex, i) => DownloadFileCompleted(i));
                i.FileName ??= i.Title ?? string.Empty;
            }
        else
            foreach (var i in downloadItems)
            {
                i.DownloadRegular();
                i.onCompleted -= DownloadFileCompleted;
                i.onCompleted += DownloadFileCompleted;
            }

        Status.SetAndNotify(S.Processed);
    }

    async void DownloadAction()
    {
        if (string.IsNullOrWhiteSpace(UrlText))
            return;

        var uriProxy = new UriProxy(UrlText, true);
        ArgumentNullException.ThrowIfNull(uriProxy.NormalizedUrl);

        var dialogService = DialogService.From(Window);

        if (NetUtils.IsValidUrl(uriProxy.NormalizedUrl))
        {
            if (!File.Exists(TubeData.I.YoutubeDLPath))
            {
                if (dialogService is not null)
                    await dialogService.Open(_ => new InstallationInstructionsDialog(Window));
            }
            else
            {
                Status.SetAndNotify(S.Loading);

                try
                {
                    var previewedMediaItem = await XMedia.Tube.TubeManager.I.GetStreamItem(uriProxy.NormalizedUrl, ex => Tip.Close(Window));
                    if (previewedMediaItem is not null && dialogService is not null)
                    {
                        var downloaderDialogConfig = new DownloaderDialogConfig(T.Downloader, null, ModeDownload.VideoAndAudio, false);

                        _ = dialogService.Open(_ => new SingleDownloaderDialog(_, downloaderDialogConfig, previewedMediaItem)
                        {
                            ActionBeforeDownload = item => DownloadAll([new DownloadItem(item)], true)
                        });

                        Status.SetAndNotify(S.Loaded);
                        return;
                    }
                }
                catch
                { }

                try
                {
                    var playlistItem = await XMedia.Tube.TubeManager.I.GetPlaylistItem(uriProxy.NormalizedUrl, ex => Tip.Close(Window));
                    if (playlistItem is not null && dialogService is not null)
                    {
                        _ = XMedia.Tube.TubeManager.I.TryToLoadInfoOfPlaylistStreamItems(playlistItem).ContinueWith(t =>
                        {
                            DispatcherQueue.TryEnqueue(() =>
                            {
                                playlistItem.NotifyStreamItems();

                                _ = dialogService.Open(_ => new DownloadPlaylistDialog(Window, [.. playlistItem.StreamItems.Select(i => new DownloadItem(i))])
                                {
                                    Action = items => DownloadAll(items, true)
                                });

                                Status.SetAndNotify(S.Loaded);
                            });
                        });

                        return;
                    }
                }
                catch
                { }

                Status.SetAndNotify(S.Loaded);

                var item = new DownloadItem(uriProxy.NormalizedUrl)
                {
                    OutputFolderPath = TubeData.I.OutputPath
                };

                var outputPath = Path.Combine(item.OutputFolderPath, item.FileName);
                outputPath = PathUtils.NextAvailablePath(outputPath);

                item.OutputInfo.Refresh(outputPath);
                item.FileName = item.OutputInfo.Name;

                item.Type = Features.DownloadItem.ItemType.File;

                DownloadAll([item], false);
            }
        }
        else
        {
            var urls = new List<string>();

            if (await Share.IsFileUrl(uriProxy.NormalizedUrl))
                urls.Add(uriProxy.NormalizedUrl);
            else
            {
                Status.SetAndNotify(S.Loading);
                var urlsFromDirectoryUrl = await Share.GetFileUrlsInDirectoryUrl(uriProxy.NormalizedUrl);
                Status.SetAndNotify(S.Loaded);

                if (urlsFromDirectoryUrl is null)
                    return;

                urls = urlsFromDirectoryUrl;
            }

            var items = urls.Select(url => new DownloadItem(url)).ToList();
            foreach (var i in items)
            {
                var outputPath = Path.Combine(i.OutputFolderPath, i.FileName);
                outputPath = PathUtils.NextAvailablePath(outputPath);

                i.OutputInfo.Refresh(outputPath);
                i.FileName = i.OutputInfo.Name;
            }

            if (dialogService is not null)
                _ = dialogService.Open(_ => new DownloadFilesDialog(Window, items) { OnDownload = (_) => DownloadAll(_, false) });
        }
    }


    [RelayCommand]
    void Paste() => _ = ClipboardUtils.ExtractText(_ => UrlText = _);

    [RelayCommand]
    void OpenSettingMediaDownloadDialog() => DialogService.From(Window)?.Open(_ => new InstallationInstructionsDialog(Window));

    [RelayCommand]
    void Download() => DownloadAction();

    [RelayCommand]
    void DownloadItem(DownloadItem item)
    {
        bool isTube = item.Type != Features.DownloadItem.ItemType.File;

        if (!RefinedDownloadingItems.Contains(item))
            RefinedDownloadingItems.Add(item);

        if (!isTube)
        {
            item.DownloadRegular();
            item.onCompleted -= DownloadFileCompleted;
            item.onCompleted += DownloadFileCompleted;
        }
        else
        {
            _ = item.DownloadTube(new(TubeData.I.OutputPath, MathUtils.InterpolateValue(TubeData.I.DownloadSpeed, 1, 10, -2, 3), true), null, (status, ex, i) => DownloadFileCompleted(i));
        }
    }

    [RelayCommand]
    void ContinuePauseItem(DownloadItem item)
    {
        if (item.Status.S is BaseStreamItem.S.Processing)
            item.DownloadRegularWithAction(Features.DownloadItem.ActionType.Pause);
        else if (item.Status.S is BaseStreamItem.S.ProcessPaused)
            item.DownloadRegularWithAction(Features.DownloadItem.ActionType.Resume);
        else
        {
            item.onCompleted -= DownloadFileCompleted;
            item.onCompleted += DownloadFileCompleted;
            item.DownloadRegularWithAction(Features.DownloadItem.ActionType.Download);
        }
    }

    [RelayCommand]
    void RemoveItem(DownloadItem item)
    {
        item.DownloadRegularWithAction(Features.DownloadItem.ActionType.Stop);

        RefinedDownloadingItems.Remove(item);
        RefinedDownloadedItems.Remove(item);

        DownloaderData.I.DownloadItems.Remove(item);
        DownloaderData.I.Save();
    }
}