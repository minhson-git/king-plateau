using IOApp.Pages;
using IOCore;
using IOCore.AppManager;
using IOCore.Base;
using IOCore.Dialogs;
using IOCore.Helpers;
using IOCore.LazyQueue;
using IOCore.License;
using IOCore.Modules.WMI;
using IOCore.Premium;
using IOCore.UI;
using IOCore.UI.Behaviors;
using IOCore.Welcome;
using Microsoft.UI.Windowing;
using System;
using System.Linq;

namespace IOApp.Windows;

internal partial class MainWindow : WindowEx
{
    public TitleBarEx TitleBar { get; }
    public NavigationViewEx NavigationView { get; }

    public MainWindow(Config config) : base(config)
    {
        InitializeComponent();

        TitleBar = ResolveTitleBar(_tb);
        NavigationView = ResolveNavigationView(_nv, _f, _ => _.Navigate(typeof(Volumes), null));

        TitleBar.PaneToggleRequested += (_, _) => NavigationView.IsPaneOpen = !NavigationView.IsPaneOpen;
        TitleBar.BackRequested += (_, _) => NavigationView.TryGoBack(null);
    }

    protected override void OnContentFirstLoaded()
    {
        if (!CoreData.I.IsToSAccepted)
            DialogService.From(this)?.Open(WelcomeDialog.Create);
        else
            AppEx.I.LzQueue.Enqueue(new LzAction(() =>
            {
                DispatcherQueue.UI(() =>
                {
                    if (IOLicense.I.Status.IsTrial)
                    {
                        if (AskSaver.I.ShouldDo("AskToBuy", 1, true, TimeSpan.FromHours(1)))
                        {
                            _ = DialogService.From(this)?.Open(PremiumDialog.Create);
                            Menu.ShouldShowOnFirstLoaded = false;
                        }
                        else
                        {
                            var referAppItem = AppSession.I.APP_ITEMS.FirstOrDefault(i => AppSession.I.AppReferenceSlugs.Contains(i.Slug));
                            //if (referAppItem is not null)
                                //DialogService.From(this)?.Open(_ => new AppPromotionDialog(_, referAppItem));
                        }
                    }

                    _ = Menu.TryShowPromotionAsync(PromotionAppItemButton);
                });
            }));

        DriveManager.I.Updated += (_, data) =>
        {
            NavigationView.ExtractPageInCache<Disks>(_ => _.Build(data));
            NavigationView.ExtractPageInCache<Volumes>(_ => _.Build(data));
        };

        NavigationView.Navigate(typeof(Volumes), null);

        DriveManager.I.Start(true);

        Status.SetAndNotify(S.Ready);
    }

    protected override void OnClosing(AppWindowClosingEventArgs e)
    {
        AppWindow.Hide();
        e.Cancel = true;
    }
}

internal abstract partial class MainWindowPage : TypedWindowPageEx<MainWindow> { }