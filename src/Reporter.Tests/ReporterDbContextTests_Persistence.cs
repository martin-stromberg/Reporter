// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Reporter.Core.Services;
using Reporter.Data;
using Reporter.Data.Entities;

namespace Reporter.Tests;

/// <summary>
/// Contains persistence and query tests for the <see cref="ReporterDbContext"/> class.
/// </summary>
public class ReporterDbContextTests_Persistence
{
    /// <summary>
    /// Verifies that SaveChanges persists a feed together with its category.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SaveChangesAsync_PersistsFeedWithCategory()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var category = new Category { Name = "News" };
        context.Categories.Add(category);

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
            CategoryId = category.Id,
        };
        context.Feeds.Add(feed);
        await context.SaveChangesAsync();

        var savedFeed = await context.Feeds
            .AsNoTracking()
            .FirstAsync(f => f.Id == feed.Id);

        Assert.Equal("https://example.com/feed", savedFeed.Url);
        Assert.Equal("Example Feed", savedFeed.Title);
        Assert.Equal(category.Id, savedFeed.CategoryId);
    }

    /// <summary>
    /// Verifies that Include loads an item together with its feed and category.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Items_WithInclude_ReturnsFeedAndCategory()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var category = new Category { Name = "News" };
        context.Categories.Add(category);

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
            CategoryId = category.Id,
        };
        context.Feeds.Add(feed);
        await context.SaveChangesAsync();

        var item = new Item
        {
            FeedId = feed.Id,
            Title = "Sample Item",
            Link = "https://example.com/item",
            GuidOrHash = "abc123",
        };
        context.Items.Add(item);
        await context.SaveChangesAsync();

        var savedItem = await context.Items
            .AsNoTracking()
            .Include(i => i.Feed)
            .ThenInclude(f => f.Category)
            .FirstAsync();

        Assert.Equal("Sample Item", savedItem.Title);
        Assert.NotNull(savedItem.Feed);
        Assert.Equal("Example Feed", savedItem.Feed.Title);
        Assert.NotNull(savedItem.Feed.Category);
        Assert.Equal("News", savedItem.Feed.Category.Name);
    }

    /// <summary>
    /// Verifies that the debug collection switch on the singleton settings record
    /// survives a persist roundtrip.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Settings_DebugCollectionEnabled_PersistRoundtrip()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var settings = await context.Settings.FirstAsync();
        Assert.False(settings.DebugCollectionEnabled);

        settings.DebugCollectionEnabled = true;
        await context.SaveChangesAsync();

        var reloaded = await context.Settings.AsNoTracking().FirstAsync();
        Assert.True(reloaded.DebugCollectionEnabled);
    }

    /// <summary>
    /// Verifies that a debug log entry survives a persist roundtrip with all fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DebugLogEntry_PersistRoundtrip()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var timestamp = new DateTime(2026, 9, 14, 10, 0, 0, DateTimeKind.Utc);
        var entry = new DebugLogEntry
        {
            Id = Guid.NewGuid(),
            Timestamp = timestamp,
            Level = "Error",
            Category = "Exception",
            Message = "unhandled exception",
            Details = "stacktrace",
        };
        context.DebugLogEntries.Add(entry);
        await context.SaveChangesAsync();

        var reloaded = await context.DebugLogEntries.AsNoTracking().FirstAsync();

        Assert.Equal(entry.Id, reloaded.Id);
        Assert.Equal(timestamp, reloaded.Timestamp);
        Assert.Equal("Error", reloaded.Level);
        Assert.Equal("Exception", reloaded.Category);
        Assert.Equal("unhandled exception", reloaded.Message);
        Assert.Equal("stacktrace", reloaded.Details);
    }

    /// <summary>
    /// Verifies that the last sync message columns of a feed survive a persist
    /// roundtrip.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Feed_PersistRoundtrip_LastMessage()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
            LastMessageKind = FeedSyncErrorKind.Network,
            LastMessage = "Synchronization failed: No connection",
        };
        context.Feeds.Add(feed);
        await context.SaveChangesAsync();

        var reloaded = await context.Feeds.AsNoTracking().FirstAsync(f => f.Id == feed.Id);

        Assert.Equal(FeedSyncErrorKind.Network, reloaded.LastMessageKind);
        Assert.Equal("Synchronization failed: No connection", reloaded.LastMessage);
    }

    /// <summary>
    /// Verifies that the tags value of an item survives a persist roundtrip
    /// on entity level.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Item_PersistRoundtrip_Tags()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
        };
        context.Feeds.Add(feed);
        await context.SaveChangesAsync();

        var item = new Item
        {
            FeedId = feed.Id,
            Title = "Tagged Item",
            GuidOrHash = "abc123",
            Tags = "SWB, Stadtbahnen",
        };
        context.Items.Add(item);
        await context.SaveChangesAsync();

        var reloaded = await context.Items.AsNoTracking().FirstAsync(i => i.Id == item.Id);

        Assert.Equal("SWB, Stadtbahnen", reloaded.Tags);
    }

    /// <summary>
    /// Verifies that an item tombstone survives a persist roundtrip with all fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ItemTombstone_PersistRoundtrip()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
        };
        context.Feeds.Add(feed);
        await context.SaveChangesAsync();

        var deletedAt = new DateTime(2026, 12, 1, 8, 30, 0, DateTimeKind.Utc);
        var tombstone = new ItemTombstone
        {
            Id = Guid.NewGuid(),
            FeedId = feed.Id,
            GuidOrHash = "guid:abc123",
            DeletedAt = deletedAt,
        };
        context.ItemTombstones.Add(tombstone);
        await context.SaveChangesAsync();

        var reloaded = await context.ItemTombstones.AsNoTracking().FirstAsync(t => t.Id == tombstone.Id);

        Assert.Equal(feed.Id, reloaded.FeedId);
        Assert.Equal("guid:abc123", reloaded.GuidOrHash);
        Assert.Equal(deletedAt, reloaded.DeletedAt);
    }

    /// <summary>
    /// Verifies that the unique (feed_id, guid_or_hash) index rejects a second
    /// tombstone with the same key while a different feed may keep the same key.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ItemTombstone_UniqueIndex_RejectsDuplicateKey()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
        };
        var otherFeed = new Feed
        {
            Url = "https://example.com/other",
            Title = "Other Feed",
        };
        context.Feeds.AddRange(feed, otherFeed);
        context.ItemTombstones.Add(new ItemTombstone
        {
            Id = Guid.NewGuid(),
            FeedId = feed.Id,
            GuidOrHash = "dup",
            DeletedAt = DateTime.UtcNow,
        });
        context.ItemTombstones.Add(new ItemTombstone
        {
            Id = Guid.NewGuid(),
            FeedId = otherFeed.Id,
            GuidOrHash = "dup",
            DeletedAt = DateTime.UtcNow,
        });
        await context.SaveChangesAsync();

        context.ItemTombstones.Add(new ItemTombstone
        {
            Id = Guid.NewGuid(),
            FeedId = feed.Id,
            GuidOrHash = "dup",
            DeletedAt = DateTime.UtcNow,
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    /// <summary>
    /// Verifies that deleting a feed removes its tombstones via the foreign key
    /// cascade.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ItemTombstone_FeedDelete_Cascades()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var pragmas = new SqliteCommand("PRAGMA foreign_keys = ON", connection);
        await pragmas.ExecuteNonQueryAsync();

        var options = new DbContextOptionsBuilder<ReporterDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ReporterDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var feed = new Feed
        {
            Url = "https://example.com/feed",
            Title = "Example Feed",
        };
        context.Feeds.Add(feed);
        context.ItemTombstones.Add(new ItemTombstone
        {
            Id = Guid.NewGuid(),
            FeedId = feed.Id,
            GuidOrHash = "cascade",
            DeletedAt = DateTime.UtcNow,
        });
        await context.SaveChangesAsync();

        await context.Feeds.Where(f => f.Id == feed.Id).ExecuteDeleteAsync();

        Assert.Equal(0, await context.ItemTombstones.CountAsync());
    }
}
