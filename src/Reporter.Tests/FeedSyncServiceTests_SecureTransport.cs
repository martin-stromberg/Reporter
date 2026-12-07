// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Net;
using Reporter.Core.Models;
using Reporter.Core.Services;
using Reporter.Data.Repositories;

namespace Reporter.Tests;

/// <summary>
/// Contains secure transport end-to-end tests for the <see cref="FeedSyncService"/> class.
/// </summary>
public class FeedSyncServiceTests_SecureTransport : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly FakeItemContentStore _contentStore;
    private readonly FeedRepository _feedRepository;
    private readonly ItemRepository _itemRepository;
    private readonly SyncLogRepository _syncLogRepository;
    private readonly KeywordFilter _keywordFilter;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedSyncServiceTests_SecureTransport"/> class.
    /// </summary>
    public FeedSyncServiceTests_SecureTransport()
    {
        _factory = new TestDbContextFactory();
        _contentStore = new FakeItemContentStore();
        _feedRepository = new FeedRepository(_factory, _contentStore);
        _itemRepository = new ItemRepository(_factory, _contentStore);
        _syncLogRepository = new SyncLogRepository(_factory);
        var keywordRepository = new KeywordRepository(_factory);
        _keywordFilter = new KeywordFilter(keywordRepository, new KeywordMatcher());
    }

    /// <summary>
    /// Disposes the test factory.
    /// </summary>
    public void Dispose()
    {
        _factory.Dispose();
    }

    /// <summary>
    /// Verifies that a refused HTTPS downgrade surfaces as a persistent, redacted feed health error
    /// and leaves already stored articles untouched.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SyncFeedAsync_DowngradeRedirect_SetsErrorHttpsDowngradeBlocked()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_feedRepository, "https://user:secret@example.com/feed?token=abc");
        var itemId = Guid.NewGuid();
        await _itemRepository.AddAsync(new Item
        {
            Id = itemId,
            FeedId = feedId,
            Title = "Existing article",
            GuidOrHash = "guid-existing",
            IsRead = false,
            IsSavedForLater = false,
        });
        var service = CreateService();

        var result = await service.SyncFeedAsync(feedId);

        Assert.Equal(FeedHealth.Error, result.Status);
        var feed = await _feedRepository.GetByIdAsync(feedId);
        Assert.Equal(FeedHealth.Error, feed?.HealthStatus);
        Assert.Equal(FeedSyncErrorKind.HttpsDowngradeBlocked, feed?.LastMessageKind);
        Assert.NotNull(feed?.LastMessage);
        Assert.DoesNotContain("secret", feed!.LastMessage);
        Assert.DoesNotContain("token", feed.LastMessage);
        Assert.DoesNotContain("/feed", feed.LastMessage);
        Assert.NotNull(await _itemRepository.GetByIdAsync(itemId));
    }

    private FeedSyncService CreateService()
    {
        var handler = new FakeHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Found);
            response.Headers.Location = new Uri("http://user:secret@example.com/feed?token=abc");
            return response;
        });
        var httpClient = new HttpClient(new FeedTransportHandler(handler));
        return new FeedSyncService(
            _feedRepository,
            _itemRepository,
            _syncLogRepository,
            httpClient,
            new FakeNotificationService(),
            new FakeNetworkStatusService(),
            _keywordFilter,
            new FakeFeedIconService(),
            new FakeItemImageService(),
            _contentStore);
    }
}
