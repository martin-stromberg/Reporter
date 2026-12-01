<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Tombstone-Merksatz für gelöschte Artikel (Issue #212)

Analyse der Feed-Synchronisation, der Retention-Bereinigung und des Item-Datenmodells im Repository `Reporter` bezogen auf die Anforderung in `requirement.md`: erneut vom Feed ausgelieferte, zuvor automatisch gelöschte Artikel dürfen nicht wieder als ungelesene Einträge entstehen.

## Zusammenfassung

- **Dedup-Anker liegt ausschließlich auf `items`-Zeilen:** `FeedSyncService.RunSyncAsync` lädt alle gespeicherten Artikel des Feeds (`ItemRepository.GetByFeedAsync`, `FeedSyncService.cs:186`) und `CollectNewItems` bildet daraus `knownKeys` (`HashSet<string>` über `Item.GuidOrHash`, `FeedSyncService.cs:286-288`). Gelöschte Zeilen haben keinen Anker mehr — ein erneut ausgelieferter Artikel wird mit `IsRead = false` neu angelegt (`FeedSyncService.cs:358-371`), zählt als `new` und löst `NotifyNewItemsAsync` aus (`FeedSyncService.cs:258-262`).
- **Kein Tombstone-/Merksatz-Konzept vorhanden:** Es existiert keine Entität, Tabelle oder EF-Core-Migration für gelöschte Artikel-Schlüssel (soweit durchsucht: `src/` enthält keinerlei `Tombstone`-/`LastSeenInFeed`-Artefakte). Die `items`-Tabelle hat den eindeutigen Index `(feed_id, guid_or_hash)` (`ReporterDbContext.cs:120`) — kein Pendant für gelöschte Zeilen.
- **Drei Löschpfade im `ItemRepository`, keiner konserviert den Schlüssel:** `DeleteExpiredAsync` (Retention-Regel, `ItemRepository.cs:538-555`), `DeleteRangeAsync` (Keyword-Regel, `ItemRepository.cs:570-583`) und `DeleteAsync` (Einzellöschung ohne produktiven Aufrufer, `ItemRepository.cs:105-117`). Alle löschen auch den Content-Store-Eintrag; der `GuidOrHash`-Schlüssel geht unwiderruflich verloren.
- **Lösch-Orchestrierung:** `RetentionCleanupService.CleanupAsync` ruft `DeleteExpiredAsync` mit Cutoff `UtcNow - Settings.RetentionDays` auf (Stichtag `ReadAt ?? PublishedAt`) und danach die Keyword-Regel über `GetExpiredKeywordCandidatesAsync` + `DeleteRangeAsync` (`RetentionCleanupService.cs:37-83`). Invarianten: nur `IsRead`, nie `IsSavedForLater`.
- **Kaskaden-Muster vorhanden:** `items.feed_id` und `keywords.feed_id` löschen per `ON DELETE CASCADE` mit dem Feed (`ReporterDbContext.cs:119`, `:131`); `FeedRepository.DeleteAsync` entfernt zusätzlich die Content-Store-Einträge explizit (`FeedRepository.cs:82-101`). `sync_logs.feed_id` nutzt dagegen `SetNull` (`ReporterDbContext.cs:171`).
- **Auslöser bestätigt:** `App.OnStart` → `CleanupRetainedDataAsync` → `IRetentionCleanupService.CleanupAsync` (`App.xaml.cs:53`, `:149-153`). Sync-Auslöser: `AutoRefreshService` (Timer-Loop + Start-Abruf), `ScheduledSyncRunner` (OS-Hintergrundtask), `UnreadViewModel.RefreshAsync`, `FeedsViewModel.RefreshAllAsync`, `FeedDetailViewModel.RefreshAsync`.
- **Nebenpfad bestätigt:** `DetermineHealth`/`NoRecentItems` hängt direkt an `newItems` und `lastPublishedAt` der Bestandsitems (`FeedSyncService.cs:452-474`) — der im Debug-Report beobachtete Warnung→OK-Wechsel entsteht durch den Fehl-Reimport.
- **Test-Ausgangszustand:** `Reporter.Tests` (xUnit v3, MTP) — Haupt-Lane **801/801 bestanden**, OsInterface-Lane **4/4 bestanden** (Details und Nachweise: [Tests](inventory/tests.md)). `Reporter.E2ETests` (FlaUI/UIA3) — **17/39 bestanden, 22 fehlgeschlagen**; das Fehlerbild kaskadiert ab dem mittendrin beendeten `Reporter.exe`-Prozess und ist als umgebungsabhängig einzustufen (keine Aussage über Produktfehler möglich, siehe [Tests](inventory/tests.md)).

## Details

- [Datenmodell](inventory/models.md)
- [Logik](inventory/logic.md)
- [Enums und Wertebereiche](inventory/enums.md)
- [Interfaces](inventory/interfaces.md)
- [Tests](inventory/tests.md)
