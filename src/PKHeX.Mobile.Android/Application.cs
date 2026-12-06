using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace PKHeX.Mobile.Android;

[Application]
public class Application : AvaloniaAndroidApplication<App>
{
    protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
    {
    }

    public override void OnCreate()
    {
        try
        {
            PKHeX.Mobile.Services.CrashLog.Folder = (GetExternalFilesDir(null) ?? FilesDir)?.AbsolutePath;
        }
        catch
        {
        }
        System.AppDomain.CurrentDomain.UnhandledException += (_, e) => PKHeX.Mobile.Services.CrashLog.Write(e.ExceptionObject, "AppDomain");
        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => PKHeX.Mobile.Services.CrashLog.Write(e.Exception, "Android");
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) => e.SetObserved();
        base.OnCreate();
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        => base.CustomizeAppBuilder(builder).UsePKHeXFonts();
}
