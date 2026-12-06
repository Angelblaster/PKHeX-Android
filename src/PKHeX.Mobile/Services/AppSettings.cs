using System;
using System.IO;
using System.Text.Json;

namespace PKHeX.Mobile.Services;

/// <summary>간단한 앱 설정 (마지막 접속 IP, 화면 모드 등)</summary>
public sealed class AppSettings
{
    public string LiveHexIP { get; set; } = "192.168.0.10";
    public int LiveHexPort { get; set; } = LiveHexService.DefaultPort;
    public bool LiveHexAutoReadBox { get; set; } = true;

    /// <summary>LiveHeX 접속 중 칸을 바꾸면(저장·놓기·지우기·옮기기) 게임에도 바로 보내기 (PC판 LiveHeX 와 같은 동작)</summary>
    public bool LiveHexAutoSend { get; set; } = true;

    /// <summary>예전 설정(어둡게 켜기). <see cref="ThemeMode"/> 로 옮겨 감.</summary>
    public bool DarkMode { get; set; }

    /// <summary>화면 모드: 0 시스템 설정 따름, 1 밝게, 2 어둡게</summary>
    public int ThemeMode { get; set; } = -1;

    /// <summary>배경: 0 끄기, 2 내 사진 (1 은 예전 꽃잎 배경 → 끄기로 취급)</summary>
    public int BackgroundMode { get; set; }
    public double BackgroundOpacity { get; set; } = 0.35;

    public static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PKHeX.Mobile");
    public static string CustomBackgroundPath => Path.Combine(DataDir, "background.img");

    private static string PathName => Path.Combine(DataDir, "settings.json");

    public static AppSettings Load()
    {
        AppSettings s;
        try
        {
            s = File.Exists(PathName)
                ? JsonSerializer.Deserialize(File.ReadAllText(PathName), AppSettingsJson.Default.AppSettings) ?? new()
                : new();
        }
        catch (Exception)
        {
            s = new(); // 손상되면 기본값
        }

        // 예전 버전 설정 옮기기
        if (s.ThemeMode < 0)
            s.ThemeMode = s.DarkMode ? 2 : 0;
        if (s.BackgroundMode == 1)
            s.BackgroundMode = 0;
        return s;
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
