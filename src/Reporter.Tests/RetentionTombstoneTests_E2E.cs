// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using System.Text;
using Reporter.Core.Models;
using Reporter.Core.Services;
using Reporter.Data.Repositories;

namespace Reporter.Tests;

/// <summary>
/// Contains end-to-end tests for the item tombstones covering the full flow
/// from the retention cleanup over the tombstone recording to the follow-up
/// sync that must suppress the re-delivered articles instead of re-creating
/// them as unread entries.
/// </summary>
public class RetentionTombstoneTests_E2E : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly TestContentDbContextFactory _contentFactory;
    private readonly ItemContentRepository _contentStore;
    private readonly SettingsRepository _settingsRepository;
    private readonly KeywordRepository _keywordRepository;
    private readonly FeedRepository _feedRepository;
    private readonly ItemRepository _itemRepository;
    private readonly SyncLogRepository _syncLogRepository;
    private readonly FakeLocalNotificationService _localNotificationService;
    private readonly KeywordFilter _keywordFilter;
    private readonly RetentionCleanupService _cleanupService;

    /// <summary>
    /// Initializes a new instance of the <see cref="RetentionTombstoneTests_E2E"/> class.
    /// </summary>
    public RetentionTombstoneTests_E2E()
    {
        _factory = new TestDbContextFactory();
        _contentFactory = new TestContentDbContextFactory();
        _contentStore = new ItemContentRepository(_contentFactory);
        _settingsRepository = new SettingsRepository(_factory);
        _keywordRepository = new KeywordRepository(_factory);
        _feedRepository = new FeedRepository(_factory, _contentStore);
        _itemRepository = new ItemRepository(_factory, _contentStore);
        _syncLogRepository = new SyncLogRepository(_factory);
        _localNotificationService = new FakeLocalNotificationService();
        _keywordFilter = new KeywordFilter(_keywordRepository, new KeywordMatcher());
        _cleanupService = new RetentionCleanupService(_settingsRepository, _itemRepository, _keywordFilter, _contentStore);
    }

    /// <summary>
    /// Disposes the test factories.
    /// </summary>
    public void Dispose()
    {
        _factory.Dispose();
        _contentFactory.Dispose();
    }

    private FeedSyncService CreateService(string content)
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/rss+xml"),
        });
        var httpClient = new HttpClient(handler);
        var notificationService = new NotificationService(_settingsRepository, _keywordFilter, _localNotificationService);
        return new FeedSyncService(_feedRepository, _itemRepository, _syncLogRepository, httpClient, notificationService, new FakeNetworkStatusService(), _keywordFilter, new FakeFeedIconService(), new FakeItemImageService(), _contentStore);
    }

    /// <summary>
    /// Verifies the end-to-end flow: the retention cleanup deletes a read,
    /// expired item and records its dedup key; when the feed keeps serving the
    /// same article the next sync suppresses it instead of re-creating it as
    /// an unread entry, while a genuinely new article is still imported.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task E2E_RetentionCleanup_TombstoneSuppressesRedelivery()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_feedRepository);
        var xml = TestFeedXml.Rss(
        [
            ("Old Article", "https://example.com/old", "guid-old", DateTime.UtcNow.AddDays(-60), "Description"),
        ]);
        var service = CreateService(xml);
        await service.SyncFeedAsync(feedId);
        var stored = await _itemRepository.GetByFeedAsync(feedId);
        var old = Assert.Single(stored);
        await _itemRepository.UpdateAsync(new Item
        {
            Id = old.Id,
            FeedId = old.FeedId,
            Title = old.Title,
            Link = old.Link,
            GuidOrHash = old.GuidOrHash,
            PublishedAt = old.PublishedAt,
            IsRead = true,
            IsSavedForLater = false,
            ReadAt = DateTime.UtcNow.AddDays(-40),
        });

        var deleted = await _cleanupService.CleanupAsync();

        Assert.Equal(1, deleted);
        Assert.Empty(await _itemRepository.GetByFeedAsync(feedId));
        Assert.Equal(new HashSet<string> { "guid-old" }, await _itemRepository.GetTombstoneKeysAsync(feedId));
        _localNotificationService.ShownNotifications.Clear();

        // The feed re-delivers the deleted article plus a genuinely new one.
        var resyncXml = TestFeedXml.Rss(
        [
            ("Old Article", "https://example.com/old", "guid-old", DateTime.UtcNow.AddDays(-60), "Description"),
            ("Fresh Article", "https://example.com/fresh", "guid-fresh", DateTime.UtcNow, "Description"),
        ]);
        var result = await CreateService(resyncXml).SyncFeedAsync(feedId);

        Assert.Equal(FeedHealth.Ok, result.Status);
        Assert.Equal(1, result.NewItems);
        Assert.NotNull(result.Message);
        Assert.Contains(", 1 suppressed", result.Message);

        var unread = await _itemRepository.GetUnreadByDateAsync(0, 50);
        var listed = Assert.Single(unread);
        Assert.Equal("Fresh Article", listed.Title);

        var notification = Assert.Single(_localNotificationService.ShownNotifications);
        Assert.Equal("Fresh Article", notification.Body);

        // The tombstone survives because the key is still delivered.
        Assert.Equal(new HashSet<string> { "guid-old" }, await _itemRepository.GetTombstoneKeysAsync(feedId));
    }

    /// <summary>
    /// Verifies the end-to-end flow: a tombstone whose key the feed stops
    /// delivering is pruned on the next successful sync.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task E2E_RetentionCleanup_TombstonePrunedWhenFeedDropsKey()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_feedRepository);
        var xml = TestFeedXml.Rss(
        [
            ("Old Article", "https://example.com/old", "guid-old", DateTime.UtcNow.AddDays(-60), "Description"),
        ]);
        var service = CreateService(xml);
        await service.SyncFeedAsync(feedId);
        var stored = await _itemRepository.GetByFeedAsync(feedId);
        var old = Assert.Single(stored);
        await _itemRepository.UpdateAsync(new Item
        {
            Id = old.Id,
            FeedId = old.FeedId,
            Title = old.Title,
            Link = old.Link,
            GuidOrHash = old.GuidOrHash,
            PublishedAt = old.PublishedAt,
            IsRead = true,
            IsSavedForLater = false,
            ReadAt = DateTime.UtcNow.AddDays(-40),
        });
        await _cleanupService.CleanupAsync();
        Assert.Equal(new HashSet<string> { "guid-old" }, await _itemRepository.GetTombstoneKeysAsync(feedId));

        // The feed document rotated the deleted article out.
        var shrunkXml = TestFeedXml.Rss(
        [
            ("Fresh Article", "https://example.com/fresh", "guid-fresh", DateTime.UtcNow, "Description"),
        ]);
        var result = await CreateService(shrunkXml).SyncFeedAsync(feedId);

        Assert.Equal(FeedHealth.Ok, result.Status);
        Assert.Equal(1, result.NewItems);
        Assert.Empty(await _itemRepository.GetTombstoneKeysAsync(feedId));
    }
}
