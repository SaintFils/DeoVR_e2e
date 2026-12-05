# DeoVR E2E: guest watches a Top Pick

An end-to-end test for https://deovr.com: a guest opens Top Picks from the home page, opens the first free video, starts playback and pauses it.

The user path, the scenario with expected results, the decisions and the known limitations are in [SCENARIO.md](SCENARIO.md). This file only explains how to run the test.

Stack: C#, .NET 8, NUnit, Playwright for .NET.

## Requirements

- Windows with Microsoft Edge installed. The test runs in the installed Edge (Playwright channel `msedge`), so there is no need to download Playwright browsers.
- .NET 8 SDK.
- Internet access: the test runs against the live site.

Tested on Windows 10 Pro (build 19045), .NET SDK 8.0.417, Edge 158. Playwright officially lists Windows 11 as supported; on Windows 10 with Edge it ran without issues.

## Run

```powershell
git clone https://github.com/SaintFils/DeoVR_e2e.git
cd DeoVR_e2e
dotnet test
```

The first run restores NuGet packages. By default the browser runs without a window (headless), as set in `DeoVR_e2e/.runsettings`.

### See the step log

`dotnet test` prints the test output only for failed tests. To see the steps, the chosen video and the playback time for a passing run:

```powershell
dotnet test --logger "console;verbosity=detailed"
```

### Run with a visible browser

PowerShell:

```powershell
$env:HEADED = "1"
dotnet test
Remove-Item Env:HEADED
```

Bash:

```bash
HEADED=1 dotnet test
```

### Run from Rider

Run `TopPicksPlaybackTest` from the Unit Tests window. Rider uses its own NUnit runner and does not apply the Playwright section of `.runsettings`, so `EdgePageTest` selects the `msedge` channel in code. For a visible browser, add the environment variable `HEADED=1` to Rider's test runner settings. The step log is shown in the test output pane.

## When the test fails

- The error message names the check that failed, the video and the URL. The test output also contains the step log and any browser console errors.
- A full-page screenshot and a Playwright trace are saved to `DeoVR_e2e/bin/Debug/net8.0/playwright-artifacts/` and attached to the test result.
- To open the trace, drag the `.trace.zip` file onto https://trace.playwright.dev. The trace viewer shows every action, the page state before and after it, network requests and the browser console.
