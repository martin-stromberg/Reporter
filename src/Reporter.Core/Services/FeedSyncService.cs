// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.ServiceModel.Syndication;
using System.Text;
using System.Xml;
using Reporter.Core.Interfaces;
using Reporter.Core.Models;
using Reporter.Core.Resources.Strings;

namespace Reporter.Core.Services;

/// <summary>
/// Synchronizes RSS/Atom feeds, stores new items and updates feed health.
/// </summary>
public class FeedSyncService : IFeedSyncService
{
    private readonly IFeedRepository _feedRepository;
    private readonly IItemRepository _itemRepository;
    private readonly ISyncLogRepository _syncLogRepository;
    private readonly HttpClient _httpClient;
    private readonly INotificationService _notificationService;
    private readonly INetworkStatusService _networkStatusService;
    private readonly IKeywordFilter _keywordFilter;
    private readonly IFeedIconService _feedIconService;
    private readonly IItemImageService _imageService;
    private readonly IItemContentStore _contentStore;
    private readonly IDebugLogService? _debugLogService;
    private readonly SemaphoreSlim _syncAllLock = new(1, 1);
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _feedSyncLocks = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="FeedSyncService"/> class.
    /// </summary>
    /// <param name="feedRepository">The feed repository.</param>
    /// <param name="itemRepository">The item repository.</param>
    /// <param name="syncLogRepository">The sync log repository.</param>
    /// <param name="httpClient">The HTTP client used to retrieve feeds.</param>
    /// <param name="notificationService">The notification service invoked for newly stored items.</param>
    /// <param name="networkStatusService">The network connectivity status service.</param>
    /// <param name="keywordFilter">The keyword filter used to discard matching items before storing.</param>
    /// <param name="feedIconService">The service used to backfill the favicon of feeds that have none.</param>
    /// <param name="imageService">The service used to resolve and download article images.</param>
    /// <param name="contentStore">The store used to backfill missing item contents.</param>
    /// <param name="debugLogService">The optional session debug log service used to record sync failures.</param>
    public FeedSyncService(
        IFeedRepository feedRepository,
        IItemRepository itemRepository,
        ISyncLogRepository syncLogRepository,
        HttpClient httpClient,
        INotificationService notificationService,
        INetworkStatusService networkStatusService,
        IKeywordFilter keywordFilter,
        IFeedIconService feedIconService,
        IItemImageService imageService,
        IItemContentStore contentStore,
        IDebugLogService? debugLogService = null)
    {
        _feedRepository = feedRepository;
        _itemRepository = itemRepository;
        _syncLogRepository = syncLogRepository;
        _httpClient = httpClient;
        _notificationService = notificationService;
        _networkStatusService = networkStatusService;
        _keywordFilter = keywordFilter;
        _feedIconService = feedIconService;
        _imageService = imageService;
        _contentStore = contentStore;
        _debugLogService = debugLogService;
    }

