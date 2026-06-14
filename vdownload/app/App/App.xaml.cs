using IOApp.Gens;
using IOCore;
using IOCore.License;
using IOCore.Premium;
using Microsoft.UI.Xaml;
using System;
using System.Threading.Tasks;
using XMedia;
using XMedia.Tube;

namespace IOApp;

public partial class App : AppEx
{
    static App()
    {
        StoreContextProxy.Setup("9N2LKXZLN36X",
        [
            new("9NHV7W49RL6C", T._1Month, T.Premium_MonthlyBilling),
            new("9N75TQKT0T99", T._6Months, T.Premium_SemiAnnuallyBilling),
            new("9PG1V9N5ZRXV", T.Premium_BuyOnceUseForever, null, true)
        ]);

        PremiumCore.I.Init(ThemeKind.Cypher, ConceptKind.Premium,
        [
            new(null, null, T.Premium_Title0, T.Premium_Headline0, null, '\uF0E9'),
            new(null, null, T.Premium_Title1, T.Premium_Headline1, null, '\uF0E9'),
            new(null, null, T.Premium_Title2, T.Premium_Headline2, null, '\uF0E9'),
        ]);

        MediaContext.Init(null, null, null, new(Mode.VideoDownloader, Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)));

#if DEBUG
        IOLicense.DevLicense = IOLicense.License.Premium;
#endif
    }

    public App()
    {
        InitializeComponent();
    }

    protected override Task OnReady(LaunchActivatedEventArgs args)
    {
        RegisterWindow(new(Role.Main, new(1000, 640)), config =>
        {
            var window = new MainWindow(config);
            window.Activate();
            return window;
        }, true);

        return Task.CompletedTask;
    }

    [STAThread]
    static int Main() => EP(() => _ = new App());
}
