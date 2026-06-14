using IOApp.Configs;
using IOApp.Gens;
using IOCore;
using IOCore.License;
using IOCore.UI.Behaviors;
using System;

namespace IOApp.Features;

internal class Share
{
    public enum S
    {
        Ready,

        Loading,
        Loaded,
        LoadFailed,

        Processing,
        Processed,
        ProcessFailed,
        ProcessPausing,
        ProcessPaused,
        ProcessStopping,
        ProcessStopped,
    }

    /*
        public static void Clean(WindowEx window, VolumeItem item, CleanMode cleanMode)
        {
            var title = cleanMode is CleanMode.Empty ? T.EmptyDriveTitle : T.DeleteEmptyFoldersTitle;
            var desc = cleanMode is CleanMode.Empty ? T.EmptyDriveDesc : T.DeleteEmptyFoldersDesc;

            Tip.Confirm(window,
                string.Format(title, item.Path),
                string.Format(desc, string.Join(", ", item.Path)),
                async () =>
                {
                    try
                    {
                        DriveManager.I.Stop();

                        window.Cover.ShowLoading(true, Cover.CanvasType.Acrylic);

                        if (cleanMode is CleanMode.Empty)
                        {
                            await RoboCommandHelper.FastDeleteDirectory(item.Path, true);
                            item.SecureType = SecureType.Unsecured;
                        }
                        else
                            await RoboCommandHelper.FastMoveDirectory(item.Path, item.Path, true);

                        Tip.Message(window, T.Status_Processed);
                    }
                    catch (Exception ex)
                    {
                        Tip.Message(window, ex.Message);
                    }
                    finally
                    {
                        window.Cover.ShowLoading(false);
                        DriveManager.I.Start(true);
                    }
                }, null);
        }

        public static async Task EjectVolumeItems(IEnumerable<string> volumePaths)
        {
            if (!volumePaths.Any())
                return;

            DriveManager.I.Stop();

            foreach (var path in volumePaths)
                try { await Task.Run(() => DriveEjector.Eject(path, 3, 500, true)); }
                catch { }

            DriveManager.I.Start(true);
        }
    */
}
