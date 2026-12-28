// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Reporter.E2ETests;

/// <summary>
/// SQLite checks against the isolated <c>reporter.db</c> the app under test was
/// pointed at via <c>REPORTER_DB_PATH</c>. All assertion helpers are read-only;
/// the single write helper <see cref="MarkAllItemsReadAsync"/> exists for test
/// cleanup so a test that seeds many articles cannot push the articles needed
/// by later tests out of the virtualized unread list.
/// </summary>
public static class FeedDbAssertions
{
    /// <summary>
    /// Polls the <c>feeds</c> table until a row with the given URL exists or the
    /// timeout elapses. Polling absorbs the delay between the UI action and the
    /// asynchronous persistence inside the app.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="url">The feed URL to look for.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether a feed row with the URL exists.</returns>
    public static Task<bool> FeedExistsAsync(string databasePath, string url, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ExistsCoreAsync(
                path,
                "SELECT COUNT(*) FROM feeds WHERE url = $url",
                "$url",
                url));

    /// <summary>
    /// Polls the <c>categories</c> table until a row with the given name exists
    /// or the timeout elapses. Mirrors the polling structure of
    /// <see cref="FeedExistsAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="name">The category name to look for.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether a category row with the name exists.</returns>
    public static Task<bool> CategoryExistsAsync(string databasePath, string name, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ExistsCoreAsync(
                path,
                "SELECT COUNT(*) FROM categories WHERE name = $name",
                "$name",
                name));

    /// <summary>
    /// Polls the <c>items</c> table until a row with the given title exists or
    /// the timeout elapses. Mirrors the polling structure of
    /// <see cref="FeedExistsAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="title">The item title to look for.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether an item row with the title exists.</returns>
    public static Task<bool> ItemExistsAsync(string databasePath, string title, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ExistsCoreAsync(
                path,
                "SELECT COUNT(*) FROM items WHERE title = $title",
                "$title",
                title));

    /// <summary>
    /// Polls the <c>item_tombstones</c> table until at least one row exists or
    /// the timeout elapses. The key itself is not matched because tombstones
    /// may carry derived hash keys that the test cannot predict. Mirrors the
    /// polling structure of <see cref="FeedExistsAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether a tombstone row exists.</returns>
    public static Task<bool> ItemTombstonesExistAsync(string databasePath, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ExistsCoreTolerantAsync(
                path,
                "SELECT COUNT(*) FROM item_tombstones",
                "$unused",
                string.Empty));

    /// <summary>
    /// Polls the <c>feeds</c> table until the row with the given URL carries the
    /// expected <c>last_message_kind</c> or the timeout elapses. Mirrors the
    /// polling structure of <see cref="FeedExistsAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="url">The feed URL to look for.</param>
    /// <param name="kind">The expected message kind value.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether the feed row carries the expected message kind.</returns>
    public static Task<bool> FeedMessageKindIsAsync(string databasePath, string url, string kind, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            async path =>
            {
                try
                {
                    await using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly");
                    await connection.OpenAsync().ConfigureAwait(false);
                    await using var command = connection.CreateCommand();
                    command.CommandText = "SELECT COUNT(*) FROM feeds WHERE url = $url AND last_message_kind = $kind";
                    command.Parameters.AddWithValue("$url", url);
                    command.Parameters.AddWithValue("$kind", kind);
                    var count = (long)(await command.ExecuteScalarAsync().ConfigureAwait(false) ?? 0L);
                    return count > 0;
                }
                catch (SqliteException)
                {
                    return false;
                }
            });

    /// <summary>
    /// Polls the <c>sync_logs</c> table until a row whose message contains the
    /// given fragment exists or the timeout elapses. Mirrors the polling
    /// structure of <see cref="FeedExistsAsync"/>; <c>instr()</c> avoids LIKE
    /// wildcard escaping on arbitrary message fragments.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="fragment">The fragment expected inside a sync log message.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether a sync log row with the fragment exists.</returns>
    public static Task<bool> SyncLogMessageContainsAsync(string databasePath, string fragment, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ExistsCoreTolerantAsync(
                path,
                "SELECT COUNT(*) FROM sync_logs WHERE message IS NOT NULL AND instr(message, $fragment) > 0",
                "$fragment",
                fragment));

