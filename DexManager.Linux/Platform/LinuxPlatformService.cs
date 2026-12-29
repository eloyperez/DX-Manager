using DexManager.Platform;
using DexManager.Utils;

namespace DexManager.Linux.Platform;

/// <summary>
/// The shared code uses the scrcpy process ID as its window handle outside
/// Windows, because Wayland gives applications no access to other windows.
/// </summary>
public sealed class LinuxPlatformService : IPlatformService
{
    public bool IsAdministrator() => AdminHelper.IsAdministrator();

    public string GetOperatingSystemDisplayName() => PlatformHelper.GetDisplayName();

    public Version GetOperatingSystemVersion() => PlatformHelper.CurrentVersion;

    public bool RequiresLegacyAdb => false;

    public bool IsWindow(IntPtr handle) => handle != IntPtr.Zero;

    public bool IsWindowVisible(IntPtr handle) => handle != IntPtr.Zero;

    public bool IsIconic(IntPtr handle) => false;

    public void ShowWindow(IntPtr handle, bool restore)
    {
    }

    public void SetForegroundWindow(IntPtr handle)
    {
    }

    public IntPtr GetForegroundWindow() => IntPtr.Zero;

    public bool GetClientRect(IntPtr handle, out int left, out int top, out int right, out int bottom)
    {
        left = top = right = bottom = 0;
        return false;
    }

    public bool GetWindowRect(IntPtr handle, out int left, out int top, out int right, out int bottom)
    {
        left = top = right = bottom = 0;
        return false;
    }

    public void SuppressNativeCrashDialogs()
    {
    }

    public bool IsDirectoryInProcessPath(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return false;
        var expected = Normalize(directory);
        var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        return pathValue
            .Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Any(entry => string.Equals(Normalize(entry), expected, StringComparison.Ordinal));
    }

    public bool IsDirectoryInSystemPath(string directory) => IsDirectoryInProcessPath(directory);

    // DX Manager always starts ADB by absolute path, so it never edits system files.
    public bool TryRegisterDirectoryInSystemPath(string directory) => false;

    private static string Normalize(string directory) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
}
