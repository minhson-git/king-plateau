using IOApp.Gens;
using IOCore.Files;

namespace IOApp.Configs;

internal class Constants
{
    public const int BATCH_LIMIT = 2;
    public static string BatchTrialText { get; } = string.Format(T.BatchLimitMessage, BATCH_LIMIT);
}
