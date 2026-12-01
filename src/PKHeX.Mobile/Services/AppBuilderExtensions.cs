using Avalonia;
using Avalonia.Media;

namespace PKHeX.Mobile;

public static class AppBuilderExtensions
{
    /// <summary>
    /// 한글이 깨지지 않도록 Pretendard 를 기본 글꼴로 사용합니다.
    /// </summary>
    public static AppBuilder UsePKHeXFonts(this AppBuilder builder) => builder.With(new FontManagerOptions
    {
        DefaultFamilyName = "avares://PKHeX.Mobile/Assets/Fonts#Pretendard",
    });
}
