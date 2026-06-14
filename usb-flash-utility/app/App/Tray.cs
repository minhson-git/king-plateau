using IOApp.Gens;
using IOApp.Pages;
using IOApp.Windows;
using IOCore;
using IOCore.Dialogs;
using IOCore.License;
using IOCore.Modules.TrayIcon;
using IOCore.Modules.WMI;
using IOCore.Premium;
using IOCore.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Linq;

namespace IOApp;

public partial class Tray : BaseTray<Tray>
{
    MenuFlyoutItem? _premiumItem;

    MenuFlyoutItem? _volumeItem;
    MenuFlyoutItem? _diskItem;
    MenuFlyoutItem? _ejectItem;

    Tray()
    {
        DriveManager.I.Updated += (_, data) =>
        {
            _volumeItem?.Text = $"{T.Volumes} ({data.Volumes.Count})";
            _diskItem?.Text = $"{T.Disks} ({data.Disks.Count})";
        };

        DriveManager.I.Start(true);
    }

    protected override void OnMenuCreating(MenuFlyout menu)
    {
        MenuFlyoutItem item;

        item = _volumeItem = new() { Text = T.Volumes, Icon = new FontIcon { Glyph = "\uEB05" } };
        item.Click += (_, _) =>
            AppEx.LoadWindow<MainWindow>(_ =>
            {
                _.Activate();
                if (_.Status.IsNotBusy)
                    _.NavigationView.Navigate(typeof(Volumes), null);
            });
        menu.Items.Add(item);

        item = _diskItem = new() { Text = T.Disks, Icon = new FontIcon { Glyph = "\uEDA2" } };
        item.Click += (_, _) =>
            AppEx.LoadWindow<MainWindow>(_ =>
            {
                _.Activate();
                if (_.Status.IsNotBusy)
                    _.NavigationView.Navigate(typeof(Disks), null);
            });
        menu.Items.Add(item);

        item = _ejectItem = new() { Text = T.SafelyEjectAllUsbs, Icon = new FontIcon { Glyph = "\uF847" } };
        item.Click += (_, _) =>
            AppEx.LoadWindow<MainWindow>(_ =>
            {
                _.Activate();
                if (_.Status.IsNotBusy)
                    _.NavigationView.Navigate(typeof(Disks), null).Var<Disks>(_ => _.EjectVolumeItems(_.RefinedDisks.SelectMany(i => i.VolumeItems)));
            });
        menu.Items.Add(item);
    }

    protected override void OnMenuCreated(MenuFlyout menu)
    {
        MenuFlyoutItem item;

        item = _premiumItem = new() { Text = PremiumCore.I.ConceptText, Icon = new FontIcon { Glyph = "\uE728" } };
        item.Click += (_, _) =>
            AppEx.LoadWindow<MainWindow>(_ =>
            {
                _.Activate();
                DialogService.From(_)?.Open(PremiumDialog.Create);
            });
        menu.Items.Add(item);
    }

    protected override void OnLicenseStatusChanged()
    {
        _ejectItem?.Text = IOLicense.I.Status.IsPremium ? T.SafelyEjectAllUsbs : $"{T.SafelyEjectAllUsbs} • {PremiumCore.I.ConceptText}";
        _ejectItem?.IsEnabled = IOLicense.I.Status.IsPremium;

        _premiumItem?.Visibility = IOLicense.I.Status.IsTrial ? Visibility.Visible : Visibility.Collapsed;
    }
}