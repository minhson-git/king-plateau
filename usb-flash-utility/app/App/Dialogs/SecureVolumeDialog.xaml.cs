using CommunityToolkit.Mvvm.Input;
using IOApp.Features;
using IOApp.Gens;
using IOCore;
using IOCore.Base;
using IOCore.Cryptography.FileSecure;
using IOCore.Dialogs;
using IOCore.Files;
using IOCore.Types.Items;
using IOCore.UI.Behaviors;
using IOCore.Utils;
using RoboSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static IOApp.Configs.AppTypes;

namespace IOApp.Dialogs;

internal sealed partial class SecureVolumeDialog : BaseBatchProcessVolumeDialog
{
    public SelectionSource<SecureType> SecureTypeSelection { get; }

    public string Password { get; private set => SetAndNotify(ref field, value); } = string.Empty;
    public string ConfirmPassword { get; private set => SetAndNotify(ref field, value); } = string.Empty;

    public bool IsSecureOrUnsecure { get; private set => SetAndNotify(ref field, value); }

    public bool HasPassword => VolumeChecklist.SourceItems.Any(i => i.SecureType is SecureType.EncryptFilesAndFolders or SecureType.HideAndEncryptFilesAndFolders);

    public SecureVolumeDialog(WindowEx window, VolumeItem? item, IEnumerable<VolumeItem> items) : base(window, item, items)
    {
        InitializeComponent();

        if (item is null)
            items.FirstOrDefault().Let(item => IsSecureOrUnsecure = item.SecureType is SecureType.Unsecured);
        else
            IsSecureOrUnsecure = item.SecureType is SecureType.Unsecured;

        VolumeChecklist.CollectionChanged += (_, _) => Notify(nameof(HasPassword));

        SecureTypeSelection = new(SecureType.Unsecured);
        SecureTypeSelection.Reset(SECURE_TYPES.Where(i => i.Key is not SecureType.Unsecured).Select(i => new OptionItem<SecureType>(i.Key, i.Value.Label)), SecureType.HideFilesAndFolders);

        Password = ConfirmPassword = string.Empty;
    }

    void Secure()
    {
        var password = Password.Trim();
        var confirmPassword = ConfirmPassword.Trim();

        if (SecureTypeSelection.SelectedKeyOrDefault is SecureType.EncryptFilesAndFolders)
        {
            if (password is "")
            {
                Tip.Message(Window, T.PasswordIsNotEmpty, null);
                return;
            }

            if (password != confirmPassword)
            {
                Tip.Message(Window, T.PasswordAndConfirmationPasswordDoNotMatch, null);
                return;
            }
        }

        _ = ProcessItemsAsync(
            async item =>
            {
                if (!FileUtils.HasEnoughFreeSpace(AppDir.DEFAULT_APP_DIR, item.Size - item.FreeSpace))
                    throw new Exception(T.Exception_NotEnoughDiskSpace);

                if (item.SecureType is not SecureType.Unsecured)
                    throw new Exception(T.Exception_VolumeAlreadyLocked);

                if (FileUtils.IsDirectoryEmpty(item.Path))
                    throw new Exception(T.Exception_EmptyDrive);

                if (SecureTypeSelection.SelectedKeyOrDefault is SecureType.HideFilesAndFolders)
                {
                    var filePaths = FileUtils.EnumerateFiles(item.Path, "*").ToList();

                    foreach (var excludedFilePath in item.ExcludedFilePaths)
                        filePaths.Remove(excludedFilePath);

                    foreach (var filePath in filePaths)
                        FileUtils.SetAttributes(filePath, File.GetAttributes(filePath) | FileAttributes.Hidden, true);

                    //

                    var directoryPaths = FileUtils.EnumerateDirectories(item.Path, "*").ToList();

                    foreach (var excludeDirectoryPath in item.ExcludeDirectoryPaths)
                        directoryPaths.Remove(excludeDirectoryPath);

                    foreach (var directoryPath in directoryPaths)
                        FileUtils.SetAttributes(directoryPath, File.GetAttributes(directoryPath) | FileAttributes.Hidden, true);
                }
                else
                {
                    var tempVolumeOnMachinePath = Path.Combine(AppDir.LGetFilePath(AppDir.Type.TemporaryFolder, FormatUtils.UID), item.Letter);

                    await RCHelper.FastCopyDirectory(item.Path, tempVolumeOnMachinePath);

                    await Task.Run(async () =>
                    {
                        var filePaths = FileUtils.EnumerateFiles(tempVolumeOnMachinePath, "*").ToList();
                        filePaths.Remove(VolumeItem.GetMetadataFilePath(tempVolumeOnMachinePath));

                        foreach (var filePath in filePaths)
                        {
                            await CypherFileItem.EncodeOne(filePath, filePath, password, true, true);

                            if (SecureTypeSelection.SelectedKeyOrDefault is SecureType.HideAndEncryptFilesAndFolders)
                                FileUtils.SetAttributes(filePath, File.GetAttributes(filePath) | FileAttributes.Hidden, true);
                        }
                    });

                    await RCHelper.FastMoveDirectory(tempVolumeOnMachinePath, item.Path, true);
                }

                item.SecureType = SecureTypeSelection.SelectedKeyOrDefault;
                item.SaveSecureType(password);

                FileUtils.SetAttributes(EnvironmentUtils.GetHiddenPath(item.Path), File.GetAttributes(EnvironmentUtils.GetHiddenPath(item.Path)) | FileAttributes.Hidden, true);
            },
            (status, _) => Tip.Message(Window, status.T));

        DialogService.From(this)?.Close();
    }

