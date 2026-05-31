using System.Windows;
using Application = System.Windows.Application;

namespace HRC;

public partial class App : Application
{
    public static void ApplyTheme(string theme)
    {
        var uri = new Uri($"Themes/{theme}.xaml", UriKind.Relative);
        var dict = new ResourceDictionary { Source = uri };
        var merged = Current.Resources.MergedDictionaries;
        merged.Clear();
        merged.Add(dict);
    }
}
