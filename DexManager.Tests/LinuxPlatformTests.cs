using System;
using System.IO;
using DexManager.Linux.Platform;
using DexManager.Models;
using DexManager.Utils;
using Xunit;

namespace DexManager.Tests
{
    public class LinuxPlatformTests
    {
        [Fact]
        public void PortablePackage_PrefersBundledTools()
        {
            var provider = new LinuxPathProvider(preferBundledTools: true);
            var tools = Path.Combine(provider.BaseDirectory, "tools", "scrcpy");

            Assert.Equal(Path.Combine(tools, "adb"), provider.GetCandidateAdbPaths()[0]);
            Assert.Equal(Path.Combine(tools, "scrcpy"), provider.GetCandidateScrcpyPaths()[0]);
        }

        [Fact]
        public void DevelopmentBuild_PrefersInstalledTools()
        {
            var provider = new LinuxPathProvider(preferBundledTools: false);
            var tools = Path.Combine(provider.BaseDirectory, "tools", "scrcpy");

            Assert.Equal(Path.Combine(tools, "adb"), provider.GetCandidateAdbPaths()[^1]);
            Assert.Equal(Path.Combine(tools, "scrcpy"), provider.GetCandidateScrcpyPaths()[^1]);
        }

        [Fact]
        public void Candidates_ContainNoMacOrWindowsPaths()
        {
            var provider = new LinuxPathProvider(preferBundledTools: false);
            foreach (var path in provider.GetCandidateAdbPaths())
            {
                Assert.DoesNotContain("homebrew", path);
                Assert.DoesNotContain(".exe", path);
            }
        }

        [Fact]
        public void DefaultPaths_StayInsideThePortableFolder()
        {
            var provider = new LinuxPathProvider();
            Assert.Equal(
                Path.Combine(provider.BaseDirectory, "config", "settings.json"),
                provider.DefaultSettingsFilePath);
            Assert.StartsWith(provider.BaseDirectory, provider.DefaultLogDirectory);
            Assert.EndsWith("DXManager", provider.DefaultScreenshotFolder);
        }

        [Fact]
        public void PlatformService_FindsOnlyDirectoriesInPath()
        {
            var service = new LinuxPlatformService();
            var first = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
                .Split(':', StringSplitOptions.RemoveEmptyEntries)[0];

            Assert.True(service.IsDirectoryInProcessPath(first + "/"));
            Assert.False(service.IsDirectoryInProcessPath("/nonexistent_dx_manager"));
            Assert.False(service.IsDirectoryInProcessPath(null));
        }

        [Fact]
        public void PhysicalInputDefault_FollowsPlatformSupport()
        {
            var settings = AppSettings.CreateDefault();
            Assert.Equal(PlatformHelper.SupportsHidInput, settings.Scrcpy.UseHidKeyboard);
            Assert.Equal(PlatformHelper.SupportsHidInput, settings.Scrcpy.UseHidMouse);
            Assert.Equal(!OperatingSystem.IsMacOS(), PlatformHelper.SupportsHidInput);
        }
    }
}
