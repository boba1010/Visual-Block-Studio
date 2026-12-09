using Microsoft.UI.Dispatching;
using Microsoft.Windows.ApplicationModel.DynamicDependency;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace Visual_Block_Studio;

public sealed partial class Program
{
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);

    private const uint MB_YESNO = 0x00000004;
    private const uint MB_ICONERROR = 0x00000010;
    private const int IDYES = 6;

    [STAThread]
    public static void Main(string[] args)
    {
        const uint majorMinorVersion = 0x00020007;
        const string downloadUrl = "https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads";

        bool isPackaged = IsPackaged();

        // Check !isPackaged FIRST so Bootstrap.TryInitialize is never called in an MSIX app!
        if (!isPackaged && !Bootstrap.TryInitialize(
            majorMinorVersion,
            string.Empty,
            new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(),
            Bootstrap.InitializeOptions.None,
            out _))
        {
            string message = $"The Windows App Runtime (2.7) is not installed on this computer.\n\nPlease go to:\n{downloadUrl}\nto download and install it.\n\nWould you like to open the download page now?";

            int result = MessageBoxW(IntPtr.Zero, message, "Missing Windows App Runtime", MB_YESNO | MB_ICONERROR);

            if (result == IDYES)
                Process.Start(new ProcessStartInfo(downloadUrl) { UseShellExecute = true });

            return;
        }

        StartWinUI();

        // Only shut down Bootstrap if we actually initialized it (unpackaged mode)!
        if (!isPackaged)
        {
            Bootstrap.Shutdown();
        }

    }

    private static bool IsPackaged()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, IntPtr.Zero) != 15700;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StartWinUI()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start((p) =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
    }
}
