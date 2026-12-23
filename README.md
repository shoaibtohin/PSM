# Apex Hardware Bar (prototype 0.1)

A small Windows 11 taskbar-positioned hardware monitor prototype inspired by the supplied TraySense screenshot.

## What it currently does
- Draws a dark rounded hardware bar at the far-left edge of the primary Windows taskbar, over the weather/widgets area.
- Reads CPU/GPU/storage temperatures and load sensors through LibreHardwareMonitor.
- Shows used/total physical RAM.
- Refreshes every 2 seconds.
- Right-click menu: refresh, toggle Windows startup, exit.
- Does not modify or patch TraySense.

## Important limitations
- This is a prototype, not a finished installer.
- Windows does not expose an official API for replacing the weather widget. This app positions a topmost, click-through overlay over that area. Windows updates, taskbar auto-hide, multiple monitors, taskbar alignment, or DPI scaling may require positioning adjustments.
- The FPS field is intentionally shown as `—`. A reliable FPS reading requires a game/presentation capture integration such as PresentMon; this prototype does not fake FPS.
- Temperature availability depends on the motherboard/GPU/SSD sensor drivers and LibreHardwareMonitor support. If CPU temperature says N/A, test the same machine with current LibreHardwareMonitor/HWiNFO and confirm the exact exposed sensor name before changing sensor selection.
- Some hardware sensor access may require PawnIO or another supported driver. This prototype does not install kernel drivers automatically.
- The current UI may exceed a narrow taskbar area on some display scales; this is an early layout build.

## Build on Windows 11
1. Install the .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
2. Extract this folder.
3. Right-click `build-windows.ps1` and run with PowerShell, or open PowerShell in this folder and run:
   `powershell -ExecutionPolicy Bypass -File .\build-windows.ps1`
4. Run `publish\ApexHardwareBar.exe`.

The first build downloads `LibreHardwareMonitorLib` from NuGet. Internet access is required for that first build.

## Safety / startup
The app does not need administrator privileges for its own startup setting. It adds/removes one value named `ApexHardwareBar` under the current user's Windows Run registry key. Right-click the bar and choose **Start with Windows** to toggle it.

## Next development steps
- Tune the sensor matching against the actual Ryzen 7 5800X and RX 560 sensor names.
- Add a settings window for metrics, refresh interval, width, color and positioning.
- Add optional PresentMon integration for FPS/frame time.
- Improve multi-monitor, DPI and auto-hide taskbar detection.
