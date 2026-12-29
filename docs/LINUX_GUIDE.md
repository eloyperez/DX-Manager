# DX Manager for Linux

This is a terminal version of DX Manager for x86_64 Linux. It shares its code
with the macOS version. **It has been tested with a simulated phone only. A real
Samsung DeX session on Linux still needs to be verified.**

## What works and what is missing

| Feature | Linux |
| --- | --- |
| DeX on a simulated display | Included |
| Up to three single-app windows | Included |
| Wi-Fi connection, sending files to the phone, diagnostics | Included |
| Physical (HID) keyboard and mouse | Included, on by default |
| Native DeX, phone mirroring, QR pairing | Windows only |
| Graphical window, tray icon, hotkeys, mini bar | Windows only |
| DX Companion installation | Not included |

## Requirements

- x86_64 Linux with glibc 2.35 or later (Ubuntu 22.04 or newer), `libicu` and a Wayland or X11 desktop.
  Common desktop distributions already include `libicu`.
- A Galaxy phone that supports Samsung DeX.

## Install and start

1. Extract the archive to a folder you can write to. Settings and logs are kept
   in that folder.

   ```bash
   sha256sum --check DX-Manager-v*-linux-x64.tar.gz.sha256
   tar -xzf DX-Manager-v*-linux-x64.tar.gz
   ```

2. On the phone, enable **Developer options** and **USB debugging**, connect the
   cable and approve the debugging prompt.
3. Run `./DXManager.Linux` in the extracted folder. Press `1` to start DeX and
   `2` to stop it. Press `Q` to exit.

Keep the phone connected until DX Manager reports that it stopped. Ctrl+C and
closing the terminal also stop the session and remove the phone's extra display.

| Command | Action |
| --- | --- |
| `./DXManager.Linux --dex` | Start DeX at once. Ctrl+C stops it. |
| `./DXManager.Linux --stop-dex` | Remove a DeX display left on the phone. |
| `./DXManager.Linux --diag` | Check ADB, scrcpy and the phone connection. |

## Keyboard and mouse

DeX and app windows capture the mouse. **Press left Alt or left Super to release
it.** To turn this off, open `9` (Settings) and change `11`. Setting `10` does the
same for the keyboard. Set the physical keyboard layout on the phone.

## The phone is not found

If `--diag` lists no device or reports `no permissions`, your user cannot open
the USB device. Install your distribution's Android udev rules, then reconnect
the phone:

- Debian and Ubuntu: `sudo apt install android-sdk-platform-tools-common`
- Arch Linux: `sudo pacman -S android-udev`

If the phone shows as `unauthorized`, unlock it and approve the USB debugging
prompt.

## Build from source

Install the .NET 8 SDK version named in `global.json`. From the repository root:

```bash
dotnet build DexManager.Mac.sln -c Release
dotnet test DexManager.Tests/DexManager.Tests.csproj -c Release
dotnet run --project DexManager.MultiDeviceTests.Mac/DexManager.MultiDeviceTests.csproj -c Release
dotnet run --project DexManager.Linux
```

`DexManager.Mac.sln` contains the macOS, Linux and shared projects. A source
build uses the `scrcpy` and `adb` found in `PATH`. Use scrcpy 4.1 or later.

`scripts/Package-Linux-Release.sh` creates the portable archive in `dist/` with
the official scrcpy 5.2 build and its ADB. scrcpy has no official Linux build
for ARM, so there is no ARM package.
