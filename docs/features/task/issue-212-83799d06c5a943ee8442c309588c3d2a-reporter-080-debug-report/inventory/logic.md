<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Logik — Bestandsaufnahme

## `FeedSyncService`

Datei: `src/Reporter.Core/Services/FeedSyncService.cs` — implementiert `IFeedSyncService`, Singleton-Registrierung `MauiProgram.cs:98`.
Konstruktor-Abhängigkeiten (`:48-72`): `IFeedRepository`, `IItemRepository`, `ISyncLogRepository`, `HttpClient`, `INotificationService`, `INetworkStatusService`, `IKeywordFilter`, `IFeedIconService`, `IItemImageService`, `IItemContentStore`, optional `IDebugLogService`. Sperren: `_syncAllLock` (global, `:31`), `_feedSyncLocks` (pro Feed, `:32`).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SyncFeedAsync(feedId, ct)` | public | Offline-Check; pro-Feed-Lock (`:89-90`); legt `SyncLog`-Zeile an (`:93-100`); lädt Feed (`:102`); ruft `RunSyncAsync` (`:112`); Fehlerpfad klassifiziert via `FeedSyncErrorKind.Classify`, aktualisiert Health + Log + Debug-Log (`:114-126`). |
| `SyncAllAsync(ct)` | public | Global-Lock; iteriert alle Feeds und ruft `SyncFeedAsync` je Feed (`:159-172`); aggregiert Status/`NewItems`/Meldungen (`:174-176`). |
| `RunSyncAsync(feed, log, ct)` | private | Kernablauf (`:184-277`): Bestandsitems laden via `_itemRepository.GetByFeedAsync(feed.Id)` (`:186`) → `lastPublishedAt`-Maximum (`:188-192`) → HTTP-Abruf + `SyndicationFeed.Load` (`:194-198`) → Keyword-Texte (`:202`) + Bild-Bestand (`:203-205`) → `CollectNewItems` (`:206-208`) → `DownloadImagesAsync` (`:210-221`) → `AddRangeAsync` nur bei `newItems > 0` (`:223-227`) → Content-/Tag-Backfill (`:229-237`) → `DetermineHealth` (`:239`) → `SyncLog.Message` „Synchronized N items, M new[, K filtered]" (`:240-243`) → `UpdateFeedHealthAsync` (`:252-255`) → `UpdateLogAsync` (`:256`) → `NotifyNewItemsAsync` nur bei `NewItems.Count > 0`, fehlerisoliert (`:258-274`). |
| `CollectNewItems(context, ct)` | private | Dedup-Entscheidung (`:279-380`): `knownKeys = HashSet(ExistingItems.GuidOrHash, Ordinal)` (`:286-288`); Backfill-Kandidaten für Content/Bild/Tags je `GuidOrHash` (`:294-314`); pro `SyndicationItem`: `link`/`publishedAt`/`guidOrHash` bestimmen (`:320-324`), `knownKeys.Add` — bei vorhandenem Schlüssel nur Backfill-Pfade, dann `continue` (`:326-347`); Keyword-Filter `MatchesAny` → `filteredCount++` (`:352-356`); Neuanlage `Item { IsRead = false, IsSavedForLater = false }` (`:358-371`). |
| `DownloadImagesAsync(...)` | private | Sequenzielle Bilddownloads; Backfill-Einträge werden zu genau einem `ItemContentEntry` je ItemId zusammengeführt (`:390-429`). |
| `DetermineHealth(newItems, fetchedCount, existingCount, lastPublishedAt)` | private static | `fetchedCount == 0` → Warning `NoItems`; `newItems == 0 && lastPublishedAt < UtcNow-30d` → Warning `NoRecentItems`; sonst `Ok` (`:452-474`). Der Warnung→OK-Wechsel aus dem Debug-Report entsteht, weil reimportierte Artikel `newItems > 0` erzeugen. |
| `UpdateFeedHealthAsync(feed, status, update)` | private | Schreibt `LastCheckedAt`, `HealthStatus`, `HealthLastChange` (bei Statuswechsel), `LastMessageKind`/`LastMessage` via `_feedRepository.UpdateAsync` (`:476-498`). |
| `UpdateLogAsync(log, status, message)` | private | Finalisiert die `SyncLog`-Zeile (`FinishedAt`, `Status`, `Message`) (`:513-524`). |
| `NormalizeGuidOrHash(item, link, publishedAt)` | private static | Dedup-Schlüssel: `item.Id` ≤ 500 Zeichen, sonst Base64-SHA256 über `title\|link\|publishedAt:O` (`:589-601`). |
| `TryFindFaviconUrlAsync`, `ResolveFeedTitle`, `IsHostPlaceholderTitle`, `GetContentHtml`, `ExtractTags`, `PrepareFeedReader` | private | Favicon-Backfill, Platzhaltertitel-Erkennung, Content-Extraktion, Tag-Extraktion (App-Namespace-`tags` + `category`), Atom-0.3-Normalisierung. |
| `CollectContext` / `CollectResult` / `HealthDecision` | private records | Eingaben (`Feed`, `FeedItems`, `ExistingItems`, `KeywordTexts`, `ImageItemIds`, `:624-629`), Ergebnis (`NewItems`, `FilteredCount`, `ContentBackfill`, `TagBackfill`, `ImageCandidates`, `:642-647`) und Health-Ergebnis (`:658`) von `CollectNewItems`/`DetermineHealth`. |

Aufgerufen von: `UnreadViewModel.RefreshAsync` (Pull-to-Refresh → `SyncAllAsync`, `UnreadViewModel.cs:595-603`), `FeedsViewModel.RefreshAllAsync` (`FeedsViewModel.cs:217-220`), `FeedDetailViewModel.RefreshAsync` (Einzelabruf → `SyncFeedAsync`, `FeedDetailViewModel.cs:681-687`), `AutoRefreshService` (Start + Timer), `ScheduledSyncRunner` (OS-Hintergrundtask). Events (Pub/Sub) existieren nicht — die Verdrahtung läuft ausschließlich über direkte Interface-Aufrufe.

## `RetentionCleanupService`

Datei: `src/Reporter.Core/Services/RetentionCleanupService.cs` — implementiert `IRetentionCleanupService`, Singleton `MauiProgram.cs:99`.
Abhängigkeiten (`:24-34`): `ISettingsRepository`, `IItemRepository`, `IKeywordFilter`, `IItemContentStore`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CleanupAsync(ct)` | public | `RemoveOrphanedContentAsync` läuft immer (`:44`); `RetentionDays <= 0` → Abbruch mit 0 (`:46-49`); Cutoff `UtcNow - RetentionDays` → `DeleteExpiredAsync` (`:51-52`); ohne Keywords → Rückgabe (`:57-60`); `GetExpiredKeywordCandidatesAsync` + je-Feed-Keyword-Match → `DeleteRangeAsync(matchedIds)` (`:62-80`). Rückgabe = Anzahl gelöschter Items. |
| `RemoveOrphanedContentAsync(ct)` | private | Sicherheitsnetz: löscht Content-Store-Einträge ohne Item (`:89-104`). |

