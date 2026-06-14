using Downloader;
using IOCore;
using IOCore.Files;
using IOCore.Helpers;
using IOCore.Maths;
using IOCore.Utils;
using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using XMedia.Tube;
using XMedia.Tube.Base;
using XMedia.Tube.Items;

namespace IOApp.Features;

public partial class DownloadItem : UnifiedStreamItem
{
    public enum ActionType
    {
        Download,
        Resume,
        Pause,
        Stop,
    }

    public enum ItemType
    {
        Tube,
        File
    }

    public new IOStatus<DownloadItem, S> Status { get; }

    //

    public ItemType Type { get; set; } = ItemType.File;

    public string FileName { get; set => SetAndNotify(ref field, value); } = string.Empty;

    public string OutputFolderPath { get; set => SetAndNotify(ref field, value); } = string.Empty;

    public DateTime CreatedAt { get; set => SetAndNotify(ref field, value); }

    //

    public long Speed
    {
        get;
        set
        {
            if (SetAndNotify(ref field, value))
                Notify(nameof(SpeedText));
        }
    } = 0;
    public string SpeedText => $"{FileUtils.GetReadableByteSizeText(Math.Max(Speed, 0))}/s";

    public TimeSpan RemainingTime { get; set => SetAndNotify(ref field, value); } = TimeSpan.Zero;

    public Action<DownloadItem>? onCompleted;

    DownloadService? DownloadService;

    //
    public DownloadItem() : this(string.Empty) { }

    public DownloadItem(string url) : base()
    {
        Status = new(this);

        Url = url;
        FileName = HttpUtility.UrlDecode(Path.GetFileName(url));

        CreatedAt = DateTime.Now;
        IsEnabled = true;
    }

    public async void DownloadRegularWithAction(ActionType type)
    {
        try
        {
            if (DownloadService is null)
                return;

            if (type is ActionType.Download or ActionType.Resume)
            {
                Status.SetAndNotify(S.Processing);

                if (DownloadService.IsPaused)
                    DownloadService.Resume();
                else
                {
                    if (OutputInfo == null)
                    {
                        var outputFilePath = Path.Combine(OutputFolderPath, FileName);
                        outputFilePath = PathUtils.NextAvailablePath(outputFilePath);
                        OutputInfo = new(outputFilePath);

                        FileName = OutputInfo.Name;
                    }

                    Percent = 0;
                    await DownloadService.DownloadFileTaskAsync(Url, OutputInfo.FullName, CancellationTokenSource?.Token ?? default);
                }
            }
            else if (type is ActionType.Pause)
            {
                DownloadService.Pause();
                Status.SetAndNotify(S.ProcessPaused);
            }
            else if (type is ActionType.Stop)
            {
                DownloadService.DownloadStarted -= DownloadStarted;

                try
                {
                    await DownloadService.CancelTaskAsync();
                    await DownloadService.Clear();
                }
                catch { }
                finally
                {
                    CleanupDownloadService();
                }

                Status.SetAndNotify(S.ProcessStopped);
            }
        }
        catch (Exception e)
        {
            Status.SetAndNotify(S.ProcessFailed);
            Logger.Log(e.Message);

            CleanupDownloadService();
        }
    }

    public void DownloadRegular()
    {
        DownloadService ??= new(new DownloadConfiguration()
        {
            ChunkCount = 4,
            MaximumBytesPerSecond = 1024 * 1024 * 10,
            MaximumMemoryBufferBytes = 1024 * 1024 * 20,
            ParallelDownload = true,
            ParallelCount = 4,
        });

        DownloadService.DownloadStarted += DownloadStarted;
        DownloadService.DownloadProgressChanged += DownloadProgressChanged;
        DownloadService.DownloadFileCompleted += DownloadFileCompleted;

        if (Status.IsReady)
            DownloadRegularWithAction(ActionType.Download);
        else if (Status.IsProcessPaused)
            DownloadRegularWithAction(ActionType.Download);
    }

    void DownloadStarted(object? sender, DownloadStartedEventArgs e)
    {
        AppEx.I.DispatcherQueue.UI(() =>
        {
            Size = e.TotalBytesToReceive;
            Status.SetAndNotify(S.Processing);
        });
    }

    void DownloadProgressChanged(object? sender, DownloadProgressChangedEventArgs e)
    {
        AppEx.I.DispatcherQueue.UI(() =>
        {
            double percentVal = (double)e.ReceivedBytesSize / e.TotalBytesToReceive * 100;
            Percent = (int)Math.Clamp(percentVal, 0, 100);
            Speed = (long)e.BytesPerSecondSpeed;

            var speedVal = Math.Max(e.BytesPerSecondSpeed, 1);
            RemainingTime = TimeSpan.FromSeconds((Size - e.ReceivedBytesSize) / speedVal);
        });
    }

    void DownloadFileCompleted(object? sender, AsyncCompletedEventArgs e)
    {
        AppEx.I.DispatcherQueue.UI(() =>
        {
            RemainingTime = TimeSpan.FromSeconds(0);

            if (!e.Cancelled && e.Error is null)
            {
                Percent = 100;
                OutputInfo.Refresh();
                Status.SetAndNotify(S.Processed);
            }
            else
            {
                if (e.Cancelled)
                    Status.SetAndNotify(S.ProcessStopped);
                else if (e.Error is not null)
                    Status.SetAndNotify(S.ProcessFailed);
            }

            if (Status.S is S.Processed)
            {
                OutputInfo = new(Path.Combine(OutputFolderPath, FileName));
                Notify(nameof(OutputInfo));
            }

            CleanupDownloadService();

            onCompleted?.Invoke(this);
        });
    }

    private void CleanupDownloadService()
    {
        if (DownloadService is null)
            return;

        DownloadService.DownloadStarted -= DownloadStarted;
        DownloadService.DownloadProgressChanged -= DownloadProgressChanged;
        DownloadService.DownloadFileCompleted -= DownloadFileCompleted;

        DownloadService.Dispose();
        DownloadService = null;
    }

    //

    public DownloadItem(UnifiedStreamItem mediaItem) : this(mediaItem.Url ?? string.Empty)
    {
        Title = mediaItem.Title;
        ThumbnailUrl = mediaItem.ThumbnailUrl;
        IsPrivate = mediaItem.IsPrivate;

        //VideoStreamInfos = mediaItem.VideoStreamInfos;
        //UnifiedAudioStreamGroupItems = mediaItem.UnifiedAudioStreamGroupItems;

        Duration = mediaItem.Duration;
        Quality = mediaItem.Quality;
        AudioBitrate = mediaItem.AudioBitrate;
        AudioCodec = mediaItem.AudioCodec;
        AudioLanguageCode = mediaItem.AudioLanguageCode;

        Resolution = mediaItem.Resolution;
        Size = mediaItem.Size;

        CreatedAt = DateTime.Now;
        IsEnabled = true;
    }

    public Task DownloadTube(DownloadArgs argv, Action? startAction = null, Action<BaseStreamItem.S, Exception?, DownloadItem>? endAction = null)
    {
        Status.SetAndNotify(S.Processing);
        startAction?.Invoke();

        return TubeManager.I.Download(this,
            new(TubeData.I.OutputPath, MathUtils.InterpolateValue(TubeData.I.DownloadSpeed, 1, 10, -2, 3), true),
            (status, ex) =>
            {
                RemainingTime = TimeSpan.Zero;
                Status.SetAndNotify(status);

                if (status is S.Processed)
                    Notify(nameof(OutputInfo));

                endAction?.Invoke(status, ex, this);
            });
    }
}