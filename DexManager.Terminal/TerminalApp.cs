using System.Runtime.InteropServices;
using System.Text;

namespace DexManager.Terminal;

public static class TerminalApp
{
    public static async Task<int> RunAsync(string[] args, TerminalPlatform platform)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length > 0)
        {
            var firstArg = args[0].ToLowerInvariant();
            if (firstArg is "-h" or "--help")
            {
                PrintHelp(platform);
                return 0;
            }
            if (firstArg is "-v" or "--version")
            {
                Console.WriteLine($"DX Manager for {platform.Name} - Version {platform.Version}");
                return 0;
            }
        }

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cts.Cancel();
        };
        using var terminate = PosixSignalRegistration.Create(
            PosixSignal.SIGTERM,
            context =>
            {
                context.Cancel = true;
                cts.Cancel();
            });
        using var hangup = PosixSignalRegistration.Create(
            PosixSignal.SIGHUP,
            context =>
            {
                // The terminal is gone. Writing to it would throw and stop the
                // phone cleanup, so discard any further output.
                context.Cancel = true;
                Console.SetOut(TextWriter.Null);
                Console.SetError(TextWriter.Null);
                cts.Cancel();
            });

        try
        {
            using var host = new InteractiveHost(platform);

            if (args.Length > 0)
            {
                var cmd = args[0].ToLowerInvariant();
                switch (cmd)
                {
                    case "--diag" or "-d":
                        await host.RunDiagnosticsAsync(cts.Token);
                        return 0;

                    case "--dex" or "-x":
                        if (!await host.StartDexAsync(cts.Token))
                        {
                            return 1;
                        }
                        AnsiConsole.Info("DeX launched. Press Ctrl+C to stop...");
                        try
                        {
                            while (!cts.Token.IsCancellationRequested &&
                                   host.IsDexRunning)
                            {
                                await Task.Delay(500, cts.Token);
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            // Expected on Ctrl+C
                        }
                        if (!cts.Token.IsCancellationRequested)
                        {
                            try
                            {
                                if (await host.WaitForDexCleanupAsync(cts.Token))
                                {
                                    return 0;
                                }
                                if (!cts.Token.IsCancellationRequested)
                                {
                                    return 1;
                                }
                            }
                            catch (OperationCanceledException)
                            {
                                // Continue through the atomic stop/cleanup path.
                            }
                        }
                        return await host.StopDexAsync() ? 0 : 1;

                    case "--stop-dex":
                        return await host.StopDexAsync(
                            cleanupUntrackedOverlay: true,
                            cancellationToken: cts.Token)
                            ? 0
                            : 1;

                    default:
                        AnsiConsole.Warning($"Unknown option: '{args[0]}'. Showing help:");
                        PrintHelp(platform);
                        return 1;
                }
            }

            await host.RunAsync(cts.Token);
            return 0;
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.Error($"Fatal error: {ex.Message}");
            return 1;
        }
    }

    private static void PrintHelp(TerminalPlatform platform)
    {
        AnsiConsole.Header($"DX MANAGER for {platform.Name} (.NET 8) - v{platform.Version}");
        Console.WriteLine("Usage:");
        Console.WriteLine($"  {platform.ExecutableName}              # Start Interactive Dashboard");
        Console.WriteLine($"  {platform.ExecutableName} --dex         # Launch DeX immediately (Ctrl+C to stop)");
        Console.WriteLine($"  {platform.ExecutableName} --stop-dex    # Stop active DeX session");
        Console.WriteLine($"  {platform.ExecutableName} --diag        # Run system diagnostics");
        Console.WriteLine($"  {platform.ExecutableName} --version     # Display version info");
        Console.WriteLine($"  {platform.ExecutableName} --help        # Show this help message");
        Console.WriteLine();
        Console.WriteLine($"Source developers may use: dotnet run --project {platform.ProjectName} -- [option]");
        Console.WriteLine();
    }
}
