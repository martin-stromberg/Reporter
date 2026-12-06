// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Interfaces;
using Reporter.Core.Models;
using Reporter.Core.ViewModels;
using Reporter.Data.Repositories;

namespace Reporter.Tests;

/// <summary>
/// Contains HTTPS upgrade decision tests for the <see cref="FeedDetailViewModel"/> edit flow.
/// </summary>
public class FeedDetailViewModelTests_HttpsUpgrade : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly ItemRepository _itemRepository;
    private readonly FeedRepository _feedRepository;
    private readonly CategoryRepository _categoryRepository;
    private readonly KeywordRepository _keywordRepository;
    private readonly FakeFeedSyncService _syncService = new();
    private readonly FakeNetworkStatusService _networkStatusService = new();
    private readonly FakeFeedHttpsUpgradeService _upgradeService = new();
    private readonly FakeLocalNotificationService _localNotificationService = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedDetailViewModelTests_HttpsUpgrade"/> class.
    /// </summary>
    public FeedDetailViewModelTests_HttpsUpgrade()
    {
        _factory = new TestDbContextFactory();
        _itemRepository = new ItemRepository(_factory, new FakeItemContentStore());
        _feedRepository = new FeedRepository(_factory, new FakeItemContentStore());
        _categoryRepository = new CategoryRepository(_factory);
        _keywordRepository = new KeywordRepository(_factory);
    }

    /// <summary>
    /// Disposes the test factory.
    /// </summary>
    public void Dispose()
    {
        _factory.Dispose();
    }

    /// <summary>
    /// Verifies that accepting the upgrade for a changed HTTP address persists the HTTPS candidate.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_ChangedHttpUrlUpgradeAccepted_PersistsHttpsUrl()
    {
        var feedId = await SeedFeedAsync("https://example.com/old");
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/feed";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(true);
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/feed";

        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Equal("https://example.com/feed", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that rejecting the upgrade for a changed HTTP address keeps the entered HTTP URL.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_ChangedHttpUrlUpgradeRejected_PersistsEnteredHttpUrl()
    {
        var feedId = await SeedFeedAsync("https://example.com/old");
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/rejected";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(false);
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/rejected";

        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Equal("http://example.com/rejected", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that a failed probe for a changed HTTP address keeps the entered HTTP URL.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_ChangedHttpUrlProbeFailed_PersistsEnteredHttpUrl()
    {
        var feedId = await SeedFeedAsync("https://example.com/old");
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = null;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(true);
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/failed";

        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Equal("http://example.com/failed", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that a user can deliberately change a stored HTTPS feed back to HTTP by rejecting the upgrade.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_HttpsToHttpUpgradeRejected_PersistsManualDowngradeChoice()
    {
        var feedId = await SeedFeedAsync("https://example.com/feed");
        var viewModel = CreateViewModel();
        _upgradeService.NextResult = "https://example.com/feed";
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) => Task.FromResult(false);
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/feed";

        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Equal("http://example.com/feed", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that saving an unchanged HTTP URL never probes — editing only the
    /// notification switch must not trigger the upgrade question again.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_UnchangedHttpUrl_DoesNotProbe()
    {
        var feedId = await SeedFeedAsync("http://example.com/feed");
        var viewModel = CreateViewModel();
        var confirmationCalls = 0;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) =>
        {
            confirmationCalls++;
            return Task.FromResult(true);
        };
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditNotificationsEnabled = false;

        await viewModel.SaveEditCommand.ExecuteAsync(null);
        viewModel.EditCommand.Execute(null);
        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Empty(_upgradeService.RequestedUrls);
        Assert.Equal(0, confirmationCalls);
        Assert.Equal("http://example.com/feed", (await _feedRepository.GetByIdAsync(feedId))?.Url);
        Assert.False((await _feedRepository.GetByIdAsync(feedId))?.NotificationsEnabled);
    }

    /// <summary>
    /// Verifies that the probe still runs once the HTTP address is actually edited again.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_HttpUrlEditedAgain_ProbesAgain()
    {
        var feedId = await SeedFeedAsync("http://example.com/feed");
        var viewModel = CreateViewModel();
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);

        await viewModel.SaveEditCommand.ExecuteAsync(null);
        Assert.Empty(_upgradeService.RequestedUrls);

        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/changed";

        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Equal(["http://example.com/changed"], _upgradeService.RequestedUrls);
    }

    /// <summary>
    /// Verifies that offline saving performs no HTTPS probe and keeps HTTP storable.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_Offline_DoesNotProbe()
    {
        var feedId = await SeedFeedAsync("https://example.com/feed");
        _networkStatusService.IsOnline = false;
        var viewModel = CreateViewModel();
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/feed";

        await viewModel.SaveEditCommand.ExecuteAsync(null);

        Assert.Empty(_upgradeService.RequestedUrls);
        Assert.Equal("http://example.com/feed", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that closing the edit sheet while the probe is in flight neither
    /// shows the confirmation nor persists the edit.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_SheetClosedDuringProbe_DoesNotPersistOrConfirm()
    {
        var feedId = await SeedFeedAsync("https://example.com/original");
        var viewModel = CreateViewModel();
        var probeGate = new TaskCompletionSource<string?>();
        _upgradeService.ProbeHandler = _ => probeGate.Task;
        var confirmationCalls = 0;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) =>
        {
            confirmationCalls++;
            return Task.FromResult(true);
        };
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/feed";

        var saveTask = viewModel.SaveEditCommand.ExecuteAsync(null);
        viewModel.CloseEditFormCommand.Execute(null);
        probeGate.SetResult("https://example.com/feed");
        await saveTask;

        Assert.Equal(0, confirmationCalls);
        Assert.Equal("https://example.com/original", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that the page-disappearing cancellation entry point aborts an
    /// in-flight edit probe before confirmation or persistence.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_PageDisappearingDuringProbe_DoesNotPersistOrConfirm()
    {
        var feedId = await SeedFeedAsync("https://example.com/original");
        var viewModel = CreateViewModel();
        var probeGate = new TaskCompletionSource<string?>();
        _upgradeService.ProbeHandler = _ => probeGate.Task;
        var confirmationCalls = 0;
        viewModel.ConfirmHttpsUpgradeAsync = (_, _) =>
        {
            confirmationCalls++;
            return Task.FromResult(true);
        };
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditUrl = "http://example.com/navigation-aborted";

        var saveTask = viewModel.SaveEditCommand.ExecuteAsync(null);
        viewModel.CancelPendingEditProbe();
        probeGate.SetResult("https://example.com/navigation-aborted");
        await saveTask;

        Assert.Equal(0, confirmationCalls);
        Assert.Equal("https://example.com/original", (await _feedRepository.GetByIdAsync(feedId))?.Url);
    }

    /// <summary>
    /// Verifies that editing the URL while the non-cancellable repository update
    /// is in flight prevents all later form resets/reloads, even though that
    /// already started write itself may complete.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveEdit_UrlEditedDuringRepositoryUpdate_DoesNotResetOrReloadState()
    {
        var feedId = await SeedFeedAsync("http://example.com/original");
        var gatedRepository = new GatedUpdateFeedRepository(_feedRepository);
        var viewModel = CreateViewModel(gatedRepository);
        await viewModel.LoadAsync(feedId);
        viewModel.EditCommand.Execute(null);
        viewModel.EditNotificationsEnabled = false;

        var saveTask = viewModel.SaveEditCommand.ExecuteAsync(null);
        await gatedRepository.UpdateStarted.Task;
        viewModel.EditUrl = "http://example.com/edited-during-save";
        gatedRepository.ContinueUpdate.SetResult();
        await saveTask;

        Assert.True(viewModel.ShowEditForm);
        Assert.Equal("http://example.com/edited-during-save", viewModel.EditUrl);
        Assert.Equal(string.Empty, viewModel.ErrorMessage);
    }

    private sealed class GatedUpdateFeedRepository : DelegatingFeedRepository
    {
        private readonly IFeedRepository _inner;

        public GatedUpdateFeedRepository(IFeedRepository inner)
            : base(inner)
        {
            _inner = inner;
        }

        public TaskCompletionSource UpdateStarted { get; } = new();

        public TaskCompletionSource ContinueUpdate { get; } = new();

        public override async Task UpdateAsync(Feed feed)
        {
            UpdateStarted.TrySetResult();
            await ContinueUpdate.Task;
            await _inner.UpdateAsync(feed);
        }
    }

    private async Task<Guid> SeedFeedAsync(string url)
    {
        var feedId = Guid.NewGuid();
        await _feedRepository.AddAsync(new Feed
        {
            Id = feedId,
            Url = url,
            Title = "Test Feed",
            NotificationsEnabled = true,
        });
        return feedId;
    }

    private FeedDetailViewModel CreateViewModel(IFeedRepository? feedRepository = null)
    {
        return new FeedDetailViewModel(
            _itemRepository,
            feedRepository ?? _feedRepository,
            _syncService,
            _categoryRepository,
            _networkStatusService,
            _keywordRepository,
            _upgradeService,
            _localNotificationService);
    }
}
