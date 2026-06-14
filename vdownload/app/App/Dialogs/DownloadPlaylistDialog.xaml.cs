using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Annotation;
using IOCore.Base;
using IOCore.Collections;
using IOCore.Dialogs;
using IOCore.Files;
using IOCore.Helpers;
using IOCore.License;
using IOCore.Maths;
using IOCore.Premium;
using IOCore.Types.Items;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using Microsoft.UI.Xaml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using XMedia.Tube;
using XMedia.Tube.Base;
using XMedia.Tube.Items;

namespace IOApp.Dialogs;

[BindingProxy]
[NotifyPropertyChanged]
internal sealed partial class DownloadPlaylistDialog : DialogEx
{
    public IOStatus<DownloadPlaylistDialog, S> Status { get; }

    public UnifiedPlaylistItem? PlaylistItem { get; private set; }

    public ObservableCollectionEx<DownloadItem> UnifiedStreamItems { get; } = [];

    public ObservableCollectionEx<KeyValueItem<Mode, string>> ModeItems { get; } = [];
    public KeyValueItem<Mode, string>? ModeSelected => ModeItems.FirstOrDefault(i => i.IsSelected);

    public SelectionSource<int> QualitySelection { get; }

    public SelectionSource<string> AudioLanguageSelection { get; }

    public Action<List<DownloadItem>>? Action = null;

    public DownloadPlaylistDialog(WindowEx window, List<DownloadItem> unifiedMediaItems) : base(window)
    {
        InitializeComponent();

        Status = new(this);
        Status.PropertyChanged += (_, _) =>
        {
            if (Status.IsProcessed)
                _ = AskSaver.I.ToRate(window, null, 0, true, TimeSpan.FromDays(2));
        };

        //

        var quality = TubeConfig.I.Mode is Mode.VideoDownloader ? (int)VQualityRecord.PremiumQuality : (int)AQualityRecord.PremiumQuality;

        QualitySelection = new(quality, _ =>
        {
            foreach(var item in UnifiedStreamItems)
                item.Quality = _.SelectedKeyOrDefault;
        });

        AudioLanguageSelection = new("auto");

        ModeItems.ReplaceRange(
        [
            new(Mode.VideoDownloader, T.VideoDownloader) { IsSelected = true },
            new(Mode.AudioDownloader, T.MusicDownloader) { IsSelected = false }
        ]);

        UnifiedStreamItems.ReplaceRange(unifiedMediaItems);
        Notify(nameof(UnifiedStreamItems));

        TubeData.I.SkipDownloadedItems = true;

        BuildMediaStreams();
    }

    [RelayCommand]
    void BuildMediaStreams()
    {
        if (ModeSelected?.Key is Mode.VideoDownloader)
        {
            QualitySelection.Items.ReplaceRange(Profile.SUPPORT_VIDEO_QUALITIES.Select(i =>
            {
                var optionItem = new OptionItem<int>((int)i.Quality, $"{i.Name} • {i.CodeName}");

                if (IOLicense.I.Status.IsTrial && i.Quality > VQualityRecord.PremiumQuality)
                {
                    optionItem.Value = $"{PremiumCore.I.ConceptText} • {optionItem.OriginalValue}";
                    optionItem.IsEnabled = false;
                }

                return optionItem;
            }));

            QualitySelection.SelectedIndex = QualitySelection.Items.FindIndex(i => i.Key <= (int)VQualityRecord.PremiumQuality);
        }
        else
        {
            QualitySelection.Items.ReplaceRange(Profile.SUPPORT_AUDIO_QUALITIES.Select(i =>
            {
                var optionItem = new OptionItem<int>((int)i.Quality, $"{i.Name}");

                if (IOLicense.I.Status.IsTrial && i.Quality > AQualityRecord.PremiumQuality)
                {
                    optionItem.Value = $"{PremiumCore.I.ConceptText} • {optionItem.OriginalValue}";
                    optionItem.IsEnabled = false;
                }

                return optionItem;
            }));

            QualitySelection.SelectedIndex = QualitySelection.Items.FindIndex(i => i.Key <= (int)AQualityRecord.PremiumQuality);
        }

        AudioLanguageSelection.Items.ReplaceRange(CultureHelper.COMMON_LANGUAGES.Select(i => new OptionItem<string>(i, CultureHelper.GetRegionName(i))));
        AudioLanguageSelection.SelectedIndex = AudioLanguageSelection.Items.FindIndex(i => i.Key == "auto");
    }

    [RelayCommand]
    void DownloadAll(object sender)
    {
        if (IOLicense.I.Status.IsTrial && UnifiedStreamItems.Count > 3)
            Tip.Confirm(sender as FrameworkElement, T.TrialLimitDownload, null, () => DownloadAllItems());
        else
            DownloadAllItems();
    }

    //async void DownloadAllItems(int index = 0)
    //{
    //    if (Status.IsBusy || UnifiedStreamItems.IsEmpty || PlaylistItem is null || TubeManager.I is null)
    //        if (UnifiedStreamItems.IsEmpty || TubeManager.I is null)
    //            return;

