using IOApp.Gens;
using System.Collections.Generic;

namespace IOApp.Configs;

internal class AppTypes
{
    public enum SortType
    {
        Newest,
        Oldest,

        A2Z,
        Z2A
    }

    public static readonly Dictionary<SortType, L> SORTS = new()
    {
        { SortType.Newest, L.SortNewest },
        { SortType.Oldest, L.SortOldest },

        { SortType.A2Z,    L.SortA2Z },
        { SortType.Z2A,    L.SortZ2A },
    };

    public enum ModeType
    {
        Serial,
        Parallel,
    };

    public static readonly Dictionary<ModeType, string> MODE_TYPES = new()
    {
        { ModeType.Serial,   "Serial"   },
        { ModeType.Parallel, "Parallel" },
    };

    public enum FileType
    {
        All,
        Image,
        Video,
        Audio,
        Compressed,
        Document,
        Other
    }

    public static readonly Dictionary<FileType, L> FILE_TYPES = new()
    {
        { FileType.All,         L.All        },
        { FileType.Image,       L.Image      },
        { FileType.Video,       L.Video      },
        { FileType.Audio,       L.Audio      },
        { FileType.Document,    L.Document   },
        { FileType.Compressed,  L.Compressed },
        { FileType.Other,       L.Other      },
    };
}