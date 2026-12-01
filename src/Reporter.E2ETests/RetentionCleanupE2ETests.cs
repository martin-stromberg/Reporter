// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Reporter.Core.Resources.Strings;

namespace Reporter.E2ETests;

/// <summary>
/// E2E proof of the retention tombstones: a dedicated <c>Reporter.exe</c>
/// instance downloads the stub feed's article; after the process is stopped
/// and the stored row is backdated beyond the retention window, a second
/// instance on the same <c>REPORTER_DB_PATH</c> runs its startup cleanup, must
/// record the tombstone and must suppress the re-delivered article on the next
/// sync instead of re-creating it as an unread entry. Runs serially inside the
/// <c>E2E</c> collection; the stub server of the shared fixture serves the
/// feed document for both instances.
/// </summary>
[Collection(E2ETestCollection.CollectionName)]
public sealed class RetentionCleanupE2ETests
{
    private readonly ReporterAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="RetentionCleanupE2ETests"/> class.
    /// </summary>
    /// <param name="fixture">The shared app/stub-server fixture.</param>
    public RetentionCleanupE2ETests(ReporterAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// First start: the feed is added and synced. After the app exits, every
    /// stored item is marked read and backdated past the retention window.
    /// Second start: the startup cleanup deletes the expired rows and records
    /// their dedup keys as tombstones; the startup refresh re-downloads the
    /// still-served article, which the tombstone suppresses — the items table
    /// stays empty and the sync log reports the suppressed count.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    [Trait("Category", "E2E")]
    [OsInterface]
    public async Task SecondStart_TombstonesSuppressRedeliveredItems()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"reporter-e2e-retention-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);
        var databasePath = Path.Combine(tempDirectory, "reporter.db");
        var appPath = ReporterAppFixture.ResolveAppPath();
        var feedUrl = $"{_fixture.Server.BaseUrl}/feeds/retention-feed.xml";

        try
        {
            await SeedFeedAndItemsAsync(appPath, databasePath, feedUrl);
            await FeedDbAssertions.MarkAllItemsExpiredReadAsync(databasePath);
            await VerifySuppressionOnSecondStartAsync(appPath, databasePath);
        }
        finally
        {
            // A leftover temp directory is tolerable; failing teardown is not.
            await E2EProcessGuard.TryDeleteDirectoryAsync(tempDirectory);
        }
    }

    // First app instance on the fresh database: adds the stub feed through the
    // regular UI flow and syncs it, so the items table holds the article the
    // retention cleanup will delete on the next start.
    private async Task SeedFeedAndItemsAsync(string appPath, string databasePath, string feedUrl)
    {
        var (process, processId) = StartAppInstance(appPath, databasePath);
        try
        {
            using var automation = new UIA3Automation();
            using var app = Application.Attach(process);
            var window = app.GetMainWindow(automation, TimeSpan.FromMinutes(2))
                ?? throw new InvalidOperationException(
                    "Reporter.exe did not show a main window within two minutes. " +
                    "The suite requires an interactive Windows desktop session.");

            SelectTab(window, AppResources.TabFeeds);
            var addButton = UiRetry.WaitForElementByName(window, AppResources.ActionAddFeed, ControlType.Button);
            UiRetry.InvokeOrClick(addButton);
            var urlEntry = UiRetry.WaitForElement(
                window,
                cf => cf.ByName(AppResources.PlaceholderFeedSearch).Or(cf.ByControlType(ControlType.Edit)),
                description: "URL entry");
            UiRetry.SetText(urlEntry, feedUrl);
            var directAdd = UiRetry.WaitForElementByName(window, AppResources.ButtonDirectAdd, ControlType.Button);
            UiRetry.InvokeOrClick(directAdd);
            UiRetry.WaitForCard(window, "retention-feed.xml", TimeSpan.FromSeconds(15));

            // The manual full refresh covers environments where the startup
            // sync is still settling; the awaited DB row is the real observable.
            SelectTab(window, AppResources.TabUnread);
            var refresh = UiRetry.WaitForElementByName(window, AppResources.ButtonRefresh);
            UiRetry.InvokeOrClick(refresh);

            Assert.True(
                await FeedDbAssertions.ItemExistsAsync(databasePath, "retention-feed article", TimeSpan.FromMinutes(1)),
                $"No item row 'retention-feed article' found in {databasePath}.");
        }
        finally
        {
            await E2EProcessGuard.KillAndWaitAsync(processId);
            process.Dispose();
        }
    }

