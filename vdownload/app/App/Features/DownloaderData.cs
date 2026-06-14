using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using IOCore.Annotation;

namespace IOApp.Features;

[DataSaver]
internal partial class DownloaderData
{
    public partial DownloaderData() { }

    public int ParallelCount { get; set => Set(ref field, value); } = 4;

    public bool AutoCaptureLink { get; set => Set(ref field, value); } = false;

    public List<DownloadItem> DownloadItems { get; set => Set(ref field, [.. value.Take(150)]); } = [];
}

[JsonSerializable(typeof(DownloaderData))]
internal partial class DownloaderDataJsonContext : JsonSerializerContext { }