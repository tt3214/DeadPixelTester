# Dead Pixel Tester

Fills a chosen monitor with solid colours to find dead or stuck pixels. Part of Windows Utility Hub.
One small `.exe`, no installer, no administrator rights, no network.

## Use
Pick the monitor, select **Start test**. Click / Space / → next, ← previous, H shows the hint, Esc exits.
Screens: black, white, red, green, blue, 50% grey, plus optional gradients and checkerboard. Optional auto-cycle.

**Stuck-pixel flasher** (off by default; needs the warning box ticked): a small flashing square.
Drag it or nudge it with the arrow keys; Esc, double-click or right-click closes it.
**Warning:** flashing light can trigger seizures in people with photosensitive epilepsy.

## How it works
- `Core/` screen order, key mapping, hint fade, flasher colours and painting (unit tested).
- `Sys/Monitors.cs` `EnumDisplayMonitors` / `EnumDisplaySettings`. The test and flasher windows are created
  per-monitor DPI aware (`SetThreadDpiAwarenessContext`), so they use real pixels on every screen.
- Input comes only from the app's own window events. No hooks.

## Build and test
```powershell
cd source; dotnet build -c Release
cd ..\tests; dotnet run -c Release          # unit tests
dotnet run -c Release -- --live             # also lists monitors and places a hidden window on each
```
`WUH_SAMPLE=1` shows two made-up monitors for screenshots.

## Download and verify
- Download `DeadPixelTester.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/DeadPixelTester/releases/latest).
- Check the file before running it: `(Get-FileHash .\DeadPixelTester.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/dead-pixel-tester

## Licence
[MIT](LICENSE).