    /// <summary>
    /// Polls the <c>items</c> table until it is empty or the timeout elapses —
    /// used after the startup cleanup deleted expired rows while the app may
    /// still hold a write lock. Mirrors the polling structure of
    /// <see cref="FeedExistsAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether the items table is empty.</returns>
    public static Task<bool> ItemsAreEmptyAsync(string databasePath, TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            async path =>
            {
                try
                {
                    return await ItemCountAsync(path).ConfigureAwait(false) == 0;
                }
                catch (SqliteException)
                {
                    return false;
                }
            });

    /// <summary>
    /// Reads the current number of rows in the <c>items</c> table without
    /// polling — meant for assertions after another awaited observable (e.g.
    /// <see cref="SyncLogMessageContainsAsync"/>) proved the sync finished.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the item row count, or -1 when the database file does not exist.</returns>
    public static async Task<long> ItemCountAsync(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            return -1;
        }

        await using var connection = CreateReadOnlyConnection(databasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM items";
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is long count ? count : -1;
    }

    /// <summary>
    /// Polls the <c>keywords</c> table until a feed-scoped row for the feed with
    /// the given URL exists or the timeout elapses. The keyword is matched via a
    /// join on <c>feeds</c> so the assertion proves the keyword is attached to
    /// this feed and not just present anywhere. Mirrors the polling structure of
    /// <see cref="FeedExistsAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="feedUrl">The URL of the feed the keyword belongs to.</param>
    /// <param name="keywordText">The keyword text to look for.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether a feed-scoped keyword row exists.</returns>
    public static Task<bool> KeywordExistsForFeedAsync(
        string databasePath,
        string feedUrl,
        string keywordText,
        TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => FeedKeywordExistsCoreAsync(path, feedUrl, keywordText));

