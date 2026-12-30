using Microsoft.UI.Xaml;
namespace Placar;

public partial class App:Application
{
    Dashboard window;
    public App(){InitializeComponent();}
    protected override async void OnLaunched(LaunchActivatedEventArgs args){
        if(Environment.GetCommandLineArgs().Contains("--test")){
            try{await SelfTest.Run();}
            catch(Exception error){File.WriteAllText("test.log",error.ToString());Environment.ExitCode=1;}
            Exit();
            return;
        }
        window=new Dashboard();
        window.Activate();
    }
}
