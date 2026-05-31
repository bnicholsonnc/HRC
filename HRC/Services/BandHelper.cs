namespace HRC.Services;

public static class BandHelper
{
    private static readonly (double MinHz, double MaxHz, string Band)[] Bands =
    [
        (1_800_000,  2_000_000, "160m"),
        (3_500_000,  4_000_000, "80m"),
        (5_330_500,  5_403_500, "60m"),
        (7_000_000,  7_300_000, "40m"),
        (10_100_000, 10_150_000, "30m"),
        (14_000_000, 14_350_000, "20m"),
        (18_068_000, 18_168_000, "17m"),
        (21_000_000, 21_450_000, "15m"),
        (24_890_000, 24_990_000, "12m"),
        (28_000_000, 29_700_000, "10m"),
        (50_000_000, 54_000_000, "6m"),
        (144_000_000, 148_000_000, "2m"),
        (420_000_000, 450_000_000, "70cm"),
    ];

    public static string FromFrequency(double hz)
    {
        foreach (var (min, max, band) in Bands)
            if (hz >= min && hz <= max) return band;
        return "";
    }
}
