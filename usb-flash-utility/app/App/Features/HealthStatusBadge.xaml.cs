using IOCore.Annotation;
using IOCore.Converters;
using IOCore.Utils;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Windows.Input;

namespace IOApp.Features;

public partial class HealthStatusIconConverter : BaseValueConverter
{
    static readonly string _defaultIcon = "\uE946";

    public override object Convert(object value, Type targetType, object parameter, string language)
    {
        var score = Helper.CastValueOrNull<int>(value);
        if (score is < 0 or > 100)
            return _defaultIcon;

        if (score >= 80 && score <= 100)
            return "\uE930";
        else if (score >= 40)
            return "\uE946";
        else
            return "\uE814";
    }
}

public partial class HealthStatusTextConverter : BaseValueConverter
{
    static readonly string _textDefault = "UNKNOWN";

    public override object Convert(object value, Type targetType, object parameter, string language)
    {
        var score = Helper.CastValueOrNull<int>(value);
        if (score is < 0 or > 100)
            return _textDefault;

        if (score is >= 80 and <= 100)
            return "HEALTHY";
        else if (score >= 60)
            return "SAFE";
        else if (score >= 40)
            return "WARNING";
        else
            return "DANGER";
    }
}

public partial class HealthStatusColorConverter : BaseValueConverter
{
    static readonly SolidColorBrush _defaultBrush = new(ColorHelper.FromArgb(255, 136, 136, 136));

    public override object Convert(object value, Type targetType, object parameter, string language)
    {
        var score = Helper.CastValueOrNull<int>(value);
        if (score is < 0 or > 100)
            return _defaultBrush;

        if (score is >= 80 and <= 100)
            return new SolidColorBrush(ColorHelper.FromArgb(255, 67, 103, 0));
        else if (score >= 60)
            return new SolidColorBrush(ColorHelper.FromArgb(255, 255, 136, 0));
        else if (score >= 40)
            return new SolidColorBrush(ColorHelper.FromArgb(255, 255, 90, 0));
        else
            return new SolidColorBrush(ColorHelper.FromArgb(255, 255, 35, 35));
    }
}

[NotifyPropertyChanged]
internal partial class HealthStatusBadge : StackPanel
{
    static readonly Type _type = typeof(HealthStatusBadge);

    public HealthStatusBadge()
    {
        InitializeComponent();
    }

    //

    public static readonly DependencyProperty ScoreProperty = DependencyProperty.Register(nameof(Score), typeof(int), _type, new(-1,
        (d, e) => d.Var<HealthStatusBadge>(_ => _.Notify(nameof(Score)))));
    public int Score { get => (int)GetValue(ScoreProperty); set => SetValue(ScoreProperty, value); }


    public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(nameof(ActionCommand), typeof(ICommand), _type, new(null));
    public ICommand ActionCommand { get => (ICommand)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }


    public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(nameof(ActionCommandParameter), typeof(object), _type, new(null));
    public object ActionCommandParameter { get => GetValue(ActionCommandParameterProperty); set => SetValue(ActionCommandParameterProperty, value); }

}