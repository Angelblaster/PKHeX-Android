using Avalonia;
using Avalonia.Media;

namespace PKHeX.Mobile;

public static class AppBuilderExtensions
{
    /// <summary>
    /// 앱 글꼴: SUIT (OFL-1.1). 한글 11,172자 전부를 담고 있어서 이름·닉네임이 깨지지 않아요.
    /// 일본어·한자처럼 SUIT 에 없는 글자는 시스템 글꼴로 대체돼요.
    /// </summary>
    public const string FontFamilyUri = "avares://PKHeX.Mobile/Assets/Fonts#SUIT";

    public static AppBuilder UsePKHeXFonts(this AppBuilder builder) => builder.With(new FontManagerOptions
    {
        DefaultFamilyName = FontFamilyUri,
    });
}