    //    for (var i = index; i < UnifiedStreamItems.Count; i++)
    //        UnifiedStreamItems[i].Status.SetAndNotify(BaseStreamItem.S.ProcessInQueue);

    //    Status.SetAndNotify(S.Processing);

    //    FileUtils.CreateDirectoryIfNotExist(TubeData.I.OutputPath);

    //    foreach (var i in UnifiedStreamItems)
    //    {
    //        i.CancellationTokenSource = new();
    //        i.IsEnabled = false;
    //    }

    //    try
    //    {
    //        var doConvertToMpx = TubeData.I.ConvertToMp4;

    //        if (doConvertToMpx)
    //            Tip.Message(Window, T.ConvertToMpxMessage);

    //        for (int i = index; i < UnifiedStreamItems.Count; i++)
    //        {
    //            if (IOLicense.I.Status.IsTrial)
    //                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(i, TubeConfig.I.TrialLimitPlaylist);

    //            var mediaItem = UnifiedStreamItems.ElementAtOrDefault(i);

    //            try
    //            {
    //                ArgumentNullException.ThrowIfNull(mediaItem);

    //                mediaItem.OutputFolderPath = TubeData.I.OutputPath;
    //                mediaItem.Quality = mediaItem.Quality == 0 ? QualitySelection.SelectedKeyOrDefault : mediaItem.Quality;
    //                mediaItem.DoRemoveAudioFromVideo = TubeData.I.RemoveAudioFromVideo;
    //                mediaItem.AudioLanguageCode = AudioLanguageSelection.SelectedItem?.Key;
    //                mediaItem.DoConvertToMpX = doConvertToMpx;

    //                var languageGroup = mediaItem.UnifiedAudioStreamGroupItems.ElementAtOrDefault(AudioLanguageSelection.SelectedIndex);
    //                var videoStream = mediaItem.VideoStreamInfos.FirstOrDefault(i => QualitySelection.SelectedKeyOrDefault >= i.VideoQuality);

    //                mediaItem.Size = (videoStream?.Size.Bytes ?? 0) + (languageGroup?.AudioStreamInfos.FirstOrDefault()?.Size.Bytes ?? 0);
    //            }
    //            catch (Exception ex)
    //            {
    //                if (ex is OperationCanceledException)
    //                    for (var j = i; j < UnifiedStreamItems.Count; j++)
    //                    {
    //                        UnifiedStreamItems[j].Status.SetAndNotify(BaseStreamItem.S.ProcessPaused);
    //                        mediaItem?.CancellationTokenSource?.Cancel();
    //                    }
    //                else
    //                    mediaItem?.Status.SetAndNotify(BaseStreamItem.S.ProcessFailed);

    //                throw;
    //            }
    //        }

    //        foreach (var i in UnifiedStreamItems)
    //            i.IsEnabled = true;

    //        Status.SetAndNotify(S.Processed);
    //    }
    //    catch (Exception ex)
    //    {
    //        if (ex is OperationCanceledException)
    //        {
    //            Status.SetAndNotify(S.ProcessCanceled);
    //        }
    //        else if (ex is ArgumentOutOfRangeException)
    //        {
    //            for (int j = TubeConfig.I.TrialLimitList; j < UnifiedStreamItems.Count; j++)
    //                UnifiedStreamItems.ElementAtOrDefault(j)?.Cancel();

    //            //Window.Tip.Message(null,
    //            //    R.T(L.DownloadLimitReachedTitle), string.Format(R.T(L.DownloadListLimitReachedSubtitle), TubeConfig.I.TrialLimitPlaylist),
    //            //    async () => await Window.Dialog.Open(PremiumDialog.Create(Window)));

    //            Status.SetAndNotify(S.Processed);
    //        }
    //        else
    //        {
    //            Status.SetAndNotify(S.ProcessFailed);
    //        }
    //    }
    //    finally
    //    {
    //        foreach (var i in UnifiedStreamItems)
    //        {
    //            i.Type = DownloadItem.ItemType.Tube;

    //            if (i.Status.IsProcessInQueue)
    //                i.Status.SetAndNotify(BaseStreamItem.S.Ready);
    //        }

    //        Action?.Invoke([.. UnifiedStreamItems]);

    //        DialogService.From(this)?.Close();
    //    }
    //}

    public Task DownloadItem(UnifiedStreamItem item, DownloadArgs argv, Action? startAction = null, Action? endAction = null)
    {
        if (item.CancellationTokenSource?.IsCancellationRequested ?? false)
            throw new OperationCanceledException();

        Status.SetAndNotify(S.Processing);

        startAction?.Invoke();

        return TubeManager.I.Download(item, argv,
            (s, ex) =>
            {
                item.Status.SetAndNotify(s);

                if (s is BaseStreamItem.S.Processed)
                {
                    _ = AskSaver.I.ToRate(Window, null, 0, true, TimeSpan.FromHours(1));

                    item.Notify(nameof(UnifiedStreamItem.OutputInfo));
                    _lzQueue.Enqueue(item.Thumbnail.ThumbnailLzProcess);
                }

                if (!UnifiedStreamItems.Any(i => i.Status.S is BaseStreamItem.S.Processing))
                {
                    if (s is BaseStreamItem.S.Processed)
                        Status.SetAndNotify(S.Processed);
                    else if (s is BaseStreamItem.S.ProcessCanceled)
                        Status.SetAndNotify(S.ProcessCanceled);
                    else
                        Status.SetAndNotify(S.ProcessFailed);
                }

                endAction?.Invoke();
            }
        );
    }


