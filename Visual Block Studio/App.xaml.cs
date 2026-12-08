using Visual_Block_Studio.Services;
using Visual_Block_Studio.ViewModels;
using Visual_Block_Studio.ViewModels.Shell;
using Visual_Block_Studio.Windows;

namespace Visual_Block_Studio;

public partial class App : Application
{
    public static Window? StartWorkspaceWindow { get; set; }
    public static Window? WorkspaceWindow { get; set; }

    public static IServiceProvider Services { get; set; } = null!;

    public App()
    {
        try
        {
            InitializeComponent();
            File.AppendAllText("startup.log", "InitializeComponent completed\n");

            ServiceCollection services = new();

            ConfigureServices(services);
            File.AppendAllText("startup.log", "ConfigureServices completed\n");

            Services = services.BuildServiceProvider();
            File.AppendAllText("startup.log", "BuildServiceProvider completed\n");

            UnhandledException += App_UnhandledException;
        }
        catch (Exception ex)
        {
            File.AppendAllText("startup.log", $"App constructor failed:\n{ex}\n");
            throw;
        }
    }

    private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        //e.Handled = true;
    }

    private static void ConfigureServices(ServiceCollection services)
    {
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<TabsFactoryViewModel>();
        services.AddTransient<CreateFileViewModel>();
        services.AddTransient<RecentsViewModel>();

        services.AddSingleton<RecentsService>();
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        try
        {
            File.AppendAllText("startup.log", "OnLaunched entered\n");

            StartWorkspaceWindow = new StartWorkspaceWindow();
            File.AppendAllText("startup.log", "Window constructed\n");

            StartWorkspaceWindow.Activate();
            File.AppendAllText("startup.log", "Window activated\n");
        }
        catch (Exception ex)
        {
            File.AppendAllText("startup.log", $"Exception type: {ex.GetType().FullName}\n{ex}\n");

            if (ex.InnerException is not null)
                File.AppendAllText("startup.log", $"\nInner exception:\n{ex.InnerException}\n");

            throw;
        }
    }
}
