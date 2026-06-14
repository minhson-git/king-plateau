using IOCore;
using IOCore.Annotation;
using IOCore.Base;
using IOCore.Dialogs;
using IOCore.Modules.WMI;
using System;
using static IOApp.Features.Share;

namespace IOApp.Pages;

[NotifyPropertyChanged]
internal partial class BaseInfoDialog : DialogEx
{
    public IOStatus<BaseInfoDialog, S> Status { get; }

    public BaseInfoDialog(WindowEx ex) : base(ex)
    {
        Status = new(this);
        Status.PropertyChanged += (_, _) =>
        {
            if (Status.IsProcessing)
                DriveManager.I.Stop();
            else if (Status.IsProcessed)
            {
                DriveManager.I.Start(true);
                _ = AskSaver.I.ToRate(Window, null, 0, true, TimeSpan.FromDays(2));
            }

            Window.SetBusy(Status.IsBusy);
        };
    }
}
