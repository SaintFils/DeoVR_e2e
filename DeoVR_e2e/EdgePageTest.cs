using Microsoft.Playwright;
using Microsoft.Playwright.TestAdapter;

namespace DeoVR_e2e;

/// <summary>
/// Rider runs NUnit tests with its own runner, not VSTest, so the <Playwright> section of .runsettings is not applied there. Channel is set here as a fallback.
/// </summary>
public class EdgePageTest : PageTest
{
    public override Task<BrowserTypeLaunchOptions?> LaunchOptionsAsync()
    {
        var options = PlaywrightSettingsProvider.LaunchOptions;
        options.Channel ??= "msedge";
        return Task.FromResult<BrowserTypeLaunchOptions?>(options);
    }
}
