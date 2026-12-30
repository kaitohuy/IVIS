using System.Windows;
using IVIS.HMI.ViewModels;

namespace IVIS.HMI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        if (DataContext is MainViewModel vm)
        {
            vm.InspectionCompleted += (status, xMm, yMm, angleDeg, origBmp) =>
            {
                RobotSim3D.TriggerInspectionAnimation(status, xMm, yMm, angleDeg, origBmp);
            };
            if (App.AutoStartDemo)
            {
                Loaded += (_, _) => vm.ToggleAutoRunCommand.Execute(null);
            }
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }
        base.OnClosed(e);
    }
}
