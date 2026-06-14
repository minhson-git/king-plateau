using CommunityToolkit.Mvvm.Input;
using IOApp.Dialogs;
using IOApp.Features;
using IOApp.Pages;
using IOCore;
using IOCore.Base;
using IOCore.Dialogs;
using IOCore.Gens;
using IOCore.License;
using IOCore.Premium;
using IOCore.UI;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using Microsoft.UI.Windowing;
using System;
using System.IO;
using Windows.Win32;
using Windows.Win32.Foundation;
using XMedia.Tube;
using XMedia.Tube.Base;
using XMedia.Tube.Controls;

namespace IOApp;

internal partial class MainWindow : WindowEx
{
    public event Action? OnClipboardUpdated;

    public TitleBarEx TitleBar { get; }
    public NavigationViewEx NavigationView { get; }

    public MainWindow(Config config) : base(config)
    {
        InitializeComponent();

        TitleBar = ResolveTitleBar(_tb);
        NavigationView = ResolveNavigationView(_nv, _f, _ => _.Navigate(typeof(Home), null));

        PInvoke.AddClipboardFormatListener(new(Hwnd));
    }

    protected override void OnContentFirstLoaded()
    {
        if (File.Exists(TubeSaver.I.Saver.Data.YoutubeDLPath))
            TubeManager.I.Initialize(new());

        if (IOLicense.I.Status.IsTrial && AskSaver.I.ShouldDo("AskToBuy", 1, true, TimeSpan.FromHours(1)))
            _ = DialogService.From(this)?.Open(PremiumDialog.Create);

        _ = Menu.TryShowPromotionAsync(PromotionAppItemButton);

        NavigationView.Navigate(typeof(Home), null);

        Dispatch.Async(async () =>
        {
            var needYtDlpUpdate = await Share.CheckForYtDlpUpdate(TubeData.I.YoutubeDLPath);

            if (needYtDlpUpdate)
            {
                var dialogService = DialogService.From(this);
                if(dialogService is not null)
                    await dialogService.Open(_ => new NotifyUpdateDialog(this));
            }
        });

        Status.SetAndNotify(S.Ready);
    }

    protected override void OnClosing(AppWindowClosingEventArgs e) => PInvoke.RemoveClipboardFormatListener(new(Hwnd));

    protected override bool OnProc(HWND HWND, uint msg, WPARAM wParam, LPARAM lParam)
    {
        if (msg is PInvoke.WM_CLIPBOARDUPDATE)
            OnClipboardUpdated?.Invoke();

        return base.OnProc(HWND, msg, wParam, lParam);
    }

    [RelayCommand]
    void ShowSingleDownloaderDialog()
    {
        var downloadConfig = new DownloaderDialogConfig(T.All, null, ModeDownload.VideoAndAudio, false);
        DialogService.From(this)?.Open(_ => new SingleDownloaderDialog(this, downloadConfig));
    }
}

internal abstract class MainWindowPage : TypedWindowPageEx<MainWindow> { }