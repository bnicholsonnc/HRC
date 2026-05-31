using HRC.Models;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace HRC.Services;

public static class AdifService
{
    private static readonly Regex FieldRe = new(@"<(\w+):(\d+)(?::\w+)?>", RegexOptions.IgnoreCase);

    public static List<Contact> Parse(string filePath)
    {
        var text = File.ReadAllText(filePath);

        // Strip everything before <EOH> (header)
        var eoh = text.IndexOf("<EOH>", StringComparison.OrdinalIgnoreCase);
        if (eoh >= 0) text = text[(eoh + 5)..];

        var contacts = new List<Contact>();
        var records = Regex.Split(text, @"<EOR>", RegexOptions.IgnoreCase);

        foreach (var record in records)
        {
            var fields = ParseFields(record);
            if (!fields.ContainsKey("CALL")) continue;

            double freqHz = 0;
            if (fields.TryGetValue("FREQ", out var freqMhz) && double.TryParse(freqMhz, out double f))
                freqHz = f * 1_000_000;

            DateTime dt = DateTime.UtcNow;
            if (fields.TryGetValue("QSO_DATE", out var date))
            {
                var time = fields.GetValueOrDefault("TIME_ON", "0000").PadRight(6, '0')[..6];
                // ADIF date is always yyyyMMdd; time is HHmmss or HHmm
                if (!DateTime.TryParseExact($"{date}{time}", "yyyyMMddHHmmss",
                        CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out dt))
                    dt = DateTime.UtcNow;
                dt = dt.ToUniversalTime();
            }

            contacts.Add(new Contact
            {
                Callsign    = fields.GetValueOrDefault("CALL", "").ToUpperInvariant(),
                Name        = fields.GetValueOrDefault("NAME", ""),
                FrequencyHz = freqHz,
                Mode        = fields.GetValueOrDefault("MODE", ""),
                Band        = fields.GetValueOrDefault("BAND", BandHelper.FromFrequency(freqHz)),
                RstSent     = fields.GetValueOrDefault("RST_SENT", ""),
                RstReceived = fields.GetValueOrDefault("RST_RCVD", ""),
                Notes       = fields.GetValueOrDefault("COMMENT", fields.GetValueOrDefault("NOTES", "")),
                DateTimeUtc = dt,
            });
        }

        return contacts;
    }

    private static Dictionary<string, string> ParseFields(string record)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var matches = FieldRe.Matches(record);
        foreach (Match m in matches)
        {
            var name = m.Groups[1].Value.ToUpperInvariant();
            var len  = int.Parse(m.Groups[2].Value);
            var start = m.Index + m.Length;
            if (start + len <= record.Length)
                result[name] = record.Substring(start, len);
        }
        return result;
    }
}
