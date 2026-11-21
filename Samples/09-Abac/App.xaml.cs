using System.Windows;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "Przykład 09 — ABAC");
            Shutdown(1);
        }
    }
}
