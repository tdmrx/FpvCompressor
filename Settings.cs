using System.Text.Json;
using System.Text.Json.Serialization;

namespace FpvCompressor;

public class AppSettings
{
    public int Crf { get; set; } = 23;
    public bool Grain { get; set; } = true;
    public int Denoise { get; set; } = 0; // 0 off, 1 weak, 2 strong
    public string X265Preset { get; set; } = "medium";
    public bool Audio { get; set; } = true;
    public int AudioBitrate { get; set; } = 64;
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public bool UseOutputDir { get; set; } = false;
    public string OutputDir { get; set; } = "";
    public string? PresetId { get; set; } = "cpu1"; // cpu1..cpu6, cpu3b, custom (null = match by values)

    public int Encoder { get; set; } = 0; // 0 = CPU (libx265), 1 = GPU (hevc_amf)
    public int GpuMode { get; set; } = 0; // 0 CQP, 1 VBR, 2 QVBR
    public int GpuQp { get; set; } = 34;
    public double GpuBitrate { get; set; } = 3.0; // Mbit/s
    public int GpuQvbr { get; set; } = 26;
    public int GpuDenoise { get; set; } = 0;
    public string? GpuPresetId { get; set; } = "gpu5";
    public string Language { get; set; } = "uk"; // "uk" | "en"

    // Legacy (old settings.json stored localized display names). Read only for migration; never written.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? PresetName { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? GpuPresetName { get; set; }

    static string PathFile => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static AppSettings Load()
    {
        AppSettings s = new() { Language = Loc.DetectDefault() };
        try
        {
            if (File.Exists(PathFile))
            {
                var text = File.ReadAllText(PathFile);
                using var doc = JsonDocument.Parse(text);
                bool hasLang = doc.RootElement.TryGetProperty("Language", out _);
                bool hasCpuId = doc.RootElement.TryGetProperty("PresetId", out _);
                bool hasGpuId = doc.RootElement.TryGetProperty("GpuPresetId", out _);
                s = JsonSerializer.Deserialize<AppSettings>(text) ?? new();
                if (!hasLang) s.Language = Loc.DetectDefault();
                // migrate legacy names -> ids (unknown names -> null = fall back to matching by values)
                if (!hasCpuId) s.PresetId = Loc.LegacyNameToId(s.PresetName);
                if (!hasGpuId) s.GpuPresetId = Loc.LegacyNameToId(s.GpuPresetName);
                s.PresetName = s.GpuPresetName = null;
            }
        }
        catch { }
        s.Language = Loc.Normalize(s.Language);
        return s;
    }
    public void Save()
    {
        try
        {
            File.WriteAllText(PathFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }
        catch { }
    }
}
