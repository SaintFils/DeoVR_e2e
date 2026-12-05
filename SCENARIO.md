# Guest watches a Top Pick: E2E scenario

## User path

https://deovr.com/ → Top Picks → first free video → playback

A first-time visitor without an account usually does not know what to search for, so they open a curated collection. Top Picks is shown as a tab right in the home feed: it is the showcase DeoVR promotes to everyone. If a guest cannot get from it to a playing video, the site fails its main promise for new users.

The path crosses several parts of the product: the home page, the category grid, navigation inside the site, the video page and the player. Failures usually happen at the joints between them, so the path is checked end to end.

## What the test proves and what it does not

It proves that a guest can open Top Picks, open a free video from it, start playback, and pause it.

It does not prove that the picture is correct. The video is drawn on a canvas, so stereo layout, quality and VR mode are not visible to the test. Growing playback time is used as a proxy for "the player is decoding and playing".

The test does not use a fixed video. It checks whatever is currently first in Top Picks, so a failure can mean a broken video in the showcase, not only broken code. The logs are written so that QA can tell these apart.

## Scenario

**Preconditions:** guest, not signed in (fresh browser context, no cookies).

| # | Step | Expected result | Logged on failure |
|---|---|---|---|
| 1 | Open https://deovr.com/ | Home page loads. Under the "VR Videos" heading there is a row of feed tabs: For You, New, Trending, Top Picks, FRAFF | URL, screenshot |
| 2 | In that row, click the "Top Picks" tab (between Trending and FRAFF) | `/categories/top-picks-vr` opens with the heading "Top Picks VR Videos", sort tabs (For You, New, Trending (Month)) and a grid of video cards below them | URL, number of cards |
| 3 | In the grid, going left to right and top to bottom, find the first card without the pink crown icon in the top-left corner of its thumbnail (tooltip "Premium video"), and click its title under the thumbnail | The video page opens: the player is at the top, the title under it matches the card title, the URL matches the card link | position, title, card URL, skipped Premium positions |
| 4 | Click the round Play button in the centre of the player | No "Unlock DeoVR Premium" dialog appears. A control bar appears at the bottom of the player: its first button on the left shows Pause, and the time next to it (current / total, for example `00:02 / 10:00`) grows from 00:00 | video URL, shown time, whether the Premium dialog appeared |
| 5 | Move the mouse over the player to show the control bar (it hides when the mouse is idle) and click Pause, the first button on the left | The button turns back into Play, and the current time stays the same for 5 seconds | video URL, time before and after |

## Decisions

- **Premium videos are skipped, not treated as a result.** For a guest the Premium dialog is correct behaviour, so failing on it would be a false alarm, and passing would claim playback that was not checked. The test takes the first card without the "Premium video" tag and logs the skipped positions.
- **Tag and page must agree.** If a card has no "Premium video" tag but the video page shows the "Unlock DeoVR Premium" dialog, the test fails: the showcase promises a free video that is not free.
- **Cards are found by their tag and title, not by fixed position**, because the default sort ("Trending (Month)") changes over time.
- **No fixed sleeps.** Each step waits for a condition (page, element, time value) with a timeout.
- **Diagnostics.** Every step writes its name, URL and video to the test output. On failure the test saves a screenshot and a Playwright trace that shows actions, page state, network and browser console step by step. Browser console errors are always logged.

## Simplifications and how it would work in reality

- **Production instead of a test environment.** The test runs against the live site with live data. In a real setup it would run on a staging environment with known test data, and a separate monitoring check would watch the production showcase.
- **Sign-in is not automated.** The first candidate path was "sign in from a video page and stay on the same video". The sign-in form is protected by reCAPTCHA v3. A manual sign-in and one automated sign-in in a Playwright-driven browser passed, but a repeated automated run was stopped by a captcha challenge. A UI sign-in test against production cannot be reliable, so it was dropped. In reality it would run on staging with test captcha keys or with captcha disabled, using test accounts from a pool and credentials from the CI secret store.
- **Live content.** The first Top Pick can be long (hours) and high resolution (4K, 8K), so startup can be slow. Timeouts are chosen with that in mind.
