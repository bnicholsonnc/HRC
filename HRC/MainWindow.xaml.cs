using HRC.Models;
using HRC.Services;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace HRC;

public partial class MainWindow : Window
{
    private readonly DatabaseService _db = new();
    private readonly SdrPlusService _sdr = new();
    private readonly DispatcherTimer _pollTimer = new();
    private AppSettings _settings = new();

    public MainWindow()
    {
        InitializeComponent();

        _settings = SettingsService.Load();
        App.ApplyTheme(_settings.Theme);
        ApplyCallsign(_settings.Callsign);
        Contact.DisplayFormat   = _settings.DateTimeFormat;
        Contact.DisplayTimeZone = SafeGetTimeZone(_settings.TimeZoneId);

        _sdr.BaseUrl  = _settings.SdrUrl;
        _sdr.ConfigDir = _settings.SdrConfigDir;

        BtnNow_Click(null!, null!);
        LoadContacts();

        _pollTimer.Interval = TimeSpan.FromSeconds(2);
        _pollTimer.Tick += async (_, _) => await PollSdrAsync();
        _pollTimer.Start();
    }

    private void ApplyCallsign(string callsign)
    {
        if (!string.IsNullOrWhiteSpace(callsign))
        {
            TbCallsignBanner.Text = callsign.ToUpperInvariant();
            TbCallsignBanner.Visibility = Visibility.Visible;
        }
        else
        {
            TbCallsignBanner.Visibility = Visibility.Collapsed;
        }
    }

    // ── Hamburger menu ─────────────────────────────────────────

