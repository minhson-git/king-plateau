using IOCore.Annotation;
using IOCore.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;

namespace IOApp.Features;

[NotifyPropertyChanged]
internal partial class FileBadge : StackPanel
{
    static readonly Type _type = typeof(FileBadge);

    public static readonly DependencyProperty ItemProperty = DependencyProperty.Register(nameof(Item), typeof(VolumeItem), _type, new(null,
        (d, e) => d.Var<FileBadge>(_ => _.Notify(nameof(Item)))));
    public VolumeItem Item { get => (VolumeItem)GetValue(ItemProperty); set => SetValue(ItemProperty, value); }

    public FileBadge()
    {
        InitializeComponent();
    }
}