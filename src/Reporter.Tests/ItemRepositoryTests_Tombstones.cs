// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Reporter.Core.Models;
using Reporter.Data.Repositories;
using Entities = Reporter.Data.Entities;

namespace Reporter.Tests;

/// <summary>
/// Contains tests for the tombstone members of the <see cref="ItemRepository"/> class:
/// the automatic recording of <c>GuidOrHash</c> keys in <c>item_tombstones</c> by
/// <see cref="ItemRepository.DeleteExpiredAsync(DateTime, CancellationToken)"/> and
/// <see cref="ItemRepository.DeleteRangeAsync(IReadOnlyList{Guid}, CancellationToken)"/>,
/// <see cref="ItemRepository.GetTombstoneKeysAsync(Guid, CancellationToken)"/> and
/// <see cref="ItemRepository.PruneTombstonesAsync(Guid, IReadOnlySet{string}, CancellationToken)"/>.
/// </summary>
public class ItemRepositoryTests_Tombstones : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly TestContentDbContextFactory _contentFactory;
    private readonly ItemContentRepository _contentStore;
    private readonly ItemRepository _repository;

    /// <summary>
    /// Initializes a new instance of the <see cref="ItemRepositoryTests_Tombstones"/> class.
    /// </summary>
    public ItemRepositoryTests_Tombstones()
    {
        _factory = new TestDbContextFactory();
        _contentFactory = new TestContentDbContextFactory();
        _contentStore = new ItemContentRepository(_contentFactory);
        _repository = new ItemRepository(_factory, _contentStore);
    }

    /// <summary>
    /// Disposes the test factories.
    /// </summary>
    public void Dispose()
    {
        _factory.Dispose();
        _contentFactory.Dispose();
    }

    /// <summary>
    /// Verifies that DeleteExpiredAsync records a tombstone for every deleted item.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteExpiredAsync_RecordsTombstone()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_factory);
        var expired = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "Expired",
            GuidOrHash = "expired",
            IsRead = true,
            IsSavedForLater = false,
            PublishedAt = DateTime.UtcNow.AddDays(-60),
            ReadAt = DateTime.UtcNow.AddDays(-40),
        };
        var kept = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "Kept",
            GuidOrHash = "kept",
            IsRead = true,
            IsSavedForLater = true,
            PublishedAt = DateTime.UtcNow.AddDays(-60),
        };
        await _repository.AddAsync(expired);
        await _repository.AddAsync(kept);

        var deleted = await _repository.DeleteExpiredAsync(DateTime.UtcNow.AddDays(-30));

        Assert.Equal(1, deleted);
        var tombstones = await _repository.GetTombstoneKeysAsync(feedId);
        Assert.Equal(new HashSet<string> { "expired" }, tombstones);
    }

    /// <summary>
    /// Verifies that DeleteRangeAsync records a tombstone for every deleted item.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteRangeAsync_RecordsTombstone()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_factory);
        var first = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "First",
            GuidOrHash = "first",
            IsRead = true,
            IsSavedForLater = false,
        };
        var second = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "Second",
            GuidOrHash = "second",
            IsRead = true,
            IsSavedForLater = false,
        };
        var kept = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "Kept",
            GuidOrHash = "kept",
            IsRead = true,
            IsSavedForLater = false,
        };
        await _repository.AddAsync(first);
        await _repository.AddAsync(second);
        await _repository.AddAsync(kept);

        var deleted = await _repository.DeleteRangeAsync(new List<Guid> { first.Id, second.Id });

        Assert.Equal(2, deleted);
        var tombstones = await _repository.GetTombstoneKeysAsync(feedId);
        Assert.Equal(new HashSet<string> { "first", "second" }, tombstones);
    }

    /// <summary>
    /// Verifies that the manual DeleteAsync path does not record a tombstone.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteAsync_DoesNotRecordTombstone()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_factory);
        var item = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "Manual",
            GuidOrHash = "manual",
            IsRead = false,
            IsSavedForLater = false,
        };
        await _repository.AddAsync(item);

        await _repository.DeleteAsync(item.Id);

        Assert.Null(await _repository.GetByIdAsync(item.Id));
        Assert.Empty(await _repository.GetTombstoneKeysAsync(feedId));
    }

    /// <summary>
    /// Verifies that recording the same key twice does not violate the unique
    /// (feed_id, guid_or_hash) index and keeps a single tombstone row.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteRangeAsync_SameKeyTwice_KeepsSingleTombstone()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_factory);
        var first = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "First",
            GuidOrHash = "dup",
            IsRead = true,
            IsSavedForLater = false,
        };
        await _repository.AddAsync(first);
        await _repository.DeleteRangeAsync(new List<Guid> { first.Id });

        // The feed re-delivers the article; a second deletion of a reimported
        // row with the same key must not trip the unique tombstone index.
        var reimported = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedId,
            Title = "Reimported",
            GuidOrHash = "dup",
            IsRead = true,
            IsSavedForLater = false,
        };
        await _repository.AddAsync(reimported);
        var deleted = await _repository.DeleteRangeAsync(new List<Guid> { reimported.Id });

        Assert.Equal(1, deleted);
        var tombstones = await _repository.GetTombstoneKeysAsync(feedId);
        Assert.Equal(new HashSet<string> { "dup" }, tombstones);
    }

    /// <summary>
    /// Verifies that GetTombstoneKeysAsync scopes the keys to the given feed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetTombstoneKeysAsync_ReturnsOnlyFeedScopedKeys()
    {
        var feedA = await TestDataSeeder.SeedFeedAsync(_factory, "https://a.example.com/feed");
        var feedB = await TestDataSeeder.SeedFeedAsync(_factory, "https://b.example.com/feed");
        var itemA = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedA,
            Title = "A",
            GuidOrHash = "key-a",
            IsRead = true,
            IsSavedForLater = false,
        };
        var itemB = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedB,
            Title = "B",
            GuidOrHash = "key-b",
            IsRead = true,
            IsSavedForLater = false,
        };
        await _repository.AddAsync(itemA);
        await _repository.AddAsync(itemB);
        await _repository.DeleteRangeAsync(new List<Guid> { itemA.Id, itemB.Id });

        var tombstonesA = await _repository.GetTombstoneKeysAsync(feedA);
        var tombstonesB = await _repository.GetTombstoneKeysAsync(feedB);

        Assert.Equal(new HashSet<string> { "key-a" }, tombstonesA);
        Assert.Equal(new HashSet<string> { "key-b" }, tombstonesB);
    }

    /// <summary>
    /// Verifies that PruneTombstonesAsync removes only the tombstones whose keys
    /// are no longer delivered by the feed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PruneTombstonesAsync_RemovesOnlyUndeliveredKeys()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_factory);
        var items = new List<Item>
        {
            new Item
            {
                Id = Guid.NewGuid(),
                FeedId = feedId,
                Title = "StillDelivered",
                GuidOrHash = "delivered",
                IsRead = true,
                IsSavedForLater = false,
            },
            new Item
            {
                Id = Guid.NewGuid(),
                FeedId = feedId,
                Title = "Dropped",
                GuidOrHash = "dropped",
                IsRead = true,
                IsSavedForLater = false,
            },
        };
        await _repository.AddRangeAsync(items);
        await _repository.DeleteRangeAsync(items.Select(i => i.Id).ToList());

        var pruned = await _repository.PruneTombstonesAsync(
            feedId,
            new HashSet<string>(StringComparer.Ordinal) { "delivered" });

        Assert.Equal(1, pruned);
        Assert.Equal(new HashSet<string> { "delivered" }, await _repository.GetTombstoneKeysAsync(feedId));
    }

    /// <summary>
    /// Verifies that PruneTombstonesAsync does not touch tombstones of other feeds.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PruneTombstonesAsync_KeepsOtherFeedTombstones()
    {
        var feedA = await TestDataSeeder.SeedFeedAsync(_factory, "https://a.example.com/feed");
        var feedB = await TestDataSeeder.SeedFeedAsync(_factory, "https://b.example.com/feed");
        var itemA = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedA,
            Title = "A",
            GuidOrHash = "shared-key",
            IsRead = true,
            IsSavedForLater = false,
        };
        var itemB = new Item
        {
            Id = Guid.NewGuid(),
            FeedId = feedB,
            Title = "B",
            GuidOrHash = "shared-key",
            IsRead = true,
            IsSavedForLater = false,
        };
        await _repository.AddAsync(itemA);
        await _repository.AddAsync(itemB);
        await _repository.DeleteRangeAsync(new List<Guid> { itemA.Id, itemB.Id });

        // Feed A no longer delivers the key; feed B still does not matter here.
        var pruned = await _repository.PruneTombstonesAsync(
            feedA,
            new HashSet<string>(StringComparer.Ordinal));

        Assert.Equal(1, pruned);
        Assert.Empty(await _repository.GetTombstoneKeysAsync(feedA));
        Assert.Equal(new HashSet<string> { "shared-key" }, await _repository.GetTombstoneKeysAsync(feedB));
    }

    /// <summary>
    /// Verifies that GetTombstoneKeysAsync returns an empty set for a feed
    /// without tombstones.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetTombstoneKeysAsync_NoTombstones_ReturnsEmpty()
    {
        var feedId = await TestDataSeeder.SeedFeedAsync(_factory);

        var tombstones = await _repository.GetTombstoneKeysAsync(feedId);

        Assert.Empty(tombstones);
    }
}