    private void BtnMenu_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = !MenuPopup.IsOpen;
    }

    // ── SDR++ polling ──────────────────────────────────────────

    private async Task PollSdrAsync()
    {
        var info = await _sdr.FetchAsync();
        if (_sdr.LastError != null)
            SetStatus($"rigctl: {_sdr.LastError}");

        if (info != null)
        {
            TbLiveFreq.Text = $"{info.FrequencyHz / 1_000_000:F3} MHz";
            TbLiveMode.Text = info.Mode;
            if (info.IsLive)
            {
                SdrDot.Fill = (SolidColorBrush)FindResource("FgGreen");
                TbSdrStatus.Text = "SDR++ live";
            }
            else
            {
                SdrDot.Fill = (SolidColorBrush)FindResource("FgYellow");
                TbSdrStatus.Text = "SDR++ config (cached)";
            }
        }
        else
        {
            TbLiveFreq.Text = "—";
            TbLiveMode.Text = "—";
            SdrDot.Fill = (SolidColorBrush)FindResource("FgRed");
            TbSdrStatus.Text = "SDR++ offline";
        }
    }

    private void BtnFetchSdr_Click(object sender, RoutedEventArgs e)
    {
        if (TbLiveFreq.Text != "—")
        {
            TbFreq.Text = TbLiveFreq.Text.Replace(" MHz", "");
            if (!string.IsNullOrEmpty(TbLiveMode.Text) && TbLiveMode.Text != "—")
                CbMode.Text = TbLiveMode.Text;
            SetStatus("Filled from SDR++.");
        }
        else
        {
            SetStatus("SDR++ not connected.");
        }
    }

    // ── Contact log ────────────────────────────────────────────

    private void LoadContacts(string? search = null)
    {
        var contacts = _db.GetContacts(search);
        ContactGrid.ItemsSource = contacts;
        TbContactCount.Text = $"{contacts.Count} contact{(contacts.Count == 1 ? "" : "s")}";
    }

    private void TbSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        => LoadContacts(TbSearch.Text);

    private void BtnLog_Click(object sender, RoutedEventArgs e)
    {
        var callsign = TbCallsign.Text.Trim();
        if (string.IsNullOrEmpty(callsign)) { SetStatus("Callsign is required."); TbCallsign.Focus(); return; }

        if (!double.TryParse(TbFreq.Text.Trim(), out double freqMhz) || freqMhz <= 0)
        { SetStatus("Enter a valid frequency in MHz."); TbFreq.Focus(); return; }

        if (!DateTime.TryParse(TbDateTime.Text.Trim(), out DateTime dt))
        { SetStatus("Enter a valid date/time (yyyy-MM-dd HH:mm)."); TbDateTime.Focus(); return; }

        // Treat entered time as being in the selected display timezone, convert to UTC for storage
        var dtUtc = TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(dt, DateTimeKind.Unspecified), Contact.DisplayTimeZone);

        double freqHz = freqMhz * 1_000_000;
        var contact = new Contact
        {
            Callsign    = callsign,
            Name        = TbName.Text.Trim(),
            FrequencyHz = freqHz,
            Mode        = CbMode.Text.Trim(),
            Band        = BandHelper.FromFrequency(freqHz),
            RstSent     = TbRstSent.Text.Trim(),
            RstReceived = TbRstRcvd.Text.Trim(),
            Notes       = TbNotes.Text.Trim(),
            DateTimeUtc = dtUtc,
        };

        _db.AddContact(contact);
        LoadContacts(TbSearch.Text);
        SetStatus($"Logged {contact.Callsign} on {contact.FrequencyDisplay}.");
        ClearForm(keepFreqMode: true);
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (ContactGrid.SelectedItem is not Contact selected) return;
        if (MessageBox.Show($"Delete contact with {selected.Callsign}?", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            _db.DeleteContact(selected.Id);
            LoadContacts(TbSearch.Text);
            SetStatus($"Deleted {selected.Callsign}.");
        }
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e) => ClearForm(keepFreqMode: false);

    private void ClearForm(bool keepFreqMode)
    {
        TbCallsign.Clear(); TbName.Clear();
        TbRstSent.Text = "59"; TbRstRcvd.Text = "59";
        TbNotes.Clear();
        BtnNow_Click(null!, null!);
        if (!keepFreqMode) { TbFreq.Clear(); CbMode.Text = ""; }
    }

    private void BtnNow_Click(object sender, RoutedEventArgs e)
    {
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Contact.DisplayTimeZone);
        TbDateTime.Text = now.ToString("yyyy-MM-dd HH:mm");
    }

    // ── Import ─────────────────────────────────────────────────

    private void BtnImportAdif_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = false;
        var dlg = new OpenFileDialog
        {
            Title = "Import ADIF",
            Filter = "ADIF files (*.adi;*.adif)|*.adi;*.adif|All files (*.*)|*.*",
            Multiselect = true,
        };
        if (dlg.ShowDialog() != true) return;

        var allContacts = new List<Contact>();
        foreach (var file in dlg.FileNames)
        {
            try { allContacts.AddRange(AdifService.Parse(file)); }
            catch (Exception ex) { SetStatus($"Error reading {System.IO.Path.GetFileName(file)}: {ex.Message}"); return; }
        }

        if (allContacts.Count == 0) { SetStatus("No contacts found in selected file(s)."); return; }

        var preview = new ImportPreviewWindow(allContacts, dlg.FileNames) { Owner = this };
        if (preview.ShowDialog() != true) return;

        int imported = _db.ImportContacts(allContacts);
        LoadContacts(TbSearch.Text);
        SetStatus($"Imported {imported} contact{(imported == 1 ? "" : "s")}.");
    }

    // ── Export ─────────────────────────────────────────────────

    private void BtnExportAdif_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = false;
        var prefix = string.IsNullOrWhiteSpace(_settings.Callsign)
            ? "HRC" : _settings.Callsign.ToUpperInvariant();

        var dlg = new SaveFileDialog
        {
            Title  = "Export ADIF",
            Filter = "ADIF files (*.adi)|*.adi|All files (*.*)|*.*",
            FileName = $"{prefix}_export_{DateTime.UtcNow:yyyyMMdd_HHmm}.adi",
        };
        if (dlg.ShowDialog() == true)
        {
            _db.ExportAdif(dlg.FileName);
            SetStatus($"Exported to {dlg.FileName}");
        }
    }

    // ── Settings ───────────────────────────────────────────────

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = false;
        var dlg = new SettingsWindow(_settings) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _settings = dlg.Result;
            SettingsService.Save(_settings);
            _sdr.BaseUrl  = _settings.SdrUrl;
            _sdr.ConfigDir = _settings.SdrConfigDir;
            App.ApplyTheme(_settings.Theme);
            ApplyCallsign(_settings.Callsign);
            Contact.DisplayFormat   = _settings.DateTimeFormat;
            Contact.DisplayTimeZone = SafeGetTimeZone(_settings.TimeZoneId);
            LoadContacts(TbSearch.Text);
            SetStatus("Settings saved.");
        }
    }

    // ── Helpers ────────────────────────────────────────────────

    private static TimeZoneInfo SafeGetTimeZone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch { return TimeZoneInfo.Utc; }
    }

    private void SetStatus(string msg) => TbStatusMsg.Text = msg;

    protected override void OnClosed(EventArgs e)
    {
        _pollTimer.Stop();
        _sdr.Dispose();
        base.OnClosed(e);
    }
}
