using IOApp.Gens;
using IOApp.Windows;
using IOCore;
using IOCore.Base;
using IOCore.License;
using IOCore.Premium;
using IOCore.Settings;
using IOCore.Welcome;
using Microsoft.UI.Xaml;
using System;
using System.Threading.Tasks;

namespace IOApp;

public partial class App : AppEx
{
    [STAThread]
    static int Main()
    {
        return EP(() =>
        {
            StoreContextProxy.Setup("9NT8LWJV7KZ6",
            [
                new("9PF31HRB4NWL", T._1Month, T.Premium_MonthlyBilling),
                new("9MSWX7FTJ52T", T._6Months, T.Premium_SemiAnnuallyBilling),
                new("9MZ6LKDPJ7WG", T.Premium_BuyOnceUseForever, null, true)
            ]);

            PremiumCore.I.Init(ThemeKind.Lay, ConceptKind.Premium,
            [
                new(null, null, T.Premium_BatchLimitTitle, string.Format(T.Premium_BatchLimitDesc, Configs.Constants.BATCH_LIMIT), null, '\uE734')
            ]);

            WelcomeCore.I.Init(LayoutKind.Lab, ResourceHelper.GetString(nameof(L.ToSUsb), true),
            [
                new("\uECF3", T.WelcomeTitle0, T.WelcomeDesc0),
                new("\uF42F", T.WelcomeTitle1, T.WelcomeDesc1),
                new("\uEA18", T.WelcomeTitle2, T.WelcomeDesc2)
            ]);

#if DEBUG
            IOLicense.DevLicense = IOLicense.License.Default;
#endif

            _ = new App();
        });
    }

    public App()
    {
        InitializeComponent();

        SettingsData.I.StartupSetting.IsForced = true;
        SettingsData.I.Options = SettingsData.SettingOption.Theme | SettingsData.SettingOption.Language | SettingsData.SettingOption.Startup;
    }

    protected override Task OnReady(LaunchActivatedEventArgs args)
    {
        RegisterWindow(new(Role.Main, new(920, 600)), config =>
        {
            var window = new MainWindow(config);
            window.Activate();
            return window;
        }, !SettingsData.I.StartupSetting.Hide);

        _ = Tray.I;

        return Task.CompletedTask;
    }
}