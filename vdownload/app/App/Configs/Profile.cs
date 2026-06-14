using IOCore.Files;
using System.Collections.Generic;

namespace IOApp.Configs;

internal class Profile
{
    internal static readonly Dictionary<ImageFamily.FamilyType, ImageFamily> _IMAGE_FAMILIES = new(
    [
        #region Standard
        ZFile.CreateMap(ImageFamily.FamilyType.Ai,   true),
        ZFile.CreateMap(ImageFamily.FamilyType.Avif, true),
        ZFile.CreateMap(ImageFamily.FamilyType.Eps,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Heic, true),
        ZFile.CreateMap(ImageFamily.FamilyType.Mpo,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Psd,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Qoi,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Sfw,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Svg,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Tga,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Tiff, true),
        ZFile.CreateMap(ImageFamily.FamilyType.Webp, true),
        ZFile.CreateMap(ImageFamily.FamilyType.Xpm,  true),

        ZFile.CreateMap(ImageFamily.FamilyType.Bmp,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Gif,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Ico,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Jpg,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Png,  true),

        ZFile.CreateMap(ImageFamily.FamilyType.Pbm,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Pcx,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Wbmp, true),
        #endregion

        #region Raw
        ZFile.CreateMap(ImageFamily.FamilyType.Arw,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Cr2,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Dcr,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Dng,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Erf,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Mef,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Nef,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Orf,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Pef,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Raf,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Raw,  true),
        ZFile.CreateMap(ImageFamily.FamilyType.Rw2,  true),
        #endregion
    ]);

    internal static readonly Dictionary<MediaFamily.FamilyType, MediaFamily> _VIDEO_FAMILIES = new(
    [
        #region Video
        ZFile.CreateMap(MediaFamily.FamilyType.V_Dat,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Flv,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Hevc, true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Mxf,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Ogg,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Ogv,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Rm,   true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Swf,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Ts,   true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Vob,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Webm, true),

        ZFile.CreateMap(MediaFamily.FamilyType.V_3gp,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Asf,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Avi,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_M2ts, true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_M4v,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Mkv,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Mov,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Mp4,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Mpeg, true),
        ZFile.CreateMap(MediaFamily.FamilyType.V_Wmv,  true),
        #endregion
    ]);

    internal static readonly Dictionary<MediaFamily.FamilyType, MediaFamily> _AUDIO_FAMILIES = new(
    [
        #region Audio
        ZFile.CreateMap(MediaFamily.FamilyType.A_Ac3,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Amr,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Caf,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Dts,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Dsd,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_M4b,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_M4p,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_M4r,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Mlp,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Midi, true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Ogg,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Opus, true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Tta,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Voc,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Weba, true),

        ZFile.CreateMap(MediaFamily.FamilyType.A_Aac,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Aiff, true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Au,   true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Flac, true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_M4a,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Mp3,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Mp2,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Wav,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Wma,  true),
        ZFile.CreateMap(MediaFamily.FamilyType.A_Wv,   true)
        #endregion
    ]);

    internal static readonly Dictionary<DocumentFamily.FamilyType, DocumentFamily> _DOCUMENT_FAMILIES = new(
    [
        #region Text
        ZFile.CreateMap(DocumentFamily.FamilyType.T_Doc,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.T_Pdf,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.T_Txt,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.T_Rtf,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.T_Odt,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.T_Pages, true),
        #endregion

        #region Presentation
        ZFile.CreateMap(DocumentFamily.FamilyType.P_Ppt,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.P_Key,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.P_Odp,   true),
        #endregion

        #region Sheet
        ZFile.CreateMap(DocumentFamily.FamilyType.S_Xls,   true),
        ZFile.CreateMap(DocumentFamily.FamilyType.S_Ods,   true),
        #endregion

        #region Ebook
        ZFile.CreateMap(DocumentFamily.FamilyType.EB_Epub, true),
        ZFile.CreateMap(DocumentFamily.FamilyType.EB_Mobi, true),
        ZFile.CreateMap(DocumentFamily.FamilyType.EB_Azw,  true),
        ZFile.CreateMap(DocumentFamily.FamilyType.EB_Fb2,  true),
        #endregion
    ]);

    internal static readonly Dictionary<CompressedFamily.FamilyType, CompressedFamily> _COMPRESSED_FAMILIES = new(
    [
        #region Compressed
        ZFile.CreateMap(CompressedFamily.FamilyType.Rar,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Zip,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.SevenZip, true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Arj,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Bz2,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Cab,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Gz,       true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Iso,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Jar,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Lz,       true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Lzh,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Tar,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Uue,      true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Xy,       true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Z,        true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Zipx,     true),
        ZFile.CreateMap(CompressedFamily.FamilyType.Zst,      true),
        #endregion
    ]);
}