    void Unsecure()
    {
        var password = Password.Trim();

        if (VolumeChecklist.CheckedItems.Any(i => i.SecureType is SecureType.EncryptFilesAndFolders))
            if (password == "")
            {
                Tip.Message(Window, T.PasswordIsNotEmpty, null);
                return;
            }

        _ = ProcessItemsAsync(
            async item =>
            {
                if (!File.Exists(VolumeItem.GetMetadataFilePath(item.Path)) || item.SecureType is SecureType.Unsecured)
                    throw new Exception(T.Exception_VolumeNotLocked);

                if (FileUtils.IsDirectoryEmpty(item.Path))
                    throw new Exception(T.Exception_EmptyDrive);

                item.SecureType = item.SecureType;

                if (item.SecureType is not SecureType.HideFilesAndFolders)
                {
                    PasswordException.ThrowIfNotCorrect(item.GetPassword(), password);

                    await Task.Run(async () =>
                    {
                        var filePaths = FileUtils.EnumerateFiles(item.Path, "*").Where(path => !path.Contains(VolumeItem.GetSystemVolumeInformationPath(item.Path), StringComparison.OrdinalIgnoreCase)).ToList();

                        foreach (var excludedFilePath in item.ExcludedFilePaths)
                            filePaths.Remove(excludedFilePath);

                        foreach (var filePath in filePaths)
                            await CypherFileItem.DecodeOne(filePath, filePath, password, true);
                    });
                }

                if (item.SecureType is not SecureType.EncryptFilesAndFolders)
                {
                    foreach (var filePath in FileUtils.EnumerateFiles(item.Path, "*"))
                        FileUtils.SetAttributes(filePath, File.GetAttributes(filePath) & ~FileAttributes.Hidden, true);

                    var directoryPaths = FileUtils.EnumerateDirectories(item.Path, "*").ToList();
                    directoryPaths.Remove(VolumeItem.GetSystemVolumeInformationPath(item.Path));

                    foreach (var directoryPath in directoryPaths)
                        FileUtils.SetAttributes(directoryPath, File.GetAttributes(directoryPath) & ~FileAttributes.Hidden, true);
                }

                FileUtils.Delete(EnvironmentUtils.GetHiddenPath(item.Path));

                item.SecureType = SecureType.Unsecured;
            },
            (status, _) => Tip.Message(Window, status.T));

        DialogService.From(this)?.Close();
    }

    [RelayCommand]
    void SecureOrUnsecure()
    {
        if (IsSecureOrUnsecure)
            Secure();
        else
            Unsecure();
    }
}