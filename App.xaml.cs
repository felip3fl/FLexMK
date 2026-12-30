using Microsoft.UI.Xaml;

namespace Placar;

public partial class App : Application
{
    Dashboard window;
    public App()
    {
        InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (Environment.GetCommandLineArgs().Contains("--test"))
        {
            try
            {
                await SelfTest.Run();
            }
            catch (Exception error)
            {
                File.WriteAllText("test.log", error.ToString());
                Environment.ExitCode = 1;
            }

            Exit();
            return;
        }

        window = new Dashboard(new DashboardViewModel(OpenStore()));
        window.Activate();
    }

    static IStore OpenStore()
    {
        var project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        var dir = File.Exists(Path.Combine(project, "WinUiInterface.csproj")) ? Path.Combine(project, "Dados") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PlacarKart");
        Directory.CreateDirectory(dir);
        return new Store(Path.Combine(dir, "placar.db"));
    }
}
