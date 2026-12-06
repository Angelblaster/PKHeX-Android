using System;
using System.IO;

namespace PKHeX.Mobile.Services;

/// <summary>
/// 앱이 예기치 않게 꺼질 때 원인을 파일로 남겨 두고, 다음 실행 때 알려 줘요.
/// 안드로이드에선 Android/data/(앱 패키지)/files/crash.txt 에 남아요.
/// </summary>
public static class CrashLog
{
    public static string? Folder { get; set; }

    private static string? FilePath => Folder is null ? null : Path.Combine(Folder, "crash.txt");
    private static string? SeenPath => Folder is null ? null : Path.Combine(Folder, "crash.seen");

    public static void Write(object? error, string where)
    {
        try
        {
            if (FilePath is not { } p)
                return;
            File.WriteAllText(p, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{where}]\n{error}\n");
            if (SeenPath is { } s && File.Exists(s))
                File.Delete(s);
        }
        catch
        {
            // 기록하다가 또 죽으면 안 돼요
        }
    }

    /// <summary>아직 알리지 않은 기록이 있으면 첫 줄을 돌려주고, 알린 것으로 표시해요.</summary>
    public static string? TakeUnseen()
    {
        try
        {
            if (FilePath is not { } p || SeenPath is not { } s || !File.Exists(p) || File.Exists(s))
                return null;
            File.WriteAllText(s, "");
            var lines = File.ReadAllLines(p);
            return lines.Length > 1 ? lines[1] : lines.Length > 0 ? lines[0] : null;
        }
        catch
        {
            return null;
        }
    }
}
