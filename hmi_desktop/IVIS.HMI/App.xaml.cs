using System.Windows;

namespace IVIS.HMI;

public partial class App : Application
{
    public static bool AutoStartDemo { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        AutoStartDemo = e.Args.Contains("--auto", StringComparer.OrdinalIgnoreCase);
        base.OnStartup(e);
    }
}
