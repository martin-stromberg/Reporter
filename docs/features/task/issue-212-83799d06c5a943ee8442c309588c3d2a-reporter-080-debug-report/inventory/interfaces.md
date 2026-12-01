<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Interfaces — Bestandsaufnahme

## `IItemRepository`

Datei: `src/Reporter.Core/Interfaces/IItemRepository.cs` — implementiert von `ItemRepository`; der Contract, an den Tombstone-Lese- und -Schreibabfragen angebunden würden. Test-Double-Basisklasse: `DelegatingItemRepository` (`src/Reporter.Tests/DelegatingItemRepository.cs`) delegiert jede Methode virtuell an eine innere Instanz — neue Interface-Mitglieder müssen dort ergänzt werden.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetAllAsync` | — | `Task<IReadOnlyList<Item>>` | Alle Items. |
| `GetByIdAsync` | `Guid id` | `Task<Item?>` | Item per ID. |
| `AddAsync` | `Item item` | `Task` | Einzelnes Item speichern. |
| `UpdateAsync` | `Item item` | `Task` | Item aktualisieren (inkl. Content). |
| `DeleteAsync` | `Guid id` | `Task` | Einzelner Löschpfad; explizit „not used by automatic cleanup" — kein produktiver Aufrufer. |
| `GetUnreadByDateAsync` | — | `Task<IReadOnlyList<Item>>` | Alle ungelesenen Items, `PublishedAt` absteigend. |
| `GetUnreadByDateAsync` | `page, pageSize, categoryId?, ascending, packet?` | `Task<IReadOnlyList<ItemListItem>>` | Seitenweise Ungelesen-Projektion. |
| `ResolveUnreadPacketAsync` | `categoryId?, ascending` | `Task<UnreadPacket?>` | Lesepaket-Ermittlung. |
| `GetUnreadPacketCountAsync` | `packet, categoryId?` | `Task<int>` | Ungelesene im Paket. |
| `MarkUnreadPacketAsReadAsync` | `packet, categoryId?` | `Task` | Paket als gelesen markieren. |
| `GetUnreadCountAsync` | `categoryId?` | `Task<int>` | Ungelesen-Zähler. |
| `MarkAllAsReadAsync` | `categoryId?` | `Task` | Alle ungelesenen als gelesen markieren. |
| `ToggleSavedForLaterAsync` | `Guid id` | `Task` | Saved-for-later umschalten. |
| `MarkAsReadAsync` | `Guid id` | `Task` | Einzelnes Item als gelesen markieren. |
| `GetByFeedAsync` | `Guid feedId` | `Task<IReadOnlyList<Item>>` | Alle Items eines Feeds — liefert `FeedSyncService` die Dedup-Basis. |
| `GetByFeedAsync` | `feedId, page, pageSize, searchTerm?` | `Task<IReadOnlyList<ItemListItem>>` | Seitenweise Feeddetail-Projektion. |
| `GetByCategoryAsync` | `Guid categoryId` | `Task<IReadOnlyList<Item>>` | Items einer Kategorie. |
| `GetSavedForLaterAsync` | `page, pageSize, categoryId?` | `Task<IReadOnlyList<ItemListItem>>` | Gespeicherte Artikel seitenweise. |
| `GetSavedCountAsync` | `categoryId?` | `Task<int>` | Anzahl gespeicherter Artikel. |
| `AddRangeAsync` | `IReadOnlyList<Item>` | `Task` | Batch-Insert der Sync-Neuzugänge. |
| `UpdateTagsAsync` | `IReadOnlyDictionary<Guid, IReadOnlyList<string>>` | `Task` | Tag-Backfill bestehender Items. |
| `DeleteExpiredAsync` | `DateTime cutoff, ct` | `Task<int>` | Retention-Löschung; Stichtag `ReadAt ?? PublishedAt`, nur `IsRead`, nie `IsSavedForLater`; liefert nur die Anzahl. |
| `GetExpiredKeywordCandidatesAsync` | `DateTime cutoff, ct` | `Task<IReadOnlyList<Item>>` | Keyword-Löschkandidaten; Stichtag `PublishedAt ?? ReadAt`, dieselben Invarianten. |
| `DeleteRangeAsync` | `IReadOnlyList<Guid> ids, ct` | `Task<int>` | Löschung per IDs (Keyword-Regel). |
| `GetAllIdsAsync` | `ct` | `Task<IReadOnlyList<Guid>>` | Alle Item-IDs (Waisen-Sweep). |

## `IFeedRepository`

Datei: `src/Reporter.Core/Interfaces/IFeedRepository.cs` — implementiert von `FeedRepository`; Test-Double: `DelegatingFeedRepository`, `ThrowingFeedRepository`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetAllAsync` | — | `Task<IReadOnlyList<Feed>>` | Alle Feeds. |
| `GetByIdAsync` | `Guid id` | `Task<Feed?>` | Feed per ID. |
| `AddAsync` | `Feed feed` | `Task` | Feed anlegen. |
| `UpdateAsync` | `Feed feed` | `Task` | Feed aktualisieren (u. a. Health-/Meldungsfelder aus dem Sync). |
| `DeleteAsync` | `Guid id` | `Task` | Feed löschen; Items/Keywords per DB-Kaskade, Content-Store explizit. |
| `GetAllWithDetailsAsync` | — | `Task<IReadOnlyList<FeedListItem>>` | Feeds inkl. `UnreadCount`-Projektion. |
| `GetByUrlAsync` | `string url` | `Task<Feed?>` | Feed per URL. |

