namespace HRC.Models;

public class Contact
{
    public int Id { get; set; }
    public DateTime DateTimeUtc { get; set; }
    public string Callsign { get; set; } = "";
    public string Name { get; set; } = "";
    public double FrequencyHz { get; set; }
    public string Mode { get; set; } = "";
    public string Band { get; set; } = "";
    public string RstSent { get; set; } = "";
    public string RstReceived { get; set; } = "";
    public string Notes { get; set; } = "";

    public static string DisplayFormat { get; set; } = "yyyy-MM-dd HH:mm";
    public static TimeZoneInfo DisplayTimeZone { get; set; } = TimeZoneInfo.Utc;

    public string FrequencyDisplay => FrequencyHz >= 1_000_000
        ? $"{FrequencyHz / 1_000_000:F3} MHz"
        : $"{FrequencyHz / 1_000:F3} kHz";

    public string DateTimeDisplay
    {
        get
        {
            if (DateTimeUtc == DateTime.MinValue) return "(no date)";
            try
            {
                var local  = TimeZoneInfo.ConvertTimeFromUtc(DateTimeUtc, DisplayTimeZone);
                var offset = DisplayTimeZone.GetUtcOffset(DateTimeUtc);
                var suffix = DisplayTimeZone.Id == "UTC"
                    ? "Z"
                    : $" {(offset >= TimeSpan.Zero ? "+" : "-")}{Math.Abs(offset.Hours):D2}:{Math.Abs(offset.Minutes):D2}";
                return local.ToString(DisplayFormat) + suffix;
            }
            catch { return DateTimeUtc.ToString(DisplayFormat) + "Z"; }
        }
    }
}
