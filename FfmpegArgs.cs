using System.Globalization;
using System.Text;

namespace FpvCompressor;

public record CpuPreset(string Id, int Crf, bool Grain, int Denoise)
{
    public string Name => Loc.PresetName(Id);
    public string Desc => Loc.PresetDesc(Id);
}
public record GpuPreset(string Id, int Mode, double Value, int Denoise)
{
    public string Name => Loc.PresetName(Id);
    public string Desc => Loc.PresetDesc(Id);
}

public static class FfmpegArgs
{
    public static readonly CpuPreset[] CpuPresets =
    {
        new("cpu1", 23, true, 0),
        new("cpu2", 26, true, 0),
        new("cpu3", 28, true, 0),
        new("cpu3b", 26, false, 0),
        new("cpu4", 30, true, 0),
        new("cpu5", 28, false, 1),
        new("cpu6", 32, false, 2),
    };

    // Mode: 0 = CQP (Value = qp_i), 1 = VBR (Value = Mbit/s), 2 = QVBR (Value = quality level)
    public static readonly GpuPreset[] GpuPresets =
    {
        new("gpu1", 0, 26, 0),
        new("gpu2", 0, 30, 0),
        new("gpu3", 2, 26, 0),
        new("gpu4", 0, 32, 1),
        new("gpu5", 0, 34, 0),
        new("gpu6", 1, 3, 0),
        new("gpu7", 0, 36, 2),
        new("gpu8", 1, 1.5, 0),
        new("gpu9", 0, 38, 0),
    };
    public static void ApplyGpuPreset(AppSettings s, GpuPreset p)
    {
        s.Encoder = 1; s.GpuPresetId = p.Id; s.GpuMode = p.Mode; s.GpuDenoise = p.Denoise;
        if (p.Mode == 0) s.GpuQp = (int)p.Value;
        else if (p.Mode == 1) s.GpuBitrate = p.Value;
        else s.GpuQvbr = (int)p.Value;
    }

    public static string Rate(double mbps)
    {
        int k = (int)Math.Round(mbps * 1000);
        return k % 1000 == 0 ? (k / 1000) + "M" : k + "k";
    }

    public static readonly string[] DenoiseFilters = { "", "hqdn3d=3:3:6:6", "hqdn3d=4:4:8:8" };

    /// <summary>Parses seconds ("2.5") or [hh:]mm:ss[.ms]. Empty -> null. Invalid -> throws FormatException.</summary>
    public static double? ParseTime(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim().Replace(',', '.');
        var parts = s.Split(':');
        if (parts.Length > 3) throw new FormatException(s);
        double total = 0;
        foreach (var p in parts)
        {
            if (!double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || v < 0)
                throw new FormatException(s);
            total = total * 60 + v;
        }
        return total;
    }

    static string Num(double d) => d.ToString("0.###", CultureInfo.InvariantCulture);

    public static string Quote(string a) => a.Contains(' ') || a.Contains('"') ? "\"" + a.Replace("\"", "\\\"") + "\"" : a;

    public static List<string> Build(AppSettings s, string input, string output, bool progress = true)
    {
        var a = new List<string> { "-hide_banner", "-nostdin", "-y" };
        if (progress) { a.Add("-progress"); a.Add("pipe:1"); a.Add("-nostats"); }
        var st = ParseTime(s.Start);
        var en = ParseTime(s.End);
        if (st != null) { a.Add("-ss"); a.Add(Num(st.Value)); }
        if (en != null) { a.Add("-to"); a.Add(Num(en.Value)); }
        a.AddRange(new[] { "-i", input, "-map", "0:v:0" });
        if (s.Audio) { a.Add("-map"); a.Add("0:a:0?"); }
        a.AddRange(new[] { "-sn", "-dn" });
        bool gpu = s.Encoder == 1;
        var dn = DenoiseFilters[Math.Clamp(gpu ? s.GpuDenoise : s.Denoise, 0, 2)];
        if (dn != "") { a.Add("-vf"); a.Add(dn); }
        if (gpu)
        {
            a.AddRange(new[] { "-c:v", "hevc_amf", "-quality", "quality", "-tag:v", "hvc1", "-pix_fmt", "yuv420p" });
            if (s.GpuMode == 1)
                a.AddRange(new[] { "-rc", "vbr_peak", "-b:v", Rate(s.GpuBitrate), "-maxrate", Rate(s.GpuBitrate * 2), "-preanalysis", "1", "-vbaq", "1" });
            else if (s.GpuMode == 2)
                a.AddRange(new[] { "-rc", "qvbr", "-qvbr_quality_level", s.GpuQvbr.ToString(CultureInfo.InvariantCulture), "-b:v", "4M", "-maxrate", "8M" });
            else
                a.AddRange(new[] { "-rc", "cqp", "-qp_i", s.GpuQp.ToString(CultureInfo.InvariantCulture), "-qp_p", (s.GpuQp + 2).ToString(CultureInfo.InvariantCulture) });
        }
        else
        {
            a.AddRange(new[] { "-c:v", "libx265", "-preset", s.X265Preset, "-crf", s.Crf.ToString(CultureInfo.InvariantCulture) });
            if (s.Grain) { a.Add("-tune"); a.Add("grain"); }
            a.AddRange(new[] { "-tag:v", "hvc1", "-pix_fmt", "yuv420p" });
        }
        if (s.Audio) a.AddRange(new[] { "-c:a", "aac", "-b:a", s.AudioBitrate + "k" });
        else a.Add("-an");
        a.AddRange(new[] { "-movflags", "+faststart", output });
        return a;
    }

    public static string Suffix(AppSettings s)
    {
        var sb = new StringBuilder();
        int dnv;
        if (s.Encoder == 1)
        {
            sb.Append(s.GpuMode == 1 ? "_gpu_vbr" + Rate(s.GpuBitrate) : s.GpuMode == 2 ? "_gpu_qvbr" + s.GpuQvbr : "_gpu_qp" + s.GpuQp);
            dnv = s.GpuDenoise;
        }
        else
        {
            sb.Append("_crf" + s.Crf);
            if (s.Grain) sb.Append("_g");
            dnv = s.Denoise;
        }
        if (dnv == 1) sb.Append("_dn");
        else if (dnv == 2) sb.Append("_dn2");
        if (!s.Audio) sb.Append("_noaudio");
        var st = ParseTime(s.Start);
        var en = ParseTime(s.End);
        if (st != null || en != null)
            sb.Append('_').Append(st != null ? Num(st.Value) : "0").Append('-').Append(en != null ? Num(en.Value) : "end").Append('s');
        return sb.ToString();
    }

    public static string UniqueOutput(string input, AppSettings s)
    {
        var dir = s.UseOutputDir && !string.IsNullOrWhiteSpace(s.OutputDir) ? s.OutputDir : Path.GetDirectoryName(input)!;
        var name = Path.GetFileNameWithoutExtension(input) + Suffix(s);
        var p = Path.Combine(dir, name + ".mp4");
        int i = 1;
        while (File.Exists(p)) p = Path.Combine(dir, $"{name}_{i++}.mp4");
        return p;
    }
}