Aufgerufen von: `App.OnStart` → `CleanupRetainedDataAsync` (`App.xaml.cs:149-153`, fehlerisoliert als Start-Schritt `:53`).

## `ItemRepository`

Datei: `src/Reporter.Data/Repositories/ItemRepository.cs` — implementiert `IItemRepository`, Singleton `MauiProgram.cs:85`. Arbeitet je Aufruf mit eigenem `ReporterDbContext` über `IDbContextFactory` (`:24`, `:41` u. a.) und schreibt/liest Artikelinhalte über `IItemContentStore` (`:25`).

Relevante Methoden für die Anforderung:

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetByFeedAsync(feedId)` | public | Alle Items eines Feeds inkl. hydriertem Content — liefert die Dedup-Basis (`:426-436`). |
| `DeleteExpiredAsync(cutoff, ct)` | public | Zweiphasig: IDs der löschbaren Zeilen (`IsRead && !IsSavedForLater && (ReadAt ?? PublishedAt) < cutoff`) lesen (`:541-544`), dann `ExecuteDeleteAsync` + Content-Store-Löschung (`:550-554`). Gibt nur die Anzahl zurück — `(FeedId, GuidOrHash)`-Paare stehen im Select bereits zur Verfügung, werden aber nicht verwendet. |
| `DeleteRangeAsync(ids, ct)` | public | `ExecuteDeleteAsync` auf bekannte IDs + Content-Store-Löschung (`:570-583`). Für Tombstones müssten `(FeedId, GuidOrHash)` vor dem Löschen gelesen werden. |
| `DeleteAsync(id)` | public | Einzel-Remove + Content-Löschung (`:105-117`); laut Interface-Kommentar „not used by automatic cleanup" — kein produktiver Aufrufer. |
| `GetExpiredKeywordCandidatesAsync(cutoff, ct)` | public | Keyword-Kandidaten (`IsRead && !IsSavedForLater && (PublishedAt ?? ReadAt) < cutoff`) mit hydriertem Content für `KeywordFilter.MatchesAny` (`:558-567`). Beachte: Keyword-Regel nutzt `PublishedAt ?? ReadAt`, die Fristregel `ReadAt ?? PublishedAt`. |
| `AddRangeAsync(items)` | public | Batch-Insert der Sync-Neuzugänge + Content-Store-Batch (`:501-517`). |
| `UpdateTagsAsync(tagsByItemId)` | public | Tag-Backfill (`:520-535`). |
| `GetAllIdsAsync(ct)` | public | Für den Waisen-Sweep (`:586-593`). |
| `MarkAllAsReadAsync` / `MarkUnreadPacketAsReadAsync` | public | `ExecuteUpdateAsync` setzt `IsRead = true`, `ReadAt = UtcNow` (`:196-212`, `:376-394`). |
| Übrige Lesepfade | public | `GetAllAsync`, `GetByIdAsync`, `GetUnreadByDateAsync` (2×), `ResolveUnreadPacketAsync`, `GetUnreadPacketCountAsync`, `GetUnreadCountAsync`, `GetByFeedAsync` (paged), `GetByCategoryAsync`, `GetSavedForLaterAsync`, `GetSavedCountAsync`, `ToggleSavedForLaterAsync`, `MarkAsReadAsync`, `AddAsync`, `UpdateAsync`. |

## `FeedRepository`

Datei: `src/Reporter.Data/Repositories/FeedRepository.cs` — implementiert `IFeedRepository`, Singleton `MauiProgram.cs:83`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `DeleteAsync(id)` | public | Liest zuerst die Item-IDs des Feeds, entfernt den Feed (`items`/`keywords` gehen per DB-Kaskade mit) und löscht die Content-Store-Einträge explizit (`:82-101`). |
| Übrige Methoden | public | `GetAllAsync`, `GetByIdAsync`, `AddAsync`, `UpdateAsync`, `GetAllWithDetailsAsync` (inkl. `UnreadCount`-Projektion), `GetByUrlAsync`. |

## `AutoRefreshService`

Datei: `src/Reporter.Core/Services/AutoRefreshService.cs` — Singleton `MauiProgram.cs:106`, gestartet in `App.OnStart` (`App.xaml.cs:56`, `:169-173`).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `StartAsync(ct)` | public | Wendet Einstellungen an; bei `RefreshOnStartupEnabled` + online Start-Abruf `SyncAllAsync` fire-and-forget (`:44-68`). |
| `ApplySettingsAsync(settings)` | public | Stoppt/Startet Loop; spiegelt Einstellungen ans OS-Hintergrund-Gateway (`:71-109`). |
| `RunLoopAsync(interval, ct)` | private | `PeriodicTimer` (`RefreshIntervalMinutes`, Default 30) → `SyncAllAsync` bei Online-Status (`:154-185`). |

## `ScheduledSyncRunner`

Datei: `src/Reporter.Core/Services/ScheduledSyncRunner.cs` — Singleton `MauiProgram.cs:113`; `RunAsync` führt `SyncAllAsync` für den OS-Hintergrundabruf aus und plant den Folgetask neu (`:35-65`).

## `App.OnStart` (Aufrufkette)

Datei: `src/Reporter/App.xaml.cs` — `OnStart` (`:35-57`) führt fehlerisoliert nacheinander aus: `MigrateDatabasesAsync` (`IDatabaseMigrationService`), `SeedDemoContentAsync`, `CleanupRetainedDataAsync` → `IRetentionCleanupService.CleanupAsync` (`:149-153`), `ApplyThemeAsync`, `StartNetworkMonitoring`, `StartAutoRefreshAsync` → `IAutoRefreshService.StartAsync` (`:169-173`).

## `DatabaseMigrationService`

Datei: `src/Reporter.Data/DatabaseMigrationService.cs` — `MigrateAsync` erzwingt die Reihenfolge Content-Migration (`MigrateLegacyContentAsync`, migriert auch das `reporter-content.db`-Schema) → `context.Database.MigrateAsync()` für `reporter.db` (`:34-44`). Eine neue Tabelle benötigt eine reguläre EF-Core-Migration in `src/Reporter.Data/Migrations/` (Tool: `dotnet-ef`, `dotnet-tools.json`).

## `NotificationService`

Datei: `src/Reporter.Core/Services/NotificationService.cs` — `NotifyNewItemsAsync` wird nur bei `NewItems.Count > 0` aufgerufen (`FeedSyncService.cs:258-262`); wertet globale/Feed-Schalter, Quiet Hours und Keyword-Filter aus und delegiert an `ILocalNotificationService`.
