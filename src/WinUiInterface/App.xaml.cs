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

    internal static string DataDirectory()
    {
        var project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        if (File.Exists(Path.Combine(project, "FLexMK.sln")) || File.Exists(Path.Combine(project, "Placar.sln")))
            return Path.Combine(project, "Dados");
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PlacarKart");
    }

    static IStore OpenStore()
    {
        var dir = DataDirectory();
        Directory.CreateDirectory(dir);
        return new Store(Path.Combine(dir, "placar.db"));
    }
}
