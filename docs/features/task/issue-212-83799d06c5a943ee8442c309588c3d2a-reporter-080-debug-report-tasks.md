<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Tasks: Issue #212 — Tombstone-Merksatz gegen ungelesene Re-Importe gelöschter Artikel

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell | Entität `ItemTombstone` in `src/Reporter.Data/Entities/` anlegen (`Id`, `FeedId`, `GuidOrHash`, `DeletedAt`, `Feed`-Navigation) | Offen | — |
| 2 | Datenmodell | `ReporterDbContext`: `DbSet<ItemTombstone>` + `ConfigureItemTombstone` (Tabelle `item_tombstones`, Unique-Index `(feed_id, guid_or_hash)`, FK-Kaskade auf `feeds.id`) | Offen | — |
| 3 | Migrationen | EF-Migration `AddItemTombstones` scaffolden (`dotnet ef migrations add AddItemTombstones --project src/Reporter.Data --startup-project src/Reporter.Data --context ReporterDbContext`), `ReporterDbContextModelSnapshot` aktualisieren und generierte Migration gegen `ConfigureItemTombstone` prüfen | Offen | — |
| 4 | Logik | `IItemRepository` um `GetTombstoneKeysAsync(feedId, ct)` und `PruneTombstonesAsync(feedId, deliveredKeys, ct)` erweitern (inkl. XML-Dokumentation) | Offen | — |
| 5 | Logik | `ItemRepository`: `RecordTombstonesAsync` (privater Helfer mit Vorab-Filter) implementieren | Offen | — |
| 6 | Logik | `ItemRepository.DeleteExpiredAsync`: Tripel `(Id, FeedId, GuidOrHash)` lesen und Tombstones vor `ExecuteDeleteAsync` aufzeichnen | Offen | — |
| 7 | Logik | `ItemRepository.DeleteRangeAsync`: `(FeedId, GuidOrHash)` der übergebenen IDs lesen und Tombstones aufzeichnen | Offen | — |
| 8 | Logik | `ItemRepository.GetTombstoneKeysAsync` implementieren (`HashSet<string>`, Ordinal) | Offen | — |
| 9 | Logik | `ItemRepository.PruneTombstonesAsync` implementieren (`ExecuteDeleteAsync` auf nicht mehr gelieferte Schlüssel) | Offen | — |
| 10 | Logik | `FeedSyncService`: `CollectContext` um `TombstoneKeys`, `CollectResult` um `SuppressedCount`/`DeliveredKeys` erweitern | Offen | — |
| 11 | Logik | `FeedSyncService.CollectNewItems`: `knownKeys` um Tombstone-Schlüssel erweitern, `deliveredKeys` sammeln, `suppressedKeys` zählen | Offen | — |
| 12 | Logik | `FeedSyncService.RunSyncAsync`: `GetTombstoneKeysAsync` laden, `PruneTombstonesAsync` nach erfolgreicher Kollektion aufrufen, `, N suppressed`-Suffix in `SyncLog.Message` einbauen | Offen | — |
| 13 | Tests | `DelegatingItemRepository` um Delegationen für `GetTombstoneKeysAsync`/`PruneTombstonesAsync` erweitern | Offen | — |
| 14 | Tests | `ItemRepositoryTests`: `DeleteExpiredAsync_RecordsTombstoneKeys`, `DeleteExpiredAsync_SkipsExistingTombstoneKeys`, `DeleteRangeAsync_RecordsTombstoneKeys`, `DeleteAsync_DoesNotRecordTombstone` | Offen | — |
| 15 | Tests | `ItemRepositoryTests`: `GetTombstoneKeysAsync_ReturnsOnlyFeedKeys`, `PruneTombstonesAsync_RemovesUndeliveredKeys_KeepsDelivered` | Offen | — |
| 16 | Tests | `RetentionCleanupServiceTests`: `CleanupAsync_ExpiredItems_RecordTombstones`, `CleanupAsync_KeywordMatchedItems_RecordTombstones` | Offen | — |
| 17 | Tests | `FeedRepositoryTests`: `DeleteAsync_RemovesItemTombstones` (FK-Kaskade) | Offen | — |
| 18 | Tests | `ReporterDbContextTests_Schema`/`_Persistence`: `ItemTombstone_MappedToExpectedTable`, `ItemTombstone_PersistRoundtrip`, `ItemTombstone_UniqueIndex_Enforced` | Offen | — |
| 19 | Tests | `FeedSyncServiceTests`: `SyncFeedAsync_AfterRetentionDelete_DoesNotReimport`, `…_TombstoneHit_DoesNotNotify`, `…_TombstoneHit_LogsSuppressed`, `…_PrunesTombstone_WhenFeedDropsKey`, `…_TombstoneHit_KeepsNoRecentItemsWarning` | Offen | — |
| 20 | Tests | `RetentionTombstoneTests_E2E` anlegen: `E2E_CleanupThenResync_NoUnreadReimport` (In-Proc, Muster `KeywordFilterTests_E2E`) | Offen | — |
| 21 | E2E-Tests | `FeedDbAssertions.DeleteAllFeedsAsync` um `DELETE FROM item_tombstones` erweitern; `MarkAllItemsExpiredReadAsync`-Helfer ergänzen | Offen | — |
| 22 | E2E-Tests | `RetentionCleanupE2ETests.RetentionCleanup_DeletedItems_NotReimported`: eigene App-Instanz, zwei Starts über dieselbe `REPORTER_DB_PATH`, Feeddetail-Refresh per UI, DB-/UI-Assertions | Offen | — |
| 23 | Abschluss | `.\scripts\Run-StaticChecks.ps1` ausführen (Exit-Code 0, keine Findings) | Offen | — |
| 24 | Abschluss | `dotnet test src/Reporter.Tests` Haupt-Lane + OsInterface-Lane grün; FlaUI-Lauf für den neuen E2E-Test | Offen | — |