## `IFeedSyncService`

Datei: `src/Reporter.Core/Interfaces/IFeedSyncService.cs` — implementiert von `FeedSyncService`; Test-Double: `FakeFeedSyncService`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `SyncFeedAsync` | `Guid feedId, ct` | `Task<SyncResult>` | Einzel-Feed-Sync inkl. Dedup, Health, Log, Notification. |
| `SyncAllAsync` | `ct` | `Task<SyncResult>` | Aggregierter Sync aller Feeds. |

## `IRetentionCleanupService`

Datei: `src/Reporter.Core/Interfaces/IRetentionCleanupService.cs` — implementiert von `RetentionCleanupService`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CleanupAsync` | `ct` | `Task<int>` | Löscht gelesene Artikel jenseits der Frist (nie `IsSavedForLater`); Rückgabe = Anzahl gelöschter Items. |

## `IKeywordFilter`

Datei: `src/Reporter.Core/Interfaces/IKeywordFilter.cs` — implementiert von `KeywordFilter`; genutzt von `FeedSyncService` (Ingest-Filter), `RetentionCleanupService` (Bestandstreffer) und `NotificationService`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetKeywordTextsAsync` | `Guid? feedId` | `Task<IReadOnlyList<string>>` | Wirksame Schlagwortliste (`null` = nur globale; Feed-ID = Union global + Feed). |
| `HasKeywordsAsync` | — | `Task<bool>` | Ob irgendein Schlagwort konfiguriert ist (Skip-Entscheidung der Keyword-Regel). |
| `MatchesAny` | `title, contentHtml, keywordTexts` | `bool` | Case-insensitiver Substring-Match. |

## `IItemContentStore`

Datei: `src/Reporter.Core/Interfaces/IItemContentStore.cs` — implementiert von `ItemContentRepository` (auf `reporter-content.db`); Test-Double: `FakeItemContentStore`. Feldweise Upsert-Semantik für Artikelinhalte/-bilder: `GetAsync`, `GetRangeAsync`, `GetImageAsync`, `GetImageIdsAsync`, `SetAsync`, `SetRangeAsync`, `DeleteAsync`, `DeleteRangeAsync`, `GetItemIdsAsync`. Alle drei Item-Löschpfade rufen `DeleteAsync`/`DeleteRangeAsync` zur Content-Bereinigung auf.

## `ISyncLogRepository`

Datei: `src/Reporter.Core/Interfaces/ISyncLogRepository.cs` — `GetAllAsync`, `GetLatestAsync(maxEntries)`, `GetByIdAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`. `FeedSyncService` schreibt pro Sync-Lauf eine Zeile (`AddAsync` zu Beginn, `UpdateAsync` am Ende).

## `INotificationService`

Datei: `src/Reporter.Core/Interfaces/INotificationService.cs` — `NotifyNewItemsAsync(Feed feed, IReadOnlyList<Item> newItems, CancellationToken)`: wertet Benachrichtigungsregeln aus und zeigt lokale Benachrichtigungen; wird nur bei nicht-leerer `NewItems`-Liste aufgerufen.

## `IDatabaseMigrationService`

Datei: `src/Reporter.Core/Interfaces/IDatabaseMigrationService.cs` — `MigrateAsync(CancellationToken)`: orchestriert Content-Migration vor `reporter.db`-Schemamigration; in `MauiProgram.MigrateDatabases` und `App.OnStart` aufgerufen.