    // Second app instance on the same database: the startup cleanup must have
    // deleted the backdated rows into item_tombstones; a full sync afterwards
    // must suppress the re-delivered article instead of importing it again.
    private async Task VerifySuppressionOnSecondStartAsync(string appPath, string databasePath)
    {
        var (process, processId) = StartAppInstance(appPath, databasePath);
        try
        {
            Assert.True(
                await FeedDbAssertions.ItemTombstonesExistAsync(databasePath, TimeSpan.FromMinutes(1)),
                $"The startup cleanup wrote no row to item_tombstones in {databasePath}.");
            Assert.True(
                await FeedDbAssertions.ItemsAreEmptyAsync(databasePath, TimeSpan.FromMinutes(1)),
                $"The startup cleanup left item rows in {databasePath}.");

            using var automation = new UIA3Automation();
            using var app = Application.Attach(process);
            var window = app.GetMainWindow(automation, TimeSpan.FromMinutes(2))
                ?? throw new InvalidOperationException(
                    "Reporter.exe did not show a main window within two minutes. " +
                    "The suite requires an interactive Windows desktop session.");

            // A manual refresh guarantees the suppression path ran even when
            // the startup sync finished before the window was ready.
            SelectTab(window, AppResources.TabUnread);
            var refresh = UiRetry.WaitForElementByName(window, AppResources.ButtonRefresh);
            UiRetry.InvokeOrClick(refresh);

            Assert.True(
                await FeedDbAssertions.SyncLogMessageContainsAsync(databasePath, "suppressed", TimeSpan.FromMinutes(1)),
                $"No sync log row with a 'suppressed' count found in {databasePath}.");
            Assert.Equal(
                0L,
                await FeedDbAssertions.ItemCountAsync(databasePath));

            // The key is still delivered, so the tombstone must survive the
            // prune pass of the successful sync.
            Assert.True(
                await FeedDbAssertions.ItemTombstonesExistAsync(databasePath, TimeSpan.FromSeconds(5)),
                $"The tombstone in {databasePath} was pruned although the feed still delivers the key.");
        }
        finally
        {
            await E2EProcessGuard.KillAndWaitAsync(processId);
            process.Dispose();
        }
    }

    // Launches a dedicated Reporter.exe against the shared stub server and the
    // given database; the demo seed stays disabled so the items table only
    // carries the article of this test's feed. The PID is recorded separately
    // because FlaUI may replace the Process object during Application.Attach.
    private (Process Process, int ProcessId) StartAppInstance(string appPath, string databasePath)
    {
        var startInfo = new ProcessStartInfo(appPath) { UseShellExecute = false };
        startInfo.Environment["REPORTER_FEEDSEARCH_ENDPOINT"] = _fixture.Server.DirectoryUrl;
        startInfo.Environment["REPORTER_DB_PATH"] = databasePath;
        startInfo.Environment["REPORTER_DISABLE_DEMO_SEED"] = "1";
        var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start '{appPath}'.");
        E2EProcessGuard.TrackProcess(process);
        return (process, process.Id);
    }

    // Selects a tab via the shared tab handling of UiRetry: on the narrow
    // window a tab may only be reachable via the NavigationView overflow
    // button.
    private static void SelectTab(Window window, string tabTitle)
    {
        var selected = UiRetry.SelectTab(window, tabTitle);
        Assert.True(selected, $"Tab '{tabTitle}' was not found.");
    }
}
