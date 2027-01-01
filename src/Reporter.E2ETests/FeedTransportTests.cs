// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Resources.Strings;
using Reporter.Core.Services;

namespace Reporter.E2ETests;

/// <summary>
/// E2E proof of the controlled redirect/transport behavior against the real
/// app: a redirect loop is bounded by the app's own redirect handler (the
/// server-side hit count proves exactly how many requests were sent), a valid
/// cleartext redirect chain still syncs, and cleartext feeds carry the visible
/// "Unencrypted (HTTP)" marking on their card. Runs serially inside the
/// <c>E2E</c> collection against the shared <see cref="ReporterAppFixture"/>.
/// </summary>
[Collection(E2ETestCollection.CollectionName)]
public sealed class FeedTransportTests : IDisposable
{
    private readonly ReporterAppFixture _fixture;
    private readonly E2EPageHelpers _page;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedTransportTests"/> class.
    /// </summary>
    /// <param name="fixture">The shared app/stub-server fixture.</param>
    public FeedTransportTests(ReporterAppFixture fixture)
    {
        _fixture = fixture;
        _page = new E2EPageHelpers(fixture);
        FeedDbAssertions.DeleteAllFeedsAsync(_fixture.DatabasePath, _fixture.ContentDatabasePath).GetAwaiter().GetResult();
        _fixture.Server.ResetLoopStats();
    }

    /// <summary>
    /// Resets the UI after every test so leftover popups cannot cascade.
    /// </summary>
    public void Dispose()
    {
        try
        {
            _page.DismissPopups();
            FeedDbAssertions.DeleteAllFeedsAsync(_fixture.DatabasePath, _fixture.ContentDatabasePath).GetAwaiter().GetResult();
            FeedDbAssertions.MarkAllItemsReadAsync(_fixture.DatabasePath).GetAwaiter().GetResult();
            _page.SelectTab(AppResources.TabFeeds);
        }
        catch (Exception)
        {
            // A broken app is already reported by the failing test itself.
        }
    }

    /// <summary>
    /// A feed URL that redirects onto itself must not loop forever: the shared
    /// <see cref="FeedTransportHandler"/> stops after five redirect hops, so
    /// the server sees exactly six requests (initial + five follows) and the
    /// sync ends in the network-classified error state.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    [Trait("Category", "E2E")]
    [OsInterface]
    public async Task RedirectLoop_SyncStopsAfterBoundedHops()
    {
        var feedUrl = $"{_fixture.Server.BaseUrl}/redirect-loop";
        AddFeedViaUi(feedUrl);
        Assert.True(
            await FeedDbAssertions.FeedExistsAsync(_fixture.DatabasePath, feedUrl),
            $"No feed row with URL '{feedUrl}' found — the direct add did not persist the feed.");

        SyncAllViaUnreadTab();

        // Six requests = initial request plus the maximum of five redirect
        // follows; the sixth redirect response is no longer followed.
        var bounded = UiRetry.WaitFor(
            () => _fixture.Server.RedirectLoopHitCount >= 6,
            TimeSpan.FromSeconds(20));
        Assert.True(bounded, "The redirect loop did not receive the bounded requests in time — the sync may not have run.");

        // Grace period: no further requests may arrive after the bounded stop.
        Thread.Sleep(TimeSpan.FromSeconds(3));
        Assert.Equal(6, _fixture.Server.RedirectLoopHitCount);

        Assert.True(
            await FeedDbAssertions.FeedMessageKindIsAsync(_fixture.DatabasePath, feedUrl, FeedSyncErrorKind.Network),
            "The redirect overflow was not persisted as a network-classified feed error.");
    }

    /// <summary>
    /// Control test for issue #226's compatibility requirement: a cleartext
    /// HTTP feed behind a cleartext redirect chain must keep working — the
    /// redirect handler follows the chain and the sync stores the article.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    [Trait("Category", "E2E")]
    [OsInterface]
    public async Task RedirectChain_CleartextHttp_StillSyncs()
    {
        var feedUrl = $"{_fixture.Server.BaseUrl}/redirect-chain";
        AddFeedViaUi(feedUrl);
        Assert.True(
            await FeedDbAssertions.FeedExistsAsync(_fixture.DatabasePath, feedUrl),
            $"No feed row with URL '{feedUrl}' found — the direct add did not persist the feed.");

        SyncAllViaUnreadTab();

        Assert.True(
            await FeedDbAssertions.ItemExistsAsync(_fixture.DatabasePath, "redirect-chain article"),
            "The article behind the cleartext redirect chain was not synced — HTTP redirect support regressed.");
    }

