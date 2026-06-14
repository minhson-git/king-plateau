using CommunityToolkit.Mvvm.Input;
using IOApp.Configs;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Annotation;
using IOCore.Collections;
using IOCore.Dialogs;
using IOCore.Files;
using IOCore.Helpers;
using IOCore.Types.Items;
using IOCore.UI;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using RoboSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace IOApp.Dialogs;

[BindingProxy]
internal sealed partial class CopyFromPcToVolumeDialog : BaseBatchProcessVolumeDialog
{
    public SelectionSource<string> CollectionSelection { get; }

    List<FileItem> _defaultFileItems = [];
    public ObservableCollectionEx<FileItem> FileItems { get; } = [];

    public bool Overwrite { get; set => SetAndNotify(ref field, value); }

    public CopyFromPcToVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();

        //

        var collectionOptions = AppData.I.PcToVolumeCollections.Select(i => new OptionItem<string>(i.Id, i.Name)).Prepend(new OptionItem<string>("_", T.Default));

        CollectionSelection = new("_", _ =>
        {
            if (_.SelectedKeyOrDefault == _.DefaultSelectedKey)
                FileItems.ReplaceRange(_defaultFileItems);
            else
            {
                var collection = AppData.I.PcToVolumeCollections.FirstOrDefault(i => i.Id == _.SelectedKeyOrDefault);
                if (collection is not null)
                    FileItems.ReplaceRange(collection.Items.Select(path => new FileItem(path)));
            }
        });

        CollectionSelection.Reset(collectionOptions, CollectionSelection.DefaultSelectedKey);

        FileItems.CollectionChanged += (_, _) =>
        {
            if (CollectionSelection.SelectedKeyOrDefault == CollectionSelection.DefaultSelectedKey)
                _defaultFileItems = [.. FileItems];
        };
    }

    public Action<object, IReadOnlyList<string>> OnDropped => (_, paths) => FileItems.AddRange(paths.Where(path => File.Exists(path) && !FileItems.Any(f => f.InputInfo.FullName == path)).Select(path => new FileItem(path)));

    void FileItem_Tapped(object sender, TappedRoutedEventArgs e) => sender.LetDataContext<FileItem>(_ => SystemUtils.RevealInFileExplorer(_.InputInfo.FullName));

    [RelayCommand]
    async Task AddFiles() =>
        (await Picker.OpenMultipleFiles(Window, picker => picker.FileTypeFilter.Add("*")))
        .Let(_ => FileItems.AddRange(_.Where(s => !FileItems.Any(f => f.InputInfo.FullName == s.Path) && File.Exists(s.Path)).Select(s => new FileItem(s.Path))));

    [RelayCommand]
    async Task AddFolder() =>
        (await Picker.OpenSingleFolder(Window))
        .Let(_ =>
        {
            if (!FileItems.Any(f => f.InputInfo.FullName == _.Path && Directory.Exists(_.Path)))
                FileItems.Add(new FileItem(_.Path));
        });

    [RelayCommand]
    void EmptyFiles() => Tip.Confirm(Window, T.RemoveAll, null, FileItems.Clear, null);

    [RelayCommand]
    void RemoveFile(FileItem item) => FileItems.Remove(item);

    [RelayCommand]
    void SaveCollection()
    {
        if (string.IsNullOrWhiteSpace(AddCollectionTextBox.Text))
        {
            Tip.Message(Window, T.ValueCannotBeEmpty);
            return;
        }

        var dataGroup = new DataGroup<string>(AddCollectionTextBox.Text.Trim(), [.. _defaultFileItems.Select(i => i.InputInfo.FullName)]);
        AppData.I.PcToVolumeCollections.Add(dataGroup);
        AppData.I.Save();

        _defaultFileItems.Clear();

        CollectionSelection.Items.Add(new OptionItem<string>(dataGroup.Id, dataGroup.Name));
        CollectionSelection.SelectByKey(dataGroup.Id);
    }

    [RelayCommand]
    void RenameCollection()
    {
        var dataGroup = AppData.I.PcToVolumeCollections.FirstOrDefault(c => c.Id == CollectionSelection.SelectedKeyOrDefault);
        if (dataGroup is null)
            return;

        if (string.IsNullOrWhiteSpace(RenameCollectionTextBox.Text))
        {
            Tip.Message(Window, T.ValueCannotBeEmpty);
            return;
        }

        dataGroup.Name = RenameCollectionTextBox.Text.Trim();
        AppData.I.Save();

        // Update UI (combobox) to reflect the new name
        CollectionSelection.SelectedItem?.Value = dataGroup.Name;
    }

    [RelayCommand]
    void RemoveCollectionTarget(object sender) =>
        Tip.Confirm(sender as FrameworkElement, T.RemoveCollection, T.RemoveCollectionDesc, () =>
        {
            AppData.I.PcToVolumeCollections.RemoveAll(i => i.Id == CollectionSelection.SelectedKeyOrDefault);
            AppData.I.Save();

            CollectionSelection.Items.RemoveAll(i => i.Key == CollectionSelection.SelectedKeyOrDefault);
            CollectionSelection.SelectByKey(CollectionSelection.DefaultSelectedKey);
        });

    [RelayCommand]
    void CopyFiles()
    {
        var fileItems = FileItems.Where(i => i.InputInfo.IsFile);
        var folderItems = FileItems.Where(i => i.InputInfo.IsFolder);

        _ = ProcessItemsAsync(
            async item =>
            {
                foreach (var fileItem in fileItems)
                {
                    item.Text = fileItem.InputInfo.Name;

                    if (Overwrite)
                        await RCHelper.FastCopyFile(fileItem.InputInfo.FullName, item.Path);
                    else
                    {
                        var outputPath = Path.Combine(item.Path, fileItem.InputInfo.Name);

                        if (PathUtils.IsRootDirectory(outputPath))
                            outputPath = Path.Combine(outputPath, item.Letter);

                        await FileUtils.CopyFileAsync(fileItem.InputInfo.FullName, PathUtils.NextAvailablePath(outputPath), Overwrite, true);
                    }
                }

                foreach (var folderItem in folderItems)
                {
                    item.Text = folderItem.InputInfo.Name;

                    var outputPath = Path.Combine(item.Path, folderItem.InputInfo.Name);

                    if (PathUtils.IsRootDirectory(outputPath))
                        outputPath = Path.Combine(outputPath, folderItem.InputInfo.FullName[0].ToString());

                    if (!Overwrite)
                        outputPath = PathUtils.NextAvailablePath(outputPath);

                    await RCHelper.FastCopyDirectory(folderItem.InputInfo.FullName, outputPath, false, false, name => DispatcherQueue.UI(() => item.Text = name));
                }

                item.Text = string.Empty;
            }, (status, _) => Tip.Message(Window, status.T));

        DialogService.From(this)?.Close();
    }
}