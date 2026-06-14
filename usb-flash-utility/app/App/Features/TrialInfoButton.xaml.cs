using IOApp.Configs;
using IOApp.Gens;
using Microsoft.UI.Xaml.Controls;

namespace IOApp.Features;

internal partial class TrialInfoButton : StackPanel
{
    public string Title => string.Format(T.BatchLimit, Constants.BATCH_LIMIT);
    public string Desc => string.Format(T.BatchLimitDesc, Constants.BATCH_LIMIT);

    public TrialInfoButton()
    {
        InitializeComponent();
    }
}
