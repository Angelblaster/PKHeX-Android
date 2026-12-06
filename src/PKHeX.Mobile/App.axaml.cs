using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PKHeX.Mobile.ViewModels;
using PKHeX.Mobile.Views;

namespace PKHeX.Mobile;

public partial class App : Application
{
    /// <summary>
    /// 화면(액티비티)이 다시 만들어져도 열어 둔 세이브·손에 든 포켓몬은 그대로 이어지도록 뷰모델은 하나만 둬요.
    /// </summary>
    public static MainViewModel? Shared { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        var vm = Shared ??= new MainViewModel();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = vm };
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
            activity.MainViewFactory = () => new MainView { DataContext = vm };
        else if (ApplicationLifetime is ISingleViewApplicationLifetime single)
            single.MainView = new MainView { DataContext = vm };
        base.OnFrameworkInitializationCompleted();
    }
}
