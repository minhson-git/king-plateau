using CommunityToolkit.Mvvm.Input;
using IOApp.Gens;
using IOCore;
using IOCore.Annotation;
using IOCore.Dialogs;
using IOCore.Files;
using System;
using System.Collections.Generic;
using System.IO;
using XMedia.Tube;
using XMedia.Tube.Base;
using YoutubeDLSharp;

namespace IOApp.Dialogs;

[NotifyPropertyChanged]
internal sealed partial class NotifyUpdateDialog : DialogEx
{
    public bool FileDragged { get; set => SetAndNotify(ref field, value); } = false;
    public string Message { get; set => SetAndNotify(ref field, value); } = string.Empty;

    public string YoutubeDLPath
    {
        get;
        set
        {
            if (SetAndNotify(ref field, value))
                CopyToExternal(field);
        }
    } = TubeData.I.YoutubeDLPath;

    public NotifyUpdateDialog(WindowEx window) : base(window)
    {
        InitializeComponent();
    }

    public Action<object, IReadOnlyList<string>> OnDropped => (_, storageItems) => YoutubeDLPath = storageItems[0];

    void CopyToExternal(string? binaryPath)
    {
        try
        {
            if (binaryPath is null || !File.Exists(binaryPath))
                throw new Exception();

            FileUtils.EnsureDirectoryForFile(TubeData.I.YoutubeDLPath);
            FileUtils.Copy(binaryPath, TubeData.I.YoutubeDLPath, true, true);

            var ytDlp = new YoutubeDL()
            {
                YoutubeDLPath = TubeData.I.YoutubeDLPath,
            };
            var version = ytDlp.GetVersion();

            Message = string.Format(T.ValidFileDesc, version);
        }
        catch
        {
            Message = T.InvalidFileDesc;
        }
        finally
        {
            FileDragged = true;
        }
    }

    [RelayCommand]
    void Apply()
    {
        TubeManager.I.Refresh(new());
        DialogService.From(this)?.Close();
    }
}