    async void DownloadAllItems(int index = 0)
    {
        if (Status.IsBusy || UnifiedStreamItems.IsEmpty || PlaylistItem is null)
            return;

        Status.SetAndNotify(S.Processing);

        PlaylistItem.Status.SetAndNotify(BaseStreamItem.S.Processing);

        foreach (var i in UnifiedStreamItems.Skip(index))
            i.Status.SetAndNotify(BaseStreamItem.S.ProcessInQueue);

        PlaylistItem.OutputFolderPath = PathUtils.NextAvailablePath(Path.Combine(TubeData.I.OutputPath, PathUtils.GetValidFileName(PlaylistItem.Title) ?? string.Empty));
        FileUtils.CreateDirectoryIfNotExist(PlaylistItem.OutputFolderPath);

        foreach (var i in UnifiedStreamItems)
        {
            i.CancellationTokenSource = new();
            i.IsEnabled = false;
        }

        try
        {
            var doConvertToMpx = TubeData.I.ConvertToMp4;

            if (doConvertToMpx)
                Tip.Message(Window, T.ConvertToMpxMessage);

            for (int i = index; i < UnifiedStreamItems.Count; i++)
            {
                if (IOLicense.I.Status.IsTrial)
                    ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(i, TubeConfig.I.TrialLimitPlaylist);

                var streamItem = UnifiedStreamItems.ElementAtOrDefault(i);

                try
                {
                    ArgumentNullException.ThrowIfNull(streamItem);

                    if (TubeConfig.I.Mode is Mode.VideoDownloader)
                        streamItem.Quality = QualitySelection.SelectedKeyOrDefault;
                    else if (TubeConfig.I.Mode is Mode.AudioDownloader)
                        streamItem.AudioBitrate = QualitySelection.SelectedKeyOrDefault * 1024;
                    streamItem.DoRemoveAudioFromVideo = TubeData.I.RemoveAudioFromVideo;
                    streamItem.AudioLanguageCode = AudioLanguageSelection.SelectedKeyOrDefault;
                    streamItem.DoConvertToMpX = doConvertToMpx;

                    await DownloadItem(streamItem, new(PlaylistItem.OutputFolderPath, MathUtils.InterpolateValue(TubeData.I.DownloadSpeed, 1, 10, -2, 3), true));
                }
                catch (Exception ex)
                {
                    if (ex is OperationCanceledException)
                        for (var j = i; j < UnifiedStreamItems.Count; j++)
                        {
                            UnifiedStreamItems[j].Status.SetAndNotify(BaseStreamItem.S.ProcessCanceled);
                            streamItem?.CancellationTokenSource?.Cancel();
                        }
                    else
                        streamItem?.Status.SetAndNotify(BaseStreamItem.S.ProcessFailed);

                    throw;
                }

                await Task.Delay(TubeConfig.SLEEP_DURATION);
            }

            foreach (var i in UnifiedStreamItems)
                i.IsEnabled = true;

            PlaylistItem.Status.SetAndNotify(BaseStreamItem.S.Processed);

            Status.SetAndNotify(S.Processed);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
            {
                PlaylistItem.Status.SetAndNotify(BaseStreamItem.S.ProcessCanceled);
                Status.SetAndNotify(S.ProcessCanceled);
            }
            else if (ex is ArgumentOutOfRangeException)
            {
                for (int j = TubeConfig.I.TrialLimitList; j < UnifiedStreamItems.Count; j++)
                    UnifiedStreamItems.ElementAtOrDefault(j)?.Cancel();

                Tip.Message(Window,
                    T.Info_DownloadLimitReachedTitle, string.Format(T.Info_DownloadLimitReachedSubtitle, TubeConfig.I.TrialLimitPlaylist),
                    async () =>
                    {
                        var dialogService = DialogService.From(this);
                        if (dialogService is not null)
                            await dialogService.Open(PremiumDialog.Create);
                    });

                PlaylistItem.Status.SetAndNotify(BaseStreamItem.S.Processed);
                Status.SetAndNotify(S.Processed);
            }
            else
            {
                PlaylistItem.Status.SetAndNotify(BaseStreamItem.S.ProcessFailed);
                Status.SetAndNotify(S.ProcessFailed);
            }
        }
        finally
        {
            foreach (var i in UnifiedStreamItems)
                if (i.Status.IsProcessInQueue)
                    i.Status.SetAndNotify(BaseStreamItem.S.Ready);
        }
    }
}