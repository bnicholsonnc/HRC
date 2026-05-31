using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;

namespace HRC.Services;

public class SdrPlusInfo
{
    public double FrequencyHz { get; init; }
    public string Mode { get; init; } = "";
    public bool IsLive { get; init; }  // true = rigctl, false = config file
}

// Demod index order used by SDR++ radio module
file static class DemodMap
{
    private static readonly string[] Names = ["NFM", "WFM", "AM", "DSB", "USB", "CW", "RAW", "LSB"];
    public static string FromId(int id) => id >= 0 && id < Names.Length ? Names[id] : "";
}

public class SdrPlusService : IDisposable
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 4532;
    public string ConfigDir { get; set; } = "";   // path to SDR++ folder containing config.json

    public string BaseUrl
    {
        get => $"{Host}:{Port}";
        set
        {
            var parts = value.Replace("tcp://", "").Split(':');
            Host = parts[0].Trim();
            Port = parts.Length > 1 && int.TryParse(parts[1], out int p) ? p : 4532;
        }
    }

    public async Task<SdrPlusInfo?> FetchAsync()
    {
        var live = await TryRigctlAsync();
        if (live != null) return live;
        return TryConfigFile();
    }

    public string? LastError { get; private set; }

    private Task<SdrPlusInfo?> TryRigctlAsync() => Task.Run(() =>
    {
        try
        {
            using var tcp = new TcpClient();
            tcp.Connect(Host, Port);
            tcp.ReceiveTimeout = 2000;
            tcp.SendTimeout    = 2000;
            using var stream = tcp.GetStream();

            // Drain any welcome banner the server may send on connect
            if (stream.DataAvailable)
                ReadLineSync(stream);

            double freq = SendFreqSync(stream);
            string mode = SendModeSync(stream);

            if (freq <= 0) { LastError = "Got zero frequency"; return null; }
            LastError = null;
            return (SdrPlusInfo?)new SdrPlusInfo { FrequencyHz = freq, Mode = mode, IsLive = true };
        }
        catch (Exception ex)
        {
            LastError = ex.GetType().Name + ": " + ex.Message;
            return null;
        }
    });

    private static double SendFreqSync(NetworkStream stream)
    {
        stream.Write(Encoding.ASCII.GetBytes("f\r\n"));
        var val = ReadLineSync(stream).Trim();
        ReadLineSync(stream); // RPRT line
        return double.TryParse(val, out double v) ? v : 0;
    }

    private static string SendModeSync(NetworkStream stream)
    {
        stream.Write(Encoding.ASCII.GetBytes("m\r\n"));
        var mode = ReadLineSync(stream).Trim();
        ReadLineSync(stream); // RPRT line
        return mode;
    }

    private static string ReadLineSync(NetworkStream stream)
    {
        var sb = new StringBuilder();
        var buf = new byte[1];
        while (stream.Read(buf, 0, 1) > 0)
        {
            if ((char)buf[0] == '\n') break;
            sb.Append((char)buf[0]);
        }
        return sb.ToString();
    }

    private SdrPlusInfo? TryConfigFile()
    {
        if (string.IsNullOrEmpty(ConfigDir)) return null;
        try
        {
            var configPath = Path.Combine(ConfigDir, "config.json");
            var radioPath  = Path.Combine(ConfigDir, "radio_config.json");
            if (!File.Exists(configPath)) return null;

            var config = JsonNode.Parse(File.ReadAllText(configPath));
            double freq = config?["frequency"]?.GetValue<double>() ?? 0;
            if (freq <= 0) return null;

            string mode = "";
            if (File.Exists(radioPath))
            {
                var radio  = JsonNode.Parse(File.ReadAllText(radioPath));
                int demodId = radio?["Radio"]?["selectedDemodId"]?.GetValue<int>() ?? -1;
                mode = DemodMap.FromId(demodId);
            }

            return new SdrPlusInfo { FrequencyHz = freq, Mode = mode, IsLive = false };
        }
        catch { return null; }
    }


    public void Dispose() { }
}
