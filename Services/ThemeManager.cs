using System.Windows;

namespace SkillFinder;

/// <summary>明暗主题切换（偏好写入 AppSettings）。</summary>
public static class ThemeManager
{
    public static bool IsDark { get; private set; } = true;

    public static void Apply(bool dark, bool persist = true)
    {
        IsDark = dark;
        AppSettings.Dark = dark;

        var merged = Application.Current.Resources.MergedDictionaries;
        var dict = new ResourceDictionary
        {
            Source = new Uri(dark ? "Theme/Dark.xaml" : "Theme/Light.xaml", UriKind.Relative)
        };

        if (merged.Count > 0) merged[0] = dict;
        else merged.Add(dict);

        if (persist) AppSettings.Save();
    }

    public static void Toggle() => Apply(!IsDark);
}