    /// <inheritdoc />
    public async Task<SyncResult> SyncFeedAsync(Guid feedId, CancellationToken cancellationToken = default)
    {
        if (!_networkStatusService.IsOnline)
        {
            return new SyncResult(FeedHealth.Error, 0, AppResources.OfflineHint);
        }

        // Ein manueller Einzelabruf kann parallel zu einem laufenden
        // SyncAllAsync denselben Feed synchronisieren; beide Laeufe wuerden
        // denselben Feed-Snapshot lesen, identische neue Items einspielen
        // (Unique-Index-Verletzung) und den Health-/Meldungszustand per
        // Last-Writer-Wins mit veralteten Werten ueberschreiben. Der Lock
        // serialisiert nur die Syncs desselben Feeds — SyncAllAsync haelt
        // ihn pro Feed nur fuer die Dauer des eigenen Durchlaufs.
        var feedLock = _feedSyncLocks.GetOrAdd(feedId, static _ => new SemaphoreSlim(1, 1));
        await feedLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var log = new SyncLog
            {
                Id = Guid.NewGuid(),
                FeedId = feedId,
                StartedAt = DateTime.UtcNow,
                Status = FeedHealth.Ok,
            };
            await _syncLogRepository.AddAsync(log);

            var feed = await _feedRepository.GetByIdAsync(feedId);
            if (feed is null)
            {
                const string Message = "Feed not found.";
                await UpdateLogAsync(log, FeedHealth.Error, Message).ConfigureAwait(false);
                return new SyncResult(FeedHealth.Error, 0, Message);
            }

            try
            {
                return await RunSyncAsync(feed, log, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var message = $"Synchronization failed: {ex.Message}";
                var errorKind = FeedSyncErrorKind.Classify(ex, feed.Url);
                await UpdateFeedHealthAsync(feed, FeedHealth.Error, new FeedHealthUpdate(MessageKind: errorKind, Message: message)).ConfigureAwait(false);
                await UpdateLogAsync(log, FeedHealth.Error, message).ConfigureAwait(false);
                _ = _debugLogService?.LogAsync(
                    DebugLogCategory.Sync,
                    $"Synchronization failed for feed '{feed.Title}'",
                    ex.ToString(),
                    DebugLogLevel.Error);
                return new SyncResult(FeedHealth.Error, 0, message);
            }
        }
        finally
        {
            feedLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<SyncResult> SyncAllAsync(CancellationToken cancellationToken = default)
    {
        // Parallele Gesamt-Syncs (z. B. Start-Abruf gleichzeitig mit einem
        // OS-Hintergrundabruf) wuerden dieselben neuen Artikel doppelt
        // einspielen und doppelt benachrichtigen.
        await _syncAllLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_networkStatusService.IsOnline)
            {
                return new SyncResult(FeedHealth.Error, 0, AppResources.OfflineHint);
            }

            var feeds = await _feedRepository.GetAllAsync().ConfigureAwait(false);
            if (feeds.Count == 0)
            {
                return new SyncResult(FeedHealth.Ok, 0, "No feeds configured.");
            }

            var totalNew = 0;
            var hasError = false;
            var hasWarning = false;
            var messages = new List<string>();

            foreach (var feed in feeds)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = await SyncFeedAsync(feed.Id, cancellationToken).ConfigureAwait(false);
                totalNew += result.NewItems;
                hasError = hasError || result.Status == FeedHealth.Error;
                hasWarning = hasWarning || result.Status == FeedHealth.Warning;

                if (!string.IsNullOrEmpty(result.Message))
                {
                    messages.Add($"{feed.Title}: {result.Message}");
                }
            }

            var status = hasError ? FeedHealth.Error : hasWarning ? FeedHealth.Warning : FeedHealth.Ok;
            var combinedMessage = messages.Count > 0 ? string.Join("; ", messages) : null;
            return new SyncResult(status, totalNew, combinedMessage);
        }
        finally
        {
            _syncAllLock.Release();
        }
    }

    private async Task<SyncResult> RunSyncAsync(Feed feed, SyncLog log, CancellationToken cancellationToken)
    {
        var existingItems = await _itemRepository.GetByFeedAsync(feed.Id).ConfigureAwait(false);
        var tombstoneKeys = await _itemRepository.GetTombstoneKeysAsync(feed.Id, cancellationToken).ConfigureAwait(false);
        var existingCount = existingItems.Count;
        var lastPublishedAt = existingItems
            .Where(i => i.PublishedAt.HasValue)
            .Select(i => i.PublishedAt!.Value)
            .DefaultIfEmpty()
            .Max();

        await using var stream = await _httpClient.GetStreamAsync(feed.Url, cancellationToken).ConfigureAwait(false);
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore };
        using var reader = XmlReader.Create(stream, settings);
        using var feedReader = PrepareFeedReader(reader);
        var syndicationFeed = await Task.Run(() => SyndicationFeed.Load(feedReader), cancellationToken).ConfigureAwait(false);

        var feedItems = syndicationFeed.Items.ToList();

        var keywordTexts = await _keywordFilter.GetKeywordTextsAsync(feed.Id).ConfigureAwait(false);
        var imageItemIds = await _contentStore
            .GetImageIdsAsync(existingItems.Select(i => i.Id).ToList(), cancellationToken)
            .ConfigureAwait(false);
        var collected = CollectNewItems(
            new CollectContext(feed, feedItems, existingItems, tombstoneKeys, keywordTexts, imageItemIds),
            cancellationToken);

        var failedImageDownloads = await DownloadImagesAsync(
            collected.ImageCandidates,
            collected.NewItems.ToDictionary(i => i.Id),
            collected.ContentBackfill,
            cancellationToken).ConfigureAwait(false);
        if (failedImageDownloads > 0)
        {
            _ = _debugLogService?.LogAsync(
                DebugLogCategory.Sync,
                $"Image download failed for {failedImageDownloads} item(s) of feed '{feed.Title}'",
                level: DebugLogLevel.Warning);
        }

        var newItems = collected.NewItems.Count;
        if (newItems > 0)
        {
            await _itemRepository.AddRangeAsync(collected.NewItems).ConfigureAwait(false);
        }

        if (collected.ContentBackfill.Count > 0)
        {
            await _contentStore.SetRangeAsync(collected.ContentBackfill).ConfigureAwait(false);
        }

        if (collected.TagBackfill.Count > 0)
        {
            await _itemRepository.UpdateTagsAsync(collected.TagBackfill).ConfigureAwait(false);
        }

        // Tombstones eines Schluessels, den das aktuelle Feed-Dokument nicht
        // mehr ausliefert, werden hier verworfen — der Merksatz bleibt auf
        // die weiter gelieferten Kandidaten beschraenkt.
        if (tombstoneKeys.Count > 0)
        {
            await _itemRepository.PruneTombstonesAsync(feed.Id, collected.DeliveredKeys, cancellationToken).ConfigureAwait(false);
        }

        var decision = DetermineHealth(newItems, feedItems.Count, existingCount, lastPublishedAt);
        var filteredSuffix = collected.FilteredCount > 0 ? $", {collected.FilteredCount} filtered" : string.Empty;
        var suppressedSuffix = collected.SuppressedCount > 0 ? $", {collected.SuppressedCount} suppressed" : string.Empty;
        var message = decision.Status == FeedHealth.Warning
            ? $"Synchronized {feedItems.Count} items, {newItems} new{filteredSuffix}{suppressedSuffix}. Health warning triggered."
            : $"Synchronized {feedItems.Count} items, {newItems} new{filteredSuffix}{suppressedSuffix}.";

        var resolvedTitle = ResolveFeedTitle(feed, syndicationFeed);

        // Feeds stored before favicon discovery existed (or added while offline)
        // get their icon backfilled on the first successful sync; the lookup is
        // strictly isolated inside the icon service.
        var faviconUrl = feed.FaviconUrl ?? await TryFindFaviconUrlAsync(feed.Url, syndicationFeed, cancellationToken).ConfigureAwait(false);

        await UpdateFeedHealthAsync(
            feed,
            decision.Status,
            new FeedHealthUpdate(resolvedTitle, faviconUrl, MessageKind: decision.Kind, Message: decision.Message)).ConfigureAwait(false);
        await UpdateLogAsync(log, decision.Status, message).ConfigureAwait(false);

        if (collected.NewItems.Count > 0)
        {
            try
            {
                await _notificationService.NotifyNewItemsAsync(feed, collected.NewItems, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Ein Fehler im Benachrichtigungspfad darf das Sync-Ergebnis nicht verfaelschen.
                Debug.WriteLine($"FeedSyncService notification failed: {ex}");
                _ = _debugLogService?.LogAsync(
                    DebugLogCategory.Sync,
                    $"Notification failed for feed '{feed.Title}'",
                    ex.ToString(),
                    DebugLogLevel.Warning);
            }
        }

        return new SyncResult(decision.Status, newItems, message);
    }

    private CollectResult CollectNewItems(CollectContext context, CancellationToken cancellationToken)
    {
        var newItemEntities = new List<Item>();
        var contentBackfill = new List<ItemContentEntry>();
        var tagBackfill = new Dictionary<Guid, IReadOnlyList<string>>();
        var imageCandidates = new List<(Guid ItemId, string ImageUrl)>();
        var filteredCount = 0;
        var suppressedCount = 0;
        var existingKeys = new HashSet<string>(
            context.ExistingItems.Select(i => i.GuidOrHash),
            StringComparer.Ordinal);
        var knownKeys = new HashSet<string>(existingKeys, StringComparer.Ordinal);
        knownKeys.UnionWith(context.TombstoneKeys);
        var deliveredKeys = new HashSet<string>(StringComparer.Ordinal);

        // Items ohne gespeicherten Inhalt (z. B. nach einem Restore ohne
        // Content-Datenbank) erhalten den frisch gelesenen Inhalt nachgeladen;
        // die Keyword-Filterung entfaellt, weil das Item den Filter beim
        // urspruenglichen Speichern bereits passiert hat.
        var backfillCandidates = context.ExistingItems
            .Where(i => i.ContentHtml is null)
            .GroupBy(i => i.GuidOrHash, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.Ordinal);

        // Bestandsitems ohne gespeichertes Bild werden Bildkandidaten — das ist
        // zugleich der implizite Retry fehlgeschlagener Downloads: ohne
        // gespeichertes Bild bleibt das Item Kandidat beim naechsten Sync.
        var imageBackfillCandidates = context.ExistingItems
            .Where(i => !context.ImageItemIds.Contains(i.Id))
            .GroupBy(i => i.GuidOrHash, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.Ordinal);

        // Bestandsitems ohne gespeicherte Tags (alle Artikel, die vor dem
        // Tag-Support gespeichert wurden) erhalten die Feed-Schlagworte
        // nachgezogen — nur fehlende Werte, geaenderte Tags werden nie
        // ueberschrieben.
        var tagBackfillCandidates = context.ExistingItems
            .Where(i => i.Tags.Count == 0)
            .GroupBy(i => i.GuidOrHash, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.Ordinal);

        foreach (var feedItem in context.FeedItems)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var link = feedItem.Links.FirstOrDefault()?.Uri?.ToString();
            var publishedAt = feedItem.PublishDate == DateTimeOffset.MinValue
                ? (DateTime?)null
                : feedItem.PublishDate.UtcDateTime;
            var guidOrHash = NormalizeGuidOrHash(feedItem, link, publishedAt);
            deliveredKeys.Add(guidOrHash);

            if (!knownKeys.Add(guidOrHash))
            {
                // Ein erneut gelieferter Schluessel mit Tombstone ist ein
                // Tombstone-Treffer: der Artikel wurde automatisch geloescht
                // und wird nicht erneut als ungelesener Eintrag angelegt.
                if (context.TombstoneKeys.Contains(guidOrHash))
                {
                    suppressedCount++;
                }

                if (backfillCandidates.Remove(guidOrHash, out var existingItemId) &&
                    GetContentHtml(feedItem) is { } backfillContent)
                {
                    contentBackfill.Add(new ItemContentEntry(existingItemId, backfillContent));
                }

                if (imageBackfillCandidates.Remove(guidOrHash, out var imageItemId) &&
                    _imageService.ResolveImageUrl(feedItem, GetContentHtml(feedItem), link, context.Feed.Url) is { } backfillImageUrl)
                {
                    imageCandidates.Add((imageItemId, backfillImageUrl));
                }

                if (tagBackfillCandidates.Remove(guidOrHash, out var tagItemId) &&
                    ExtractTags(feedItem) is { Count: > 0 } backfillTags)
                {
                    tagBackfill[tagItemId] = backfillTags;
                }

                continue;
            }

            var title = feedItem.Title?.Text?.Trim();
            var contentHtml = GetContentHtml(feedItem);

            if (_keywordFilter.MatchesAny(title, contentHtml, context.KeywordTexts))
            {
                filteredCount++;
                continue;
            }

            var newItem = new Item
            {
                Id = Guid.NewGuid(),
                FeedId = context.Feed.Id,
                Title = title ?? string.Empty,
                Link = link,
                PublishedAt = publishedAt,
                GuidOrHash = guidOrHash,
                IsRead = false,
                IsSavedForLater = false,
                ContentHtml = contentHtml,
                Tags = ExtractTags(feedItem),
            };
            newItemEntities.Add(newItem);

            if (_imageService.ResolveImageUrl(feedItem, contentHtml, link, context.Feed.Url) is { } imageUrl)
            {
                imageCandidates.Add((newItem.Id, imageUrl));
            }
        }

        return new CollectResult(newItemEntities, filteredCount, suppressedCount, deliveredKeys, contentBackfill, tagBackfill, imageCandidates);
    }

    // Sequentielle Bild-Downloads: jeder Kandidat erhaelt ein ItemImage oder
    // null — Download-Fehler sind im Image-Service isoliert, ein
    // OperationCanceledException bricht den Sync ab. Neue Items bekommen das
    // Bild per set-Accessor zugewiesen; Backfill-Treffer werden pro ItemId zu
    // genau einem Eintrag in contentBackfill zusammengefuehrt, damit ein Item
    // ohne Inhalt UND ohne Bild (Restore-Szenario) nicht zwei Eintraege
    // erzeugt, von denen die "letzter gewinnt"-Dedup in SetRangeAsync einen
    // verwerfen wuerde.
    private async Task<int> DownloadImagesAsync(
        IReadOnlyList<(Guid ItemId, string ImageUrl)> imageCandidates,
        IReadOnlyDictionary<Guid, Item> newItemsById,
        List<ItemContentEntry> contentBackfill,
        CancellationToken cancellationToken)
    {
        var backfillIndex = contentBackfill
            .Select((entry, index) => (entry.ItemId, index))
            .ToDictionary(x => x.ItemId, x => x.index);

        var failed = 0;
        foreach (var (itemId, imageUrl) in imageCandidates)
        {
            var image = await _imageService.TryDownloadImageAsync(imageUrl, cancellationToken).ConfigureAwait(false);
            if (image is null)
            {
                failed++;
                continue;
            }

            if (newItemsById.TryGetValue(itemId, out var newItem))
            {
                newItem.Image = image;
                continue;
            }

            if (backfillIndex.TryGetValue(itemId, out var index))
            {
                var existing = contentBackfill[index];
                contentBackfill[index] = new ItemContentEntry(itemId, existing.ContentHtml, image);
            }
            else
            {
                backfillIndex[itemId] = contentBackfill.Count;
                contentBackfill.Add(new ItemContentEntry(itemId, null, image));
            }
        }

        return failed;
    }

    private static string? ResolveFeedTitle(Feed feed, SyndicationFeed syndicationFeed)
    {
        var documentTitle = syndicationFeed.Title?.Text;
        var isPlaceholderTitle = string.IsNullOrWhiteSpace(feed.Title) ||
            string.Equals(feed.Title, feed.Url, StringComparison.OrdinalIgnoreCase) ||
            IsHostPlaceholderTitle(feed) ||
            FeedTitleFallback.IsFileNamePlaceholderTitle(feed.Title, feed.Url);
        return isPlaceholderTitle && !string.IsNullOrWhiteSpace(documentTitle)
            ? documentTitle
            : null;
    }

    // Direct-add and search fallback titles (FeedTitleFallback) can equal the
    // URL host or file name, so a title equal to the feed URL's host counts as
    // an auto-generated placeholder as well.
    private static bool IsHostPlaceholderTitle(Feed feed)
    {
        return Uri.TryCreate(feed.Url, UriKind.Absolute, out var feedUri) &&
            string.Equals(feed.Title, feedUri.Host, StringComparison.OrdinalIgnoreCase);
    }

    private static HealthDecision DetermineHealth(int newItems, int fetchedCount, int existingCount, DateTime lastPublishedAt)
    {
        if (fetchedCount == 0)
        {
            return new HealthDecision(
                FeedHealth.Warning,
                FeedSyncWarningKind.NoItems,
                existingCount > 0
                    ? $"Feed returned no items, but {existingCount} are stored."
                    : "Feed returned no items.");
        }

        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        if (newItems == 0 && lastPublishedAt != default && lastPublishedAt < thirtyDaysAgo)
        {
            return new HealthDecision(
                FeedHealth.Warning,
                FeedSyncWarningKind.NoRecentItems,
                $"No new items; the most recent stored item was published at {lastPublishedAt:O}.");
        }

        return new HealthDecision(FeedHealth.Ok, null, null);
    }

    private async Task UpdateFeedHealthAsync(Feed feed, string status, FeedHealthUpdate update)
    {
        var healthLastChange = feed.HealthLastChange;
        if (FeedHealth.Changed(feed.HealthStatus, status))
        {
            healthLastChange = DateTime.UtcNow;
        }

        await _feedRepository.UpdateAsync(new Feed
        {
            Id = feed.Id,
            Url = feed.Url,
            Title = update.ResolvedTitle ?? feed.Title,
            CategoryId = feed.CategoryId,
            LastCheckedAt = DateTime.UtcNow,
            HealthStatus = status,
            HealthLastChange = healthLastChange,
            NotificationsEnabled = feed.NotificationsEnabled,
            FaviconUrl = update.FaviconUrl ?? feed.FaviconUrl,
            LastMessageKind = update.MessageKind,
            LastMessage = update.Message,
        }).ConfigureAwait(false);
    }

    // Resolves the feed's website from the document's "alternate" site link and
    // looks up its favicon; the icon service falls back to the feed URL's
    // authority and is strictly isolated, so a failure never affects the sync
    // result.
    private async Task<string?> TryFindFaviconUrlAsync(string feedUrl, SyndicationFeed syndicationFeed, CancellationToken cancellationToken)
    {
        var siteUrl = syndicationFeed.Links
            .FirstOrDefault(l => string.Equals(l.RelationshipType, "alternate", StringComparison.OrdinalIgnoreCase))
            ?.Uri?.AbsoluteUri;

        return await _feedIconService.TryFindFaviconUrlAsync(feedUrl, siteUrl, cancellationToken).ConfigureAwait(false);
    }

    private async Task UpdateLogAsync(SyncLog log, string status, string? message)
    {
        await _syncLogRepository.UpdateAsync(new SyncLog
        {
            Id = log.Id,
            FeedId = log.FeedId,
            StartedAt = log.StartedAt,
            FinishedAt = DateTime.UtcNow,
            Status = status,
            Message = message,
        }).ConfigureAwait(false);
    }

    private static string? GetContentHtml(SyndicationItem item)
    {
        if (item.Content is TextSyndicationContent textContent)
        {
            return textContent.Text;
        }

        if (item.Summary is TextSyndicationContent summary)
        {
            return summary.Text;
        }

        return null;
    }

    // Tag terms come from two sources: extension elements whose local name is
    // "tags" in any namespace (e.g. <app:tags> of the WDR namespace) carry a
    // comma-separated term list, while standardized Atom/RSS categories land
    // in item.Categories with a single term in Name. Both are merged in
    // document order, trimmed, emptied out and deduplicated ordinally — the
    // first occurrence wins.
    private static IReadOnlyList<string> ExtractTags(SyndicationItem item)
    {
        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var extension in item.ElementExtensions)
        {
            if (!string.Equals(extension.OuterName, "tags", StringComparison.Ordinal))
            {
                continue;
            }

            using var reader = extension.GetReader();
            reader.MoveToContent();
            var text = reader.ReadElementContentAsString();
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            foreach (var term in text.Split(','))
            {
                var trimmed = term.Trim();
                if (trimmed.Length > 0 && seen.Add(trimmed))
                {
                    tags.Add(trimmed);
                }
            }
        }

        foreach (var category in item.Categories)
        {
            var name = category.Name?.Trim();
            if (!string.IsNullOrEmpty(name) && seen.Add(name))
            {
                tags.Add(name);
            }
        }

        return tags;
    }

    private static string NormalizeGuidOrHash(SyndicationItem item, string? link, DateTime? publishedAt)
    {
        var id = item.Id;
        if (!string.IsNullOrWhiteSpace(id) && id.Length <= 500)
        {
            return id;
        }

        var title = item.Title?.Text ?? string.Empty;
        var value = $"{title}|{link}|{publishedAt:O}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToBase64String(hash);
    }

    // Atom 0.3 documents are normalized to Atom 1.0 on the fly so that
    // SyndicationFeed.Load remains the single parse entry point; the peek only
    // consumes preamble/whitespace and works on the non-seekable HTTP stream.
    private static XmlReader PrepareFeedReader(XmlReader reader)
    {
        reader.MoveToContent();
        return reader.LocalName == "feed" && reader.NamespaceURI == Atom03NormalizingXmlReader.NamespaceUri
            ? new Atom03NormalizingXmlReader(reader)
            : reader;
    }

    /// <summary>
    /// Bundles the inputs of <see cref="CollectNewItems"/> so the signature
    /// stays stable when further backfill channels are added.
    /// </summary>
    /// <param name="Feed">The feed entity being synchronized.</param>
    /// <param name="FeedItems">The parsed syndication items of the downloaded feed.</param>
    /// <param name="ExistingItems">The items already stored for this feed.</param>
    /// <param name="TombstoneKeys">The dedup keys recorded for automatically deleted items.</param>
    /// <param name="KeywordTexts">The active keyword filter texts.</param>
    /// <param name="ImageItemIds">Ids of existing items that already have a stored image.</param>
    /// <returns>A context record carrying all inputs of <see cref="CollectNewItems"/>.</returns>
    private sealed record CollectContext(
        Feed Feed,
        IReadOnlyList<SyndicationItem> FeedItems,
        IReadOnlyList<Item> ExistingItems,
        IReadOnlySet<string> TombstoneKeys,
        IReadOnlyList<string> KeywordTexts,
        IReadOnlySet<Guid> ImageItemIds);

    /// <summary>
    /// The outcome of <see cref="CollectNewItems"/>: the new item entities, the
    /// keyword-filtered count and the backfill work items for content, tags
    /// and image.
    /// </summary>
    /// <param name="NewItems">The newly created item entities.</param>
    /// <param name="FilteredCount">The number of feed items removed by the keyword filter.</param>
    /// <param name="SuppressedCount">The number of re-delivered items suppressed by a tombstone.</param>
    /// <param name="DeliveredKeys">The dedup keys delivered in the current feed document.</param>
    /// <param name="ContentBackfill">Existing items whose stored content must be refetched.</param>
    /// <param name="TagBackfill">Existing items without stored tags mapped to the tags found in the feed.</param>
    /// <param name="ImageCandidates">Items whose article image should be downloaded.</param>
    /// <returns>A result record carrying the outcome of <see cref="CollectNewItems"/>.</returns>
    private sealed record CollectResult(
        List<Item> NewItems,
        int FilteredCount,
        int SuppressedCount,
        IReadOnlySet<string> DeliveredKeys,
        List<ItemContentEntry> ContentBackfill,
        Dictionary<Guid, IReadOnlyList<string>> TagBackfill,
        List<(Guid ItemId, string ImageUrl)> ImageCandidates);

    /// <summary>
    /// The outcome of <see cref="DetermineHealth"/>: the health status plus the
    /// classified warning kind and its technical message — both <c>null</c>
    /// for a healthy feed so the stored message fields are cleared.
    /// </summary>
    /// <param name="Status">The <see cref="FeedHealth"/> status to persist.</param>
    /// <param name="Kind">The <see cref="FeedSyncWarningKind"/> value, or <c>null</c>.</param>
    /// <param name="Message">The raw technical detail message, or <c>null</c>.</param>
    /// <returns>A result record carrying the outcome of <see cref="DetermineHealth"/>.</returns>
    private sealed record HealthDecision(string Status, string? Kind, string? Message);
}
