using IOApp.Features;
using IOApp.Gens;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace IOApp.Configs;

public class AppTypes
{
    public enum CleanMode
    {
        Empty,
        DeleteEmptyFolders
    }

    public static readonly Dictionary<CleanMode, L> CLEAN_MODES = new()
    {
        { CleanMode.Empty,              L.Empty },
        { CleanMode.DeleteEmptyFolders, L.DeleteEmptyFolders },
    };

    public readonly struct SecureTypeInfo(string icon, L label, L info)
    {
        public string Icon { get; } = icon;
        public string Label { get; } = T.S(label);
        public string Info { get; } = T.S(info);
    }

    public static readonly Dictionary<SecureType, SecureTypeInfo> SECURE_TYPES = new()
    {
        { SecureType.Unsecured,                     new("\uE785", L.Unsecured,                     L.Unsecured) },
        { SecureType.HideFilesAndFolders,           new("\uE72E", L.HideFilesAndFolders,           L.Hidden) },
        { SecureType.EncryptFilesAndFolders,        new("\uE72E", L.EncryptFilesAndFolders,        L.Encrypted) },
        { SecureType.HideAndEncryptFilesAndFolders, new("\uE72E", L.HideAndEncryptFilesAndFolders, L.HiddenAndEncrypted) },
    };

    public enum SyncMode
    {
        Sync,
        Copy
    }

    public static readonly Dictionary<SyncMode, L> SYNC_MODES = new()
    {
        { SyncMode.Sync, L.Sync },
        { SyncMode.Copy, L.Copy },
    };
}

public class DataGroup<T>
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<T> Items { get; set; } = [];
    public DateTime CreatedAt { get; init; } = DateTime.Now;

    [JsonIgnore]
    public string Id => CreatedAt.Ticks.ToString();

    public DataGroup() { }

    public DataGroup(string name, List<T> items)
    {
        Name = name;
        Items = items;
    }
}