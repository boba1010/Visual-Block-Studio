using Microsoft.Extensions.Logging;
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

    private static readonly string _logDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VisualBlockStudio");

    private static readonly string _logPath = Path.Combine(_logDir, "startup.log");

    public App()
    {
        try
        {
            InitializeComponent();

            Directory.CreateDirectory(_logDir);

            File.AppendAllText(_logPath, "InitializeComponent completed\n");

            ServiceCollection services = new();

            ConfigureServices(services);
            File.AppendAllText(_logPath, "ConfigureServices completed\n");

            Services = services.BuildServiceProvider();
            File.AppendAllText(_logPath, "BuildServiceProvider completed\n");

            UnhandledException += App_UnhandledException;
        }
        catch (Exception ex)
        {
            File.AppendAllText(_logPath, $"App constructor failed:\n{ex}\n");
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
            File.AppendAllText(_logPath, "OnLaunched entered\n");

            StartWorkspaceWindow = new StartWorkspaceWindow();
            File.AppendAllText(_logPath, "Window constructed\n");

            StartWorkspaceWindow.Activate();
            File.AppendAllText(_logPath, "Window activated\n");
        }
        catch (Exception ex)
        {
            File.AppendAllText(_logPath, $"Exception type: {ex.GetType().FullName}\n{ex}\n");

            if (ex.InnerException is not null)
                File.AppendAllText(_logPath, $"\nInner exception:\n{ex.InnerException}\n");

            throw;
        }
    }
}
