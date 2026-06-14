using IOApp.Configs;
using IOCore.Annotation;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace IOApp.Features;

[DataSaver]
public partial class AppData
{
    public partial AppData() { }

    public string OutputPath { get; set => Set(ref field, value); } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public List<DataGroup<string>> PcToVolumeCollections { get; set => Set(ref field, value); } = [];
}

[JsonSerializable(typeof(AppData))]
partial class AppDataJsonContext : JsonSerializerContext { }