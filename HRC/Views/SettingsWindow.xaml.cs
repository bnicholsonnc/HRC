using HRC.Services;
using System.Windows;
using System.Windows.Controls;
using WinForms = System.Windows.Forms;

namespace HRC;

public partial class SettingsWindow : Window
{
    public AppSettings Result { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();
        Result = current;
        TbCallsign.Text  = current.Callsign;
        TbSdrUrl.Text    = current.SdrUrl;
        TbConfigDir.Text = current.SdrConfigDir;
        RbDark.IsChecked  = current.Theme != "Light";
        RbLight.IsChecked = current.Theme == "Light";

        // Load and select timezone — use index to avoid WPF SelectedItem quirks
        var zones = TimeZoneInfo.GetSystemTimeZones().ToList();
        CbTimeZone.ItemsSource = zones;
        int tzIdx = zones.FindIndex(z => z.Id == current.TimeZoneId);
        if (tzIdx < 0) tzIdx = zones.FindIndex(z => z.Id == "UTC");
        CbTimeZone.SelectedIndex = Math.Max(0, tzIdx);
        CbTimeZone.SelectionChanged += CbTimeZone_SelectionChanged;
        UpdateTzPreview();

        // Select matching date format item
        foreach (ComboBoxItem item in CbDateFormat.Items)
            if ((string)item.Tag == current.DateTimeFormat)
            { CbDateFormat.SelectedItem = item; break; }
        if (CbDateFormat.SelectedItem == null) CbDateFormat.SelectedIndex = 0;
        UpdateFormatPreview();
    }

    private void CbTimeZone_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateTzPreview();

    private void UpdateTzPreview()
    {
        if (TbTzPreview == null) return;
        var tz = CbTimeZone.SelectedItem as TimeZoneInfo;
        if (tz == null) { TbTzPreview.Text = ""; return; }
        var local  = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        var offset = tz.GetUtcOffset(DateTime.UtcNow);
        var sign   = offset >= TimeSpan.Zero ? "+" : "-";
        TbTzPreview.Text = $"Current time: {local:yyyy-MM-dd HH:mm}  (UTC{sign}{Math.Abs(offset.Hours):D2}:{Math.Abs(offset.Minutes):D2})";
    }

    private void CbDateFormat_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateFormatPreview();

    private void UpdateFormatPreview()
    {
        if (TbFormatPreview == null || CbDateFormat.SelectedItem is not ComboBoxItem item) return;
        var fmt = (string)item.Tag;
        TbFormatPreview.Text = $"Preview: {DateTime.UtcNow.ToString(fmt)}Z";
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        App.ApplyTheme(RbLight.IsChecked == true ? "Light" : "Dark");
    }

    private async void BtnTest_Click(object sender, RoutedEventArgs e)
    {
        BtnTest.IsEnabled = false;
        TbTestResult.Text = "Testing…";
        var svc = new SdrPlusService { BaseUrl = TbSdrUrl.Text.Trim(), ConfigDir = TbConfigDir.Text.Trim() };
        var info = await svc.FetchAsync();
        svc.Dispose();
        TbTestResult.Text = info != null
            ? $"✓ {(info.IsLive ? "Live" : "Config file")} — {info.FrequencyHz / 1_000_000:F3} MHz  {info.Mode}"
            : "✗ Could not connect. Check rigctl is enabled and the config folder is set.";
        BtnTest.IsEnabled = true;
    }

    private void BtnBrowse_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new WinForms.FolderBrowserDialog
        {
            Description = "Select the SDR++ folder containing config.json",
            UseDescriptionForTitle = true,
            SelectedPath = TbConfigDir.Text,
        };
        if (dlg.ShowDialog() == WinForms.DialogResult.OK)
            TbConfigDir.Text = dlg.SelectedPath;
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var fmtItem = CbDateFormat.SelectedItem as ComboBoxItem;
        var tz = (CbTimeZone.SelectedItem as TimeZoneInfo) ?? TimeZoneInfo.Utc;
        Result = new AppSettings
        {
            Callsign       = TbCallsign.Text.Trim().ToUpperInvariant(),
            Theme          = RbLight.IsChecked == true ? "Light" : "Dark",
            SdrUrl         = TbSdrUrl.Text.Trim(),
            SdrConfigDir   = TbConfigDir.Text.Trim(),
            DateTimeFormat = fmtItem != null ? (string)fmtItem.Tag : "yyyy-MM-dd HH:mm",
            TimeZoneId     = tz.Id,
        };
        DialogResult = true;
    }
}
