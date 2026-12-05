using Microsoft.Playwright;
using NUnit.Framework.Interfaces;

namespace DeoVR_e2e;

[TestFixture]
public class TopPicksPlaybackTest : EdgePageTest
{
    private const string HomeUrl = "https://deovr.com/";
    private static readonly TimeSpan MinimumPlayback = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan PlaybackStartTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan PauseCheckWindow = TimeSpan.FromSeconds(5);

    private TextWriter _output = TextWriter.Null;

    private ILocator PremiumDialog => Page.GetByRole(AriaRole.Heading, new() { Name = "Unlock DeoVR Premium" });

    [SetUp]
    public async Task SetUp()
    {
        _output = TestContext.Out;
        SetDefaultExpectTimeout(15_000);

        Page.Console += (_, message) =>
        {
            if (message.Type == "error")
                Log($"Browser console error: {message.Text}");
        };
        Page.PageError += (_, error) => Log($"Page error: {error}");

        await Context.Tracing.StartAsync(new()
        {
            Title = TestContext.CurrentContext.Test.FullName,
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
    }

    [TearDown]
    public async Task TearDown()
    {
        if (TestContext.CurrentContext.Result.Outcome.Status != TestStatus.Failed)
        {
            await Context.Tracing.StopAsync();
            return;
        }

        var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "playwright-artifacts");
        Directory.CreateDirectory(directory);
        var name = TestContext.CurrentContext.Test.Name;
        var screenshotPath = Path.Combine(directory, $"{name}.png");
        var tracePath = Path.Combine(directory, $"{name}.trace.zip");

        Log($"Failed at URL: {Page.Url}");
        await Page.ScreenshotAsync(new() { Path = screenshotPath, FullPage = true });
        await Context.Tracing.StopAsync(new() { Path = tracePath });
        TestContext.AddTestAttachment(screenshotPath, "Screenshot at failure");
        TestContext.AddTestAttachment(tracePath, "Playwright trace");
        Log($"Screenshot: {screenshotPath}");
        Log($"Trace: {tracePath}");
    }

    [Test]
    public async Task GuestCanPlayFirstFreeTopPick()
    {
        Log("Step 1: open the home page");
        await Page.GotoAsync(HomeUrl);
        var topPicksTab = Page.Locator("main a[href='/categories/top-picks-vr']:not(article *)", new() { HasTextString = "Top Picks" });
        await Expect(topPicksTab).ToBeVisibleAsync();

        Log("Step 2: open Top Picks");
        await topPicksTab.ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/categories/top-picks-vr"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Top Picks VR Videos" })).ToBeVisibleAsync();
        var cards = Page.Locator("main article");
        await Expect(cards.First).ToBeVisibleAsync();
        var cardCount = await cards.CountAsync();
        Log($"Top Picks grid: {cardCount} cards loaded");

        Log("Step 3: open the first card without the Premium tag");
        var (position, title, href) = await FindFirstFreeCard(cards, cardCount);
        Log($"Chosen card #{position}: \"{title}\" ({href})");
        await cards.Nth(position - 1).GetByRole(AriaRole.Heading).GetByRole(AriaRole.Link).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex($"{Regex.Escape(href)}($|[?#])"));
        await Expect(Page.Locator("main h1")).ToContainTextAsync(title);

        Log($"Step 4: start playback on {Page.Url}");
        var firstPlay = Page.GetByTestId("first-play-btn");
        var premiumPreview = Page.GetByRole(AriaRole.Img, new() { Name = "video preview" });
        await Expect(firstPlay.Or(premiumPreview)).ToBeVisibleAsync();
        if (await premiumPreview.IsVisibleAsync())
        {
            await premiumPreview.ClickAsync();
            await Expect(PremiumDialog).ToBeVisibleAsync();
            Assert.Fail($"Card #{position} \"{title}\" has no Premium tag, but {Page.Url} requires Premium");
        }
        await firstPlay.ClickAsync();
        var playingAt = await WaitForPlaybackProgress(MinimumPlayback, PlaybackStartTimeout);
        var playPause = Page.GetByTestId("play-pause-btn");
        await Expect(playPause).ToHaveAttributeAsync("title", "Pause");
        Log($"Playback is running, current time {playingAt}");

        Log("Step 5: pause");
        await Page.GetByTestId("player-overlay").HoverAsync();
        await playPause.ClickAsync();
        await Expect(playPause).ToHaveAttributeAsync("title", "Play");
        var pausedAt = await TryReadCurrentTime();
        await Task.Delay(PauseCheckWindow);
        var afterWait = await TryReadCurrentTime();
        Log($"Paused at {pausedAt}, {PauseCheckWindow.TotalSeconds} s later: {afterWait}");
        Assert.That(pausedAt, Is.Not.Null, $"Time display is not readable after Pause on {Page.Url}");
        Assert.That(afterWait, Is.EqualTo(pausedAt), $"Time kept changing after Pause on {Page.Url}");
    }

    private async Task<(int Position, string Title, string Href)> FindFirstFreeCard(ILocator cards, int count)
    {
        var skipped = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var card = cards.Nth(i);
            if (await card.GetByRole(AriaRole.Link, new() { Name = "Premium video" }).CountAsync() > 0)
            {
                skipped.Add(i + 1);
                continue;
            }

            var link = card.GetByRole(AriaRole.Heading).GetByRole(AriaRole.Link);
            var title = (await link.InnerTextAsync()).Trim();
            var href = await link.GetAttributeAsync("href") ?? "";
            if (skipped.Count > 0)
                Log($"Skipped Premium cards at positions: {string.Join(", ", skipped)}");
            return (i + 1, title, href);
        }

        throw new AssertionException($"All {count} loaded Top Picks cards are Premium, no free video to play");
    }

    private async Task<TimeSpan> WaitForPlaybackProgress(TimeSpan minimum, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        TimeSpan? last = null;
        while (DateTime.UtcNow < deadline)
        {
            if (await PremiumDialog.IsVisibleAsync())
                Assert.Fail($"Premium dialog appeared after pressing Play on {Page.Url}");

            last = await TryReadCurrentTime();
            if (last >= minimum)
                return last.Value;

            await Task.Delay(500);
        }

        Assert.That(last, Is.GreaterThanOrEqualTo(minimum), $"Playback did not reach {minimum} within {timeout.TotalSeconds} s on {Page.Url}, last shown time: {last?.ToString() ?? "none"}");
        return last!.Value;
    }

    private async Task<TimeSpan?> TryReadCurrentTime()
    {
        var display = Page.GetByTestId("time-display");
        if (await display.CountAsync() == 0)
            return null;

        var text = await display.TextContentAsync() ?? "";
        var seconds = 0;
        foreach (var part in text.Split('/')[0].Trim().Split(':'))
        {
            if (!int.TryParse(part, out var value))
                return null;
            seconds = seconds * 60 + value;
        }
        return TimeSpan.FromSeconds(seconds);
    }

    private void Log(string message) => _output.WriteLine(message);
}
