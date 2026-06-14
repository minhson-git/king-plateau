using IOCore;
using IOCore.Annotation;
using IOCore.Collections;
using IOCore.Modules.WMI;
using IOCore.Saver;
using IOCore.Types;
using IOCore.Types.Items;
using IOCore.Utils;
using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.Json.Serialization;
using static IOApp.Configs.AppTypes;
using static IOCore.Utils.DriveTypes;

namespace IOApp.Features;

public enum SecureType
{
    Unsecured,
    HideFilesAndFolders,
    EncryptFilesAndFolders,
    HideAndEncryptFilesAndFolders
}

public struct DiskInfo(Disk disk)
{
    public int Number { get; set; } = StorageProps.Index(disk.ManagementObject);
    public string Caption { get; set; } = DiskProps.Caption(disk.ManagementObject);
    public string Model { get; } = StorageProps.Model(disk.ManagementObject);
    public string DeviceID { get; } = DiskProps.DeviceID(disk.ManagementObject);
    public string SerialNumber { get; } = DiskProps.SerialNumber(disk.ManagementObject);
    public string Status { get; set; } = StorageProps.Status(disk.ManagementObject);
    public string BusType { get; } = DiskProps.ComputeBusType(disk.ManagementObject);
    public string FirmwareRevision { get; } = DiskProps.FirmwareRevision(disk.ManagementObject);
    public int Partitions { get; } = DiskProps.Partitions(disk.ManagementObject);
    public string Vendor { get; } = DiskProps.ComputeVendor(disk.ManagementObject);

    public DriveKindInfo DriveKindInfo { get; } = DRIVE_KINDS[disk.Kind];

    public void Update(string diskCaption/*, string serialNumber, string deviceId*/)
    {
        Caption = diskCaption;
        //Model = serialNumber;
        //DeviceID = deviceId;
    }
}

public partial class StorageItem : BaseItem, IDisposable
{
    public enum S
    {
        Loading,
        Ready,

        ProcessInQueue,
        Processing,

        Processed,
        ProcessFailed,

        ProcessPaused,
        ProcessStopped
    };

    public IOStatus<StorageItem, S> Status { get; }

    public ManagementObject ManagementObject { get; protected set; }
    public DiskInfo DiskInfo { get; protected set; }

    public virtual int Index => StorageProps.Index(ManagementObject);
    public long Size => StorageProps.Size(ManagementObject);
    public int Score { get; set; } = -1;

    public StorageItem(Disk disk, ManagementObject managementObject)
    {
        Status = new(this);
        ManagementObject = managementObject;
        DiskInfo = new DiskInfo(disk);
    }

    public virtual void Dispose()
    {
        ManagementObject.Dispose();
        GC.SuppressFinalize(this);
    }
}

public partial class DiskItem : StorageItem
{
    public Disk Disk { get; protected set; }

    public long FreeSpace => VolumeItems.Sum(i => i.FreeSpace);
    public bool IsSecured => VolumeItems.Any(i => i.SecureType is not SecureType.Unsecured);

    public ObservableCollectionEx<VolumeItem> VolumeItems { get; } = [];

    public DiskItem(Disk disk) : base(disk, disk.ManagementObject)
    {
        Disk = disk;
        VolumeItems.ReplaceRange(disk.Volumes.Select(volume => new VolumeItem(disk, volume)));
    }

    public override void Dispose()
    {
        foreach (var volume in VolumeItems)
            volume.Dispose();

        base.Dispose();
    }
}

public partial class VolumeItem : StorageItem
{
    public override int Index => base.Index + 1;

    public string Letter => VolumeProps.Name(ManagementObject);
    public string LetterWithSemicolon => VolumeProps.ComputeLetterWithSemicolon(ManagementObject);
    public string Path => VolumeProps.ComputePath(ManagementObject);

    public string Name => VolumeProps.VolumeName(ManagementObject, "USB Drive");

    public string FileSystem => VolumeProps.FileSystem(ManagementObject);
    public string VolumeStatus => VolumeProps.Status(ManagementObject);
    public long FreeSpace => VolumeProps.FreeSpace(ManagementObject);
    public string SerialNumber => VolumeProps.VolumeSerialNumber(ManagementObject);

    public long UsedSize => Size - FreeSpace;

    public string UsedPercentText
    {
        get
        {
            if (Size == 0)
                return "0%";

            double percentage = ((double)UsedSize / Size) * 100;

            return $"{percentage:0}%";
        }
    }

    public SecureType SecureType
    {
        get;
        set
        {
            if (SetAndNotify(ref field, value))
                Notify(nameof(SecureTypeInfo));
        }
    }

    public SecureTypeInfo SecureTypeInfo => SECURE_TYPES[SecureType];

    public void SaveSecureType(string? password)
    {
        var secureMetadataSaver = new Saver<SecureMetadata>(SecureMetadataJsonContext.Default.SecureMetadata, true, null, GetMetadataFilePath(Path));
        secureMetadataSaver.Data.Password = password ?? string.Empty;
        secureMetadataSaver.Data.SecureType = SecureType;
        secureMetadataSaver.Save();
    }

    public void LoadSecureType()
    {
        if (File.Exists(GetMetadataFilePath(Path)))
        {
            var secureMetadataSaver = new Saver<SecureMetadata>(SecureMetadataJsonContext.Default.SecureMetadata, true, null, GetMetadataFilePath(Path));
            SecureType = secureMetadataSaver.Data.SecureType;
        }
        else
            SecureType = SecureType.Unsecured;
    }

    public string GetPassword()
    {
        var secureMetadataSaver = new Saver<SecureMetadata>(SecureMetadataJsonContext.Default.SecureMetadata, true, null, GetMetadataFilePath(Path));
        return secureMetadataSaver.Data.Password;
    }

    public VolumeItem(Disk disk, Volume volume) : base(disk, volume.ManagementObject)
    {
        DiskInfo = new(disk);

        LoadSecureType();
    }

    public void Refresh(ManagementObject volume, string diskCaption/*, string serialNumber, string deviceId*/)
    {
        ManagementObject = volume;

        DiskInfo.Update(diskCaption/*, serialNumber, deviceId*/);

        LoadSecureType();
        NotifyAll();
    }

    //

    #region Metadata

    public static string GetSystemVolumeInformationPath(string drivePath) => System.IO.Path.Combine(drivePath, "System Volume Information");
    public static string GetDataFolderPath(string drivePath) => EnvironmentUtils.GetHiddenPath(drivePath, "io-data");
    public static string GetMetadataFilePath(string drivePath) => EnvironmentUtils.GetHiddenPath(drivePath);

    #endregion

    public string[] ExcludedFilePaths => [GetMetadataFilePath(Path)];
    public string[] ExcludeDirectoryPaths => [GetSystemVolumeInformationPath(Path), GetDataFolderPath(Path)];
}

[DataSaver(false)]
public partial class SecureMetadata
{
    public partial SecureMetadata() { }

    public SecureType SecureType { get; set; } = SecureType.Unsecured;
    public string Password { get; set; } = string.Empty;
}

[JsonSerializable(typeof(SecureMetadata))]
public partial class SecureMetadataJsonContext : JsonSerializerContext { }

//

public partial class VolumeCheckableItem(VolumeItem source, bool isChecked = false) : CheckableItem<VolumeItem>(source, isChecked) { }
public partial class DiskCheckableItem(DiskItem source, bool isChecked = false) : CheckableItem<DiskItem>(source, isChecked) { }
