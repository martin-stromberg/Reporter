// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Models;
using Reporter.Core.Resources.Strings;
using Reporter.Core.Services;
using Reporter.Core.ViewModels;
using Reporter.Data.Repositories;

namespace Reporter.Tests;

/// <summary>
/// Contains HTTPS upgrade decision tests for the <see cref="FeedsViewModel"/> add flows.
/// </summary>
public class FeedsViewModelTests_HttpsUpgrade : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly FeedRepository _feedRepository;
    private readonly CategoryRepository _categoryRepository;
    private readonly FakeFeedSyncService _syncService = new();
    private readonly FakeFeedSearchService _searchService = new();
    private readonly FakeFeedIconService _feedIconService = new();
    private readonly FakeFeedHttpsUpgradeService _upgradeService = new();
    private readonly FakeNetworkStatusService _networkStatusService = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedsViewModelTests_HttpsUpgrade"/> class.
    /// </summary>
    public FeedsViewModelTests_HttpsUpgrade()
    {
        _factory = new TestDbContextFactory();
        _feedRepository = new FeedRepository(_factory, new FakeItemContentStore());
        _categoryRepository = new CategoryRepository(_factory);
    }

    /// <summary>
    /// Disposes the test factory.
    /// </summary>
    public void Dispose()
    {
        _factory.Dispose();
    }

    /// <summary>
    /// Verifies that accepting the upgrade persists the HTTPS candidate as the normal feed URL.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_HttpUpgradeAccepted_PersistsHttpsUrl()
    {
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/feed";
        var confirmationCalls = 0;
        viewModel.ConfirmHttpsUpgradeAsync = (original, candidate) =>
        {
            confirmationCalls++;
            Assert.Equal("http://example.com/feed", original);
            Assert.Equal("https://example.com/feed", candidate);
            return Task.FromResult(true);
        };
        viewModel.NewUrl = "http://example.com/feed";

        await viewModel.DirectAddCommand.ExecuteAsync(null);

        Assert.Null(await _feedRepository.GetByUrlAsync("http://example.com/feed"));
        Assert.NotNull(await _feedRepository.GetByUrlAsync("https://example.com/feed"));
        Assert.Equal(1, confirmationCalls);
    }

    /// <summary>
    /// Verifies that rejecting the upgrade keeps the original HTTP URL.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_HttpUpgradeRejected_PersistsOriginalHttpUrl()
    {
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/feed";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(false);
        viewModel.NewUrl = "http://example.com/feed";

        await viewModel.DirectAddCommand.ExecuteAsync(null);

        Assert.NotNull(await _feedRepository.GetByUrlAsync("http://example.com/feed"));
        Assert.Null(await _feedRepository.GetByUrlAsync("https://example.com/feed"));
    }

    /// <summary>
    /// Verifies that an unavailable probe never upgrades silently.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_HttpUpgradeUnavailable_PersistsOriginalHttpUrl()
    {
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = null;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(true);
        viewModel.NewUrl = "http://example.com/unavailable";

        await viewModel.DirectAddCommand.ExecuteAsync(null);

        Assert.NotNull(await _feedRepository.GetByUrlAsync("http://example.com/unavailable"));
    }

    /// <summary>
    /// Verifies that a missing confirmation callback never upgrades silently.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_HttpUpgradeMissingCallback_PersistsOriginalHttpUrl()
    {
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/probed";
        viewModel.NewUrl = "http://example.com/probed";

        await viewModel.DirectAddCommand.ExecuteAsync(null);

        Assert.NotNull(await _feedRepository.GetByUrlAsync("http://example.com/probed"));
        Assert.Null(await _feedRepository.GetByUrlAsync("https://example.com/probed"));
    }

    /// <summary>
    /// Verifies that offline direct add does not probe and still stores the validated HTTP URL.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_Offline_DoesNotProbe()
    {
        var viewModel = CreateViewModel();
        _networkStatusService.IsOnline = false;
        _networkStatusService.RaiseConnectivityChanged();
        viewModel.NewUrl = "http://example.com/feed";

        await viewModel.DirectAddCommand.ExecuteAsync(null);

        Assert.NotNull(await _feedRepository.GetByUrlAsync("http://example.com/feed"));
        Assert.Empty(_upgradeService.RequestedUrls);
    }

    /// <summary>
    /// Verifies that subscribing an HTTP search result persists the HTTPS candidate when accepted.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SubscribeResult_HttpUpgradeAccepted_PersistsHttpsUrl()
    {
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/feed";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(true);

        await viewModel.SubscribeResultCommand.ExecuteAsync(new FeedSearchResult
        {
            FeedUrl = "http://example.com/feed",
            MatchKind = FeedSearchMatchKind.Directory,
        });

        Assert.NotNull(await _feedRepository.GetByUrlAsync("https://example.com/feed"));
    }

    /// <summary>
    /// Verifies that subscribing an HTTP search result keeps the original HTTP URL when rejected.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SubscribeResult_HttpUpgradeRejected_PersistsOriginalHttpUrl()
    {
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/other";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(false);

        await viewModel.SubscribeResultCommand.ExecuteAsync(new FeedSearchResult
        {
            FeedUrl = "http://example.com/other",
            MatchKind = FeedSearchMatchKind.Directory,
        });

        Assert.NotNull(await _feedRepository.GetByUrlAsync("http://example.com/other"));
    }

    /// <summary>
    /// Verifies that closing the add sheet while the probe is in flight neither
    /// shows the confirmation nor persists the feed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_SheetClosedDuringProbe_DoesNotPersistOrConfirm()
    {
        var viewModel = CreateViewModel();
        var probeGate = new TaskCompletionSource<string?>();
        _upgradeService.ProbeHandler = _ => probeGate.Task;
        var confirmationCalls = 0;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) =>
        {
            confirmationCalls++;
            return Task.FromResult(true);
        };
        viewModel.NewUrl = "http://example.com/aborted";

        var addTask = viewModel.DirectAddCommand.ExecuteAsync(null);
        viewModel.CloseAddFormCommand.Execute(null);
        probeGate.SetResult("https://example.com/aborted");
        await addTask;

        Assert.Equal(0, confirmationCalls);
        Assert.Null(await _feedRepository.GetByUrlAsync("http://example.com/aborted"));
        Assert.Null(await _feedRepository.GetByUrlAsync("https://example.com/aborted"));
    }

    /// <summary>
    /// Verifies that the add-flow cancellation token reaches the favicon lookup
    /// and that closing the sheet during that lookup prevents the later persist.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_SheetClosedDuringFaviconLookup_DoesNotPersist()
    {
        var viewModel = CreateViewModel();
        var lookupStarted = new TaskCompletionSource();
        var lookupGate = new TaskCompletionSource<string?>();
        _feedIconService.TryFindHandler = async (_, _, _) =>
        {
            lookupStarted.TrySetResult();
            return await lookupGate.Task;
        };
        viewModel.NewUrl = "http://example.com/favicon-cancelled";

        var addTask = viewModel.DirectAddCommand.ExecuteAsync(null);
        await lookupStarted.Task;
        viewModel.CloseAddFormCommand.Execute(null);
        lookupGate.SetResult("https://example.com/favicon.ico");
        await addTask;

        var token = Assert.Single(_feedIconService.ReceivedCancellationTokens);
        Assert.True(token.CanBeCanceled);
        Assert.True(token.IsCancellationRequested);
        Assert.Null(await _feedRepository.GetByUrlAsync("http://example.com/favicon-cancelled"));
    }

    /// <summary>
    /// Verifies that the page-disappearing cancellation entry point aborts an
    /// in-flight add probe before confirmation or persistence.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DirectAdd_PageDisappearingDuringProbe_DoesNotPersistOrConfirm()
    {
        var viewModel = CreateViewModel();
        var probeGate = new TaskCompletionSource<string?>();
        _upgradeService.ProbeHandler = _ => probeGate.Task;
        var confirmationCalls = 0;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) =>
        {
            confirmationCalls++;
            return Task.FromResult(true);
        };
        viewModel.NewUrl = "http://example.com/navigation-aborted";

        var addTask = viewModel.DirectAddCommand.ExecuteAsync(null);
        viewModel.CancelPendingAddFlowProbe();
        probeGate.SetResult("https://example.com/navigation-aborted");
        await addTask;

        Assert.Equal(0, confirmationCalls);
        Assert.Null(await _feedRepository.GetByUrlAsync("http://example.com/navigation-aborted"));
        Assert.Null(await _feedRepository.GetByUrlAsync("https://example.com/navigation-aborted"));
    }

    /// <summary>
    /// Verifies that duplicate validation runs against the confirmed HTTPS URL, not the original HTTP input.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AddFlow_DuplicateCheckUsesConfirmedUrl()
    {
        await _feedRepository.AddAsync(new Feed
        {
            Id = Guid.NewGuid(),
            Url = "https://example.com/feed",
            Title = "Existing",
            NotificationsEnabled = true,
        });
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/feed";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(true);
        viewModel.NewUrl = "http://example.com/feed";

        await viewModel.DirectAddCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.ErrorFeedDuplicate, viewModel.ErrorMessage);
        Assert.Null(await _feedRepository.GetByUrlAsync("http://example.com/feed"));
    }

    private FeedsViewModel CreateViewModel()
    {
        return new FeedsViewModel(
            _feedRepository,
            _categoryRepository,
            _syncService,
            _searchService,
            _feedIconService,
            _upgradeService,
            _networkStatusService);
    }
}