    /// <summary>
    /// Happy path of the cleartext transport story: adding a plain HTTP-only
    /// feed works without any upgrade confirmation dialog (the probe against
    /// the TLS-less stub fails silently), the sync succeeds and the visible
    /// "Unencrypted (HTTP)" chip renders both on the feed card and in the
    /// feed detail header.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    [Trait("Category", "E2E")]
    [OsInterface]
    public async Task InsecureTransportChip_ShownOnCleartextFeedCardAndDetail()
    {
        var feedUrl = $"{_fixture.Server.BaseUrl}/feeds/chip-target.xml";
        AddFeedViaUi(feedUrl);

        // The HTTPS upgrade probe against the plain-HTTP stub never reaches a
        // confirmation: no upgrade dialog may appear during or after the add.
        Assert.Null(UiRetry.TryFindElementByName(
            _fixture.GetMainWindow(),
            AppResources.FeedHttpsUpgradePromptTitle,
            timeout: TimeSpan.FromSeconds(1)));

        Assert.True(
            await FeedDbAssertions.FeedExistsAsync(_fixture.DatabasePath, feedUrl),
            $"No feed row with URL '{feedUrl}' found — the direct add did not persist the feed.");

        var card = _page.WaitForFeedCard("chip-target.xml");
        var chipVisible = UiRetry.WaitFor(
            () =>
            {
                try
                {
                    return card.FindFirstDescendant(cf => cf.ByName(AppResources.FeedTransportInsecureLabel)) is not null
                        || UiRetry.TryFindElementByName(
                            _fixture.GetMainWindow(),
                            AppResources.FeedTransportInsecureLabel,
                            timeout: TimeSpan.FromMilliseconds(300)) is not null;
                }
                catch (Exception)
                {
                    return false;
                }
            },
            TimeSpan.FromSeconds(10));
        Assert.True(chipVisible, "The cleartext feed card does not render the 'Unencrypted (HTTP)' transport chip.");

        // The detail header carries the same marking.
        _page.OpenFeedDetail("chip-target.xml");
        var detailChipVisible = UiRetry.WaitFor(
            () =>
            {
                try
                {
                    return UiRetry.TryFindElementByName(
                        _fixture.GetMainWindow(),
                        AppResources.FeedTransportInsecureLabel,
                        timeout: TimeSpan.FromMilliseconds(300)) is not null;
                }
                catch (Exception)
                {
                    return false;
                }
            },
            TimeSpan.FromSeconds(10));
        Assert.True(detailChipVisible, "The feed detail header does not render the 'Unencrypted (HTTP)' transport chip.");
        _page.NavigateBackToFeedList();
    }

    // Opens the add sheet on the Feeds tab, enters the feed URL and confirms
    // via direct add. The HTTPS upgrade probe against the plain-HTTP stub
    // fails at the TLS handshake, so no confirmation dialog appears.
    private void AddFeedViaUi(string feedUrl)
    {
        _page.SelectTab(AppResources.TabFeeds);
        _page.OpenAddSheet();
        UiRetry.SetText(_page.WaitForUrlEntry(), feedUrl);
        var directAdd = UiRetry.WaitForElementByName(_fixture.GetMainWindow(), AppResources.ButtonDirectAdd, FlaUI.Core.Definitions.ControlType.Button);
        UiRetry.InvokeOrClick(directAdd);
        _page.WaitForAddSheetClosed();
    }

    // Triggers a full sync on the Unread tab, then returns to the Feeds tab.
    private void SyncAllViaUnreadTab()
    {
        _page.SelectTab(AppResources.TabUnread);
        var refresh = UiRetry.WaitForElementByName(_fixture.GetMainWindow(), AppResources.ButtonRefresh);
        UiRetry.InvokeOrClick(refresh);
        _page.SelectTab(AppResources.TabFeeds);
    }
}
