using System;
using System.IO;
using System.Text.Json;

namespace PKHeX.Mobile.Services;

/// <summary>간단한 앱 설정 (마지막 접속 IP 등)</summary>
public sealed class AppSettings
{
    public string LiveHexIP { get; set; } = "192.168.0.10";
    public int LiveHexPort { get; set; } = LiveHexService.DefaultPort;
    public bool LiveHexAutoReadBox { get; set; } = true;
    public bool DarkMode { get; set; }

    /// <summary>배경: 0 끄기, 1 기본(꽃잎), 2 내 사진</summary>
    public int BackgroundMode { get; set; } = 1;
    public double BackgroundOpacity { get; set; } = 1.0;

    public static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PKHeX.Mobile");
    public static string CustomBackgroundPath => Path.Combine(DataDir, "background.img");

    private static string PathName => Path.Combine(DataDir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(PathName))
                return JsonSerializer.Deserialize(File.ReadAllText(PathName), AppSettingsJson.Default.AppSettings) ?? new();
        }
        catch (Exception) { /* 손상되면 기본값 */ }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
            File.WriteAllText(PathName, JsonSerializer.Serialize(this, AppSettingsJson.Default.AppSettings));
        }
        catch (Exception) { /* 저장 실패는 무시 */ }
    }
}

[System.Text.Json.Serialization.JsonSerializable(typeof(AppSettings))]
internal sealed partial class AppSettingsJson : System.Text.Json.Serialization.JsonSerializerContext;