    // Runs the read-only keyword check with both the feed URL and the keyword
    // text as parameters — ExistsCoreAsync only covers single-parameter
    // queries, so the join needs its own core.
    private static async Task<bool> FeedKeywordExistsCoreAsync(
        string databasePath,
        string feedUrl,
        string keywordText)
    {
        if (!File.Exists(databasePath))
        {
            return false;
        }

        await using var connection = CreateReadOnlyConnection(databasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM keywords k " +
            "JOIN feeds f ON f.id = k.feed_id " +
            "WHERE f.url = $url AND k.keyword_text = $keyword";
        command.Parameters.AddWithValue("$url", feedUrl);
        command.Parameters.AddWithValue("$keyword", keywordText);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is long count && count > 0;
    }

    /// <summary>
    /// Polls the <c>items.tags</c> column of the row with the given title
    /// until it contains the tag fragment or the timeout elapses. Mirrors the
    /// polling structure of <see cref="FeedExistsAsync"/> with a two-parameter
    /// core like <see cref="KeywordExistsForFeedAsync"/>.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="title">The item title to look for.</param>
    /// <param name="tagFragment">The tag fragment expected inside the stored tag list.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether the item's tags column contains the fragment.</returns>
    public static Task<bool> ItemTagsContainAsync(
        string databasePath,
        string title,
        string tagFragment,
        TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ItemTagsContainCoreAsync(path, title, tagFragment));

    // Runs the read-only tag check with both the item title and the expected
    // tag fragment as parameters — ExistsCoreAsync only covers
    // single-parameter queries, so the two-column match needs its own core.
    // instr() avoids LIKE wildcard escaping on arbitrary tag text.
    private static async Task<bool> ItemTagsContainCoreAsync(
        string databasePath,
        string title,
        string tagFragment)
    {
        if (!File.Exists(databasePath))
        {
            return false;
        }

        await using var connection = CreateReadOnlyConnection(databasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM items " +
            "WHERE title = $title AND tags IS NOT NULL AND instr(tags, $tag) > 0";
        command.Parameters.AddWithValue("$title", title);
        command.Parameters.AddWithValue("$tag", tagFragment);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is long count && count > 0;
    }

    /// <summary>
    /// Polls until the item with the given title (looked up in
    /// <paramref name="databasePath"/>) has a non-empty <c>image_data</c> row in
    /// the separate <c>item_contents</c> table of
    /// <paramref name="contentDatabasePath"/>. The join across the two database
    /// files is resolved in code because they cannot be queried together.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="contentDatabasePath">The path of the temp <c>reporter-content.db</c>.</param>
    /// <param name="title">The item title to look for.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether a stored image row exists for the item.</returns>
    public static async Task<bool> ItemImageExistsAsync(
        string databasePath,
        string contentDatabasePath,
        string title,
        TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (true)
        {
            var itemId = await ReadItemIdAsync(databasePath, title).ConfigureAwait(false);
            if (itemId is not null &&
                await ImageRowExistsAsync(contentDatabasePath, itemId).ConfigureAwait(false))
            {
                return true;
            }

            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(500).ConfigureAwait(false);
        }
    }

    // Reads the raw id value of the item row with the given title. The value is
    // handed back to SQLite unchanged so the check works regardless of whether
    // the GUID column is stored as TEXT or BLOB.
    private static async Task<object?> ReadItemIdAsync(string databasePath, string title)
    {
        if (!File.Exists(databasePath))
        {
            return null;
        }

        await using var connection = CreateReadOnlyConnection(databasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM items WHERE title = $title";
        command.Parameters.AddWithValue("$title", title);
        return await command.ExecuteScalarAsync().ConfigureAwait(false);
    }

    // Checks the content database for a non-empty image_data row of the item.
    private static async Task<bool> ImageRowExistsAsync(string contentDatabasePath, object itemId)
    {
        if (!File.Exists(contentDatabasePath))
        {
            return false;
        }

        await using var connection = CreateReadOnlyConnection(contentDatabasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM item_contents " +
            "WHERE item_id = $itemId AND image_data IS NOT NULL AND LENGTH(image_data) > 0";
        command.Parameters.AddWithValue("$itemId", itemId);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is long count && count > 0;
    }

    // Polls the check until it reports the row or the timeout elapses; the
    // polling absorbs the delay between the UI action and the asynchronous
    // persistence inside the app.
    private static async Task<bool> PollUntilExistsAsync(
        string databasePath,
        TimeSpan? timeout,
        Func<string, Task<bool>> check)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (true)
        {
            if (await check(databasePath).ConfigureAwait(false))
            {
                return true;
            }

            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(500).ConfigureAwait(false);
        }
    }

    // Runs a read-only "does a row match" COUNT query with a single string
    // parameter against the app's database.
    private static async Task<bool> ExistsCoreAsync(
        string databasePath,
        string commandText,
        string parameterName,
        string value)
    {
        if (!File.Exists(databasePath))
        {
            return false;
        }

        await using var connection = CreateReadOnlyConnection(databasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        command.Parameters.AddWithValue(parameterName, value);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is long count && count > 0;
    }

    // Like ExistsCoreAsync, but a transient query failure (e.g. a table the
    // still-running schema migration has not created yet, or a busy database)
    // counts as "not yet" instead of breaking the poll.
    private static async Task<bool> ExistsCoreTolerantAsync(
        string databasePath,
        string commandText,
        string parameterName,
        string value)
    {
        try
        {
            return await ExistsCoreAsync(databasePath, commandText, parameterName, value).ConfigureAwait(false);
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    /// <summary>
    /// Polls the <c>items.is_read</c> flag of the row with the given title
    /// until it matches <paramref name="isRead"/> or the timeout elapses.
    /// Mirrors the polling structure of <see cref="ItemExistsAsync"/>; a
    /// missing row reports the flag as not matching.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="title">The item title to look for.</param>
    /// <param name="isRead">The expected read flag.</param>
    /// <param name="timeout">An optional timeout overriding the 15 s default.</param>
    /// <returns>Whether the item's read flag matches the expectation.</returns>
    public static Task<bool> ItemHasReadFlagAsync(
        string databasePath,
        string title,
        bool isRead,
        TimeSpan? timeout = null)
        => PollUntilExistsAsync(
            databasePath,
            timeout,
            path => ItemHasReadFlagCoreAsync(path, title, isRead));

    // Runs the read-only flag check — a separate core like
    // ItemTagsContainCoreAsync because the row may be absent entirely.
    private static async Task<bool> ItemHasReadFlagCoreAsync(string databasePath, string title, bool isRead)
    {
        if (!File.Exists(databasePath))
        {
            return false;
        }

        await using var connection = CreateReadOnlyConnection(databasePath);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT is_read FROM items WHERE title = $title";
        command.Parameters.AddWithValue("$title", title);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is long flag && (flag != 0) == isRead;
    }

    /// <summary>
    /// Writes the unread sort order into the singleton <c>settings</c> row so a
    /// test can pin the direction ("asc"/"desc") instead of depending on the
    /// default. The row always exists — it is seeded by the schema migrations.
    /// Retried briefly because the app may hold a write lock while a sync is
    /// still finishing.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="value">The sort order value ("asc" or "desc").</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task SetUnreadSortOrderAsync(string databasePath, string value)
        => ExecuteWriteWithRetryAsync(
            databasePath,
            "UPDATE settings SET unread_sort_order = $value",
            ("$value", value));

    /// <summary>
    /// Marks every item row as read. Tests that seed dozens of articles (the
    /// feed-detail paging fixtures) call this during cleanup: read items leave
    /// the unread list, so the accumulated articles cannot push the few
    /// articles asserted by the other E2E tests out of the virtualized list.
    /// Retried briefly because the app may hold a write lock while a sync is
    /// still finishing.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task MarkAllItemsReadAsync(string databasePath)
        => ExecuteWriteWithRetryAsync(databasePath, "UPDATE items SET is_read = 1 WHERE is_read = 0");

    /// <summary>
    /// Marks every item row as read and backdates <c>read_at</c> beyond the
    /// widest retention window so the startup cleanup of the next app launch
    /// deletes the rows — the retention rule keys off
    /// <c>ReadAt ?? PublishedAt</c>. Written in the same TEXT format EF Core
    /// uses for <see cref="DateTime"/> columns. Retried briefly because the
    /// app may hold a write lock while a sync is still finishing.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task MarkAllItemsExpiredReadAsync(string databasePath)
        => ExecuteWriteWithRetryAsync(
            databasePath,
            "UPDATE items SET is_read = 1, read_at = $readAt",
            ("$readAt", DateTime.UtcNow.AddDays(-400).ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture)));

    /// <summary>
    /// Deletes every feed row together with its items and their stored
    /// contents. Tests that add feeds call this during cleanup so the shared
    /// feed list stays short: an accumulating list pushes newly added cards
    /// out of the virtualized viewport where the scroll scan of the next
    /// tests cannot reach them. The <c>item_contents</c> rows of the removed
    /// items live in the separate <c>reporter-content.db</c> and are cleared
    /// as well, mirroring the delete cascade of the productive
    /// <c>FeedRepository.DeleteAsync</c>. Retried briefly because the app may
    /// hold a write lock while a sync is still finishing.
    /// </summary>
    /// <param name="databasePath">The path of the temp <c>reporter.db</c>.</param>
    /// <param name="contentDatabasePath">The path of the temp <c>reporter-content.db</c>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static async Task DeleteAllFeedsAsync(string databasePath, string contentDatabasePath)
    {
        // The items, tombstones and feed-scoped keywords are removed explicitly
        // instead of relying on the foreign-key cascade so the cleanup does not
        // depend on the connection's FK enforcement.
        await ExecuteWriteWithRetryAsync(
            databasePath,
            "DELETE FROM items; DELETE FROM item_tombstones; DELETE FROM keywords WHERE feed_id IS NOT NULL; DELETE FROM feeds");

        // All items were removed, so every stored content row is orphaned —
        // clearing the table matches the outcome of the productive cascade.
        await ExecuteWriteWithRetryAsync(
            contentDatabasePath,
            "DELETE FROM item_contents");
    }

    // Runs a single write statement against the app's database, retrying
    // briefly because the app may hold a write lock while a sync is still
    // finishing.
    private static Task ExecuteWriteWithRetryAsync(string databasePath, string commandText)
        => ExecuteWriteWithRetryAsync(databasePath, commandText, parameter: null);

    // Runs a single write statement with an optional bound parameter against
    // the app's database, retrying briefly because the app may hold a write
    // lock while a sync is still finishing.
    private static async Task ExecuteWriteWithRetryAsync(
        string databasePath,
        string commandText,
        (string Name, string Value)? parameter)
    {
        if (!File.Exists(databasePath))
        {
            return;
        }

        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                // Pooling is disabled for the same reason as the read-only
                // connection: the file must not stay open in the test host.
                await using var connection = new SqliteConnection(
                    $"Data Source={databasePath};Default Timeout=5;Pooling=False");
                await connection.OpenAsync().ConfigureAwait(false);
                await using var command = connection.CreateCommand();
                command.CommandText = commandText;
                if (parameter is { } p)
                {
                    command.Parameters.AddWithValue(p.Name, p.Value);
                }

                await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                return;
            }
            catch (SqliteException)
            {
                if (attempt == 4)
                {
                    // A permanently locked database file must not stay silent —
                    // the cleanup caller tolerates the failure.
                    throw;
                }

                await Task.Delay(500).ConfigureAwait(false);
            }
        }
    }

    // Pooling is disabled on purpose: a pooled connection keeps the
    // database file open inside the test host after Dispose, which blocks
    // the temp-directory cleanup in the teardown paths.
    private static SqliteConnection CreateReadOnlyConnection(string databasePath)
        => new($"Data Source={databasePath};Mode=ReadOnly;Default Timeout=5;Pooling=False");
}
