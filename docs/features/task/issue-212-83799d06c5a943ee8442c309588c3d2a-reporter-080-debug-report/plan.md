<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Umsetzungsplan: Issue #212 — Tombstone-Merksatz gegen ungelesene Re-Importe gelöschter Artikel

## Übersicht

Die Retention-Bereinigung löscht gelesene Artikel und entfernt damit den einzigen Dedup-Anker (`items.guid_or_hash`). Liefert ein ruhender Feed dieselben Artikel weiter aus, legt `FeedSyncService.CollectNewItems` sie als neue ungelesene Einträge an. Umgesetzt wird ein Tombstone-Merksatz (neue Tabelle `item_tombstones`), der die `GuidOrHash`-Schlüssel automatisch gelöschter Artikel konserviert; die Dedup-Menge `knownKeys` wird um diese Schlüssel erweitert und der Merksatz beim erfolgreichen Sync auf weiter ausgelieferte Schlüssel beschnitten.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Dedup-Entscheidung pro `SyndicationItem` in `FeedSyncService.CollectNewItems` (`src/Reporter.Core/Services/FeedSyncService.cs:279-380`); zweite Einheit: `RetentionCleanupService.CleanupAsync` über die Löschpfade `ItemRepository.DeleteExpiredAsync`/`DeleteRangeAsync` |
| Auslösende Ereignisse | Alle Sync-Pfade über `IFeedSyncService.SyncFeedAsync`/`SyncAllAsync` (AutoRefresh-Timer, Start-Abruf, iOS-Hintergrundabgleich, Pull-to-Refresh, Feeddetail-Einzelabruf); `App.OnStart` → `IRetentionCleanupService.CleanupAsync` |
| Erwartete Wirkung | Erneut ausgelieferter, zuvor automatisch gelöschter Artikel wird übersprungen: keine `items`-Zeile, kein Ungelesen-Eintrag/Zähler, keine `NotifyNewItemsAsync`-Benachrichtigung, Zählung als `0 new` im `SyncLog` (sichtbar als `, N suppressed`-Suffix) |
| Umgang mit fehlenden Objekten | `item_tombstones`-Merksatz: **erzeugen** (EF-Core-Migration; Bestandsinstallationen starten leer). Tombstones eines gelöschten Feeds: **verwerfen** per `ON DELETE CASCADE` auf `feed_id` (Muster `items`/`keywords`). Tombstone, dessen Schlüssel der Feed beim erfolgreichen Abruf nicht mehr ausliefert: **verwerfen** (Prune im Sync) |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine nachträgliche Korrektur bereits erfolgter Fehl-Reimporte (beim Kunden bereits wieder eingespielte ungelesene Artikel bleiben bestehen) | Anwender liest sie erneut; ein heuristischer Aufräumlauf (z. B. ungelesene Artikel jenseits der Frist) würde falsch-positive Treffer riskieren | bestätigt (2026-11-29) |
| 2 | Keine Änderung an der Frist-Semantik (`Settings.RetentionDays`, Stichtag `ReadAt ?? PublishedAt`), an der Keyword-Löschregel oder an der `IsSavedForLater`-Löschinvariante | Der Fehler liegt im verlorenen Dedup-Anker, nicht in den Löschregeln | bestätigt (2026-11-29) |
| 3 | Keine Behandlung geänderter `<guid>`-/Permalink-Werte; `NormalizeGuidOrHash` bleibt unverändert | Hypothese 2 des Issues wurde anwenderseitig entkräftet; geändertes `guid` bleibt fachlich „neuer Artikel" | bestätigt (2026-11-29) |
| 4 | Keine UI-Änderung (kein Schalter, keine Anzeige, keine Einstellungsmigration) | Schutzverhalten fest verdrahtet, analog zur nicht abschaltbaren `IsSavedForLater`-Ausnahme | bestätigt (2026-11-29) |
| 5 | Keine Wiederherstellung gelöschter Artikelinhalte/Bilder | Betroffen ist nur die Ungelesen-/Duplikat-Wirkung des Reimports | bestätigt (2026-11-29) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|------------------|------------|
| Ablageort der Tombstone-Aufzeichnung | In den Löschmethoden des `ItemRepository` (`DeleteExpiredAsync`, `DeleteRangeAsync`), nicht orchestriert im `RetentionCleanupService` | Die Schlüsselkonservierung gehört untrennbar zur Löschung; jeder jetzige und künftige Aufrufer der automatischen Löschpfade ist automatisch abgedeckt, ohne dass Orchestrierungslogik dupliziert wird |
| Vertrag für den Merksatz | Erweiterung von `IItemRepository` statt neuem `IItemTombstoneRepository` | Tombstones sind Bestandteil des Item-Aggregats (gleicher Schlüsselbegriff `guid_or_hash`, gleiche Feed-Kaskade); es gibt keinen zweiten Verantwortungsbereich — ein eigenes Repository wäre nur eine zweite Fassade auf dieselbe Tabelle |
| Semantik des Tombstone-Treffers | Verwerfen: der erneut ausgelieferte Artikel wird übersprungen, nicht als gelesen reimportiert | Einfachste Erfüllung des Erwartbilds („erscheint nicht wieder als ungelesener Eintrag"); ein gelesen-Reimport müsste den Lesezustand am Tombstone mitschreiben und würde den Artikel bis zur nächsten Frist sichtbar halten |
| Lebensdauer des Merksatzes | Prune im erfolgreichen Sync: Tombstones entfernen, deren `GuidOrHash` im aktuellen Feed-Dokument nicht mehr ausgeliefert wird | Begrenzt das Wachstum ohne Zeitgrenze; eine Zeitgrenze würde den eigentlichen Bug-Fall (ruhender Feed liefert alte Artikel dauerhaft aus) nach Ablauf wieder aufbrechen |
| Konfliktbehandlung beim Tombstone-Insert | Vorab-Filter gegen vorhandene `(feed_id, guid_or_hash)`-Schlüssel, Unique-Index als Backstop | EF-idiomatisch (kein rohes `INSERT OR IGNORE` nötig); die App ist Single-Writer, ein Rest-Rennen würde über den Unique-Index auffällig statt still doppelt schreiben |
| Domänenmodell-Pendant | Kein `Reporter.Core.Models`-Typ — Schlüssel werden als `IReadOnlySet<string>` durchgereicht | Der Tombstone ist ein reines Persistenz-/Dedup-Artefakt; kein Domänenverhalten hängt an ihm |

## Programmabläufe

### Tombstone-Aufzeichnung im Start-Aufräumlauf

1. `App.OnStart` → `CleanupRetainedDataAsync` → `RetentionCleanupService.CleanupAsync` (unverändert).
2. `CleanupAsync` ruft `IItemRepository.DeleteExpiredAsync(cutoff)` (Stichtag `ReadAt ?? PublishedAt`, Invarianten `IsRead`/`!IsSavedForLater` unverändert).
3. `DeleteExpiredAsync` liest vor dem Löschen statt nur der IDs nun die Tripel `(Id, FeedId, GuidOrHash)` der löschbaren Zeilen.
4. Interner Helfer `RecordTombstonesAsync` lädt die bereits vorhandenen `guid_or_hash`-Schlüssel der betroffenen `feed_id`s aus `item_tombstones` und fügt nur fehlende Paare mit `DeletedAt = UtcNow` ein (`context.ItemTombstones.AddRange` + `SaveChangesAsync`).
5. Danach unverändert: `ExecuteDeleteAsync` auf die IDs + `IItemContentStore.DeleteRangeAsync`.
6. Keyword-Regel: `GetExpiredKeywordCandidatesAsync` → `DeleteRangeAsync(matchedIds)` liest analog die `(FeedId, GuidOrHash)`-Paare der übergebenen IDs, ruft `RecordTombstonesAsync`, dann Löschung + Content-Bereinigung.

Beteiligte Klassen/Komponenten: `RetentionCleanupService`, `IItemRepository`, `ItemRepository`, `ReporterDbContext`, `ItemTombstone`, `IItemContentStore`

### Dedup mit Tombstone-Merksatz im Feed-Sync

1. Ein Sync-Auslöser (`AutoRefreshService`, `ScheduledSyncRunner`, `UnreadViewModel.RefreshAsync`, `FeedsViewModel.RefreshAllAsync`, `FeedDetailViewModel.RefreshAsync`) ruft `IFeedSyncService.SyncFeedAsync`/`SyncAllAsync` → `RunSyncAsync` (unverändert).
2. `RunSyncAsync` lädt nach `_itemRepository.GetByFeedAsync(feed.Id)` zusätzlich `tombstoneKeys` über `IItemRepository.GetTombstoneKeysAsync(feed.Id)` (`IReadOnlySet<string>` der `guid_or_hash`-Werte des Feeds).
3. `CollectContext` erhält das neue Feld `TombstoneKeys`; `CollectNewItems` bildet `knownKeys` als Vereinigung aus `ExistingItems.GuidOrHash` und `TombstoneKeys` und sammelt jeden berechneten `guidOrHash` zusätzlich in `deliveredKeys`.
4. Schlägt `knownKeys.Add(guidOrHash)` fehl, verzweigt wie bisher in die Backfill-Pfade; zusätzlich: gehört der Schlüssel nicht zu einem Bestandsitem (`existingKeys`-Vergleich), wird er in `suppressedKeys` gezählt (Tombstone-Treffer — kein Insert, kein `NewItems`-Eintrag, keine Benachrichtigung).
5. `CollectResult` liefert zusätzlich `SuppressedCount` und `DeliveredKeys`.
6. `RunSyncAsync` ruft nach erfolgreichem `CollectNewItems` bei nicht-leerem `tombstoneKeys` `IItemRepository.PruneTombstonesAsync(feed.Id, deliveredKeys)` auf: `ExecuteDeleteAsync` auf `item_tombstones`-Zeilen des Feeds, deren `guid_or_hash` nicht in `deliveredKeys` liegt. Schlug der Abruf/Parse fehl, wird der Ablauf vorher abgebrochen — kein Prune.
7. `SyncLog.Message` erhält nach dem bestehenden `, K filtered`-Suffix bei `SuppressedCount > 0` das Suffix `, N suppressed`; `DetermineHealth`, `UpdateFeedHealthAsync`, `UpdateLogAsync`, `NotifyNewItemsAsync` bleiben unverändert — unterdrückte Treffer zählen nicht als `newItems`.

Beteiligte Klassen/Komponenten: `FeedSyncService` (`RunSyncAsync`, `CollectNewItems`, `CollectContext`, `CollectResult`), `IItemRepository`, `ItemRepository`, `SyncLog`, `INotificationService`

### Feed-Löschung mit Tombstone-Kaskade

1. `FeedRepository.DeleteAsync` entfernt den Feed wie bisher; `item_tombstones`-Zeilen gehen per `ON DELETE CASCADE` auf `feed_id` mit (kein Repository-Code — Muster `items`/`keywords` aus `ReporterDbContext.cs:119`/`:131`).
2. Wird dieselbe Feed-URL später neu abonniert, beginnt der neue Feed ohne Merksatz: erneut ausgelieferte Artikel erscheinen regulär als neue ungelesene Einträge.

Beteiligte Klassen/Komponenten: `FeedRepository`, `ReporterDbContext`, `ItemTombstone`

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `ItemTombstone` | Entität (`src/Reporter.Data/Entities/ItemTombstone.cs`) | Merksatz gelöschter Artikel-Schlüssel: `Id` (`Guid`, PK), `FeedId` (`Guid`, erforderlich), `GuidOrHash` (`string`, max. 500, erforderlich), `DeletedAt` (`DateTime`, erforderlich), `Feed` (Navigation) |
| `AddItemTombstones` | EF-Core-Migration (`src/Reporter.Data/Migrations/`) | Tabelle `item_tombstones` mit Spalten `id`, `feed_id`, `guid_or_hash`, `deleted_at`; Unique-Index `(feed_id, guid_or_hash)`; FK `feed_id` → `feeds.id` `ON DELETE CASCADE`; Snapshot-Aktualisierung `ReporterDbContextModelSnapshot` |
| `RetentionTombstoneTests_E2E` | Testklasse (`src/Reporter.Tests/RetentionTombstoneTests_E2E.cs`) | In-Proc-End-to-End-Nachweis des Gesamtablaufs (Muster `KeywordFilterTests_E2E`) |
| `RetentionCleanupE2ETests` | Testklasse (`src/Reporter.E2ETests/RetentionCleanupE2ETests.cs`) | FlaUI-E2E mit eigener App-Instanz (Muster `DemoSeedTests`): App-Start-Cleanup → UI-Refresh → kein Reimport |

## Änderungen an bestehenden Klassen

### `ReporterDbContext` (DbContext)

- **Neue Eigenschaften:** `ItemTombstones` (`DbSet<ItemTombstone>`)
- **Geänderte Methoden:** `OnModelCreating` — Aufruf der neuen `ConfigureItemTombstone`
- **Neue Methoden:** `ConfigureItemTombstone` — Mapping `item_tombstones`, Spalten `id`/`feed_id`/`guid_or_hash` (max. 500, required)/`deleted_at` (required), Unique-Index `(FeedId, GuidOrHash)`, FK `FeedId` → `feeds.id` `OnDelete(Cascade)`

### `IItemRepository` (Interface)

- **Neue Methoden:** `GetTombstoneKeysAsync(Guid feedId, CancellationToken)` — liefert `IReadOnlySet<string>` der Tombstone-`guid_or_hash`-Schlüssel des Feeds; `PruneTombstonesAsync(Guid feedId, IReadOnlySet<string> deliveredKeys, CancellationToken)` — entfernt Tombstones des Feeds, deren Schlüssel nicht in `deliveredKeys` liegt, Rückgabe `Task<int>` (Anzahl)
- **Geänderte Methoden (Verhalten, Signatur stabil):** `DeleteExpiredAsync`, `DeleteRangeAsync` — konservieren die `(feed_id, guid_or_hash)`-Schlüssel gelöschter Zeilen vor der Löschung im Merksatz (Dokumentationskommentare entsprechend erweitern)

### `ItemRepository` (Klasse)

- **Neue Methoden:** `GetTombstoneKeysAsync` — `AsNoTracking`-Abfrage der `guid_or_hash`-Werte des Feeds als `HashSet<string>` (`StringComparer.Ordinal`); `PruneTombstonesAsync` — `ExecuteDeleteAsync` auf `FeedId == feedId && !deliveredKeys.Contains(GuidOrHash)`; `RecordTombstonesAsync` (private) — liest vorhandene Tombstone-Schlüssel der betroffenen `FeedId`s und fügt fehlende `(FeedId, GuidOrHash, DeletedAt = UtcNow)`-Zeilen ein
- **Geänderte Methoden:** `DeleteExpiredAsync` — der vorhandene Select liefert Tripel `(Id, FeedId, GuidOrHash)` statt nur IDs, Aufruf `RecordTombstonesAsync` vor `ExecuteDeleteAsync`; `DeleteRangeAsync` — vor der Löschung `(FeedId, GuidOrHash)` der übergebenen IDs lesen + `RecordTombstonesAsync`; `DeleteAsync` — unverändert, **kein** Tombstone (expliziter Einzellöschpfad ohne produktiven Aufrufer)

### `FeedSyncService` (Klasse)

- **Geänderte Methoden:** `RunSyncAsync` — lädt `tombstoneKeys` über `GetTombstoneKeysAsync`, reichert `CollectContext` an, ruft `PruneTombstonesAsync` nach erfolgreicher Kollektion, baut `, N suppressed`-Suffix in die `SyncLog.Message` ein; `CollectNewItems` — `knownKeys` aus Bestandsitems ∪ `TombstoneKeys`, `deliveredKeys`-Sammlung pro Feed-Item, `suppressedKeys`-Zählung bei Tombstone-Treffern ohne Bestandsitem
- **Geänderte Records:** `CollectContext` — neues Feld `TombstoneKeys` (`IReadOnlySet<string>`); `CollectResult` — neue Felder `SuppressedCount` (`int`), `DeliveredKeys` (`IReadOnlySet<string>`)

### `DelegatingItemRepository` (Test-Double)

- **Neue Methoden:** `GetTombstoneKeysAsync`, `PruneTombstonesAsync` — virtuelle Delegation an `_inner` (Pflicht für Kompilierung aller abgeleiteten Test-Doubles)

### `FeedDbAssertions` (E2E-Hilfsklasse)

- **Geänderte Methoden:** `DeleteAllFeedsAsync` — das explizite Cleanup-Statement um `DELETE FROM item_tombstones` erweitern (es setzt bewusst nicht auf die FK-Kaskade, Tombstones würden sonst zurückbleiben)
- **Neue Methoden:** `MarkAllItemsExpiredReadAsync(databasePath)` — `UPDATE items SET is_read = 1, read_at = <Stichtag jenseits retention_days>` über `ExecuteWriteWithRetryAsync`, um den Retention-Löschkandidaten herzustellen

## Datenbankmigrationen

| Migrationsname | Betroffene Tabellen/Spalten | Beschreibung der Änderung |
|----------------|----------------------------|---------------------------|
| `AddItemTombstones` | neue Tabelle `item_tombstones` (`id`, `feed_id`, `guid_or_hash`, `deleted_at`) | Scaffold über `dotnet ef migrations add AddItemTombstones --project src/Reporter.Data --startup-project src/Reporter.Data --context ReporterDbContext` (`dotnet-ef` 11.0.0 via Repo-`dotnet-tools.json`, `Microsoft.EntityFrameworkCore.Design` vorhanden); Unique-Index `(feed_id, guid_or_hash)`, FK-Kaskade auf `feeds.id`; `ReporterDbContextModelSnapshot` aktualisieren und generierte Migration gegen `ConfigureItemTombstone` prüfen |

## Validierungsregeln

Keine. Es entsteht keine neue Benutzer- oder Schnittstelleneingabe; `guid_or_hash` ist intern erzeugt und durch `NormalizeGuidOrHash` auf ≤ 500 Zeichen begrenzt (deckt die Spaltenlänge ab).

## Konfigurationsänderungen

Keine — das Schutzverhalten ist fest verdrahtet; `Settings.RetentionDays` bleibt die einzige wirksame Einstellung.

## Seiteneffekte und Risiken

- **Feed-Gesundheitsstatus:** Unterdrückte Re-Lieferungen zählen nicht als `newItems` — für ruhende Feeds bleibt die Warnung `NoRecentItems` dauerhaft bestehen statt fälschlich nach OK zu kippen. Das ist die konsistente Semantik (die Warnung→OK-Umschaltung im Debug-Report war Symptom des Fehlers), ändert aber das vom Kunden beobachtete Statusverhalten.
- **`SyncLog.Message`-Format:** Neues optionales Suffix `, N suppressed`. Die Nachricht wird nur angezeigt, nicht geparst — kein Bruch für Verbraucher.
- **E2E-Testdaten:** Ohne die `FeedDbAssertions.DeleteAllFeedsAsync`-Erweiterung verblieben Tombstone-Leichen zwischen E2E-Tests.
- **Bestands-Fehl-Reimporte:** Bereits fälschlich als ungelesen eingespielte Artikel bleiben unberührt (Scope-Ausschluss 1) — der Anwender muss sie einmalig erneut lesen.
- **Prune-Restfall:** Liefert ein Feed einen gelöschten Schlüssel zeitweise nicht aus, wird der Tombstone entfernt; kehrt der Artikel später zurück, entsteht wieder ein ungelesener Eintrag. Fachlich vertretbar — der Anker ist dann nicht mehr unterscheidbar von einem echten Neuzugang.
- **`items`-Unique-Index:** Unverändert; Tombstones und Bestandsitems können denselben `(feed_id, guid_or_hash)`-Schlüssel nicht gleichzeitig belegen (Unterdrückung verhindert Re-Insert).

## Umsetzungsreihenfolge

1. **Entität `ItemTombstone` + `ReporterDbContext`-Mapping + EF-Migration `AddItemTombstones`**
   - Voraussetzungen: `dotnet-ef` 11.0.0 über Repo-`dotnet-tools.json` (vorhanden), `Microsoft.EntityFrameworkCore.Design`-Referenz in `Reporter.Data.csproj` (vorhanden), `ReporterDbContextFactory` als Design-Time-Factory (vorhanden)
   - Beschreibung: Entität anlegen, `ConfigureItemTombstone` nach `ConfigureItem`-/`ConfigureKeyword`-Muster, `DbSet` registrieren, Migration scaffolden und Snapshot prüfen

2. **`IItemRepository` erweitern und `ItemRepository` implementieren**
   - Voraussetzungen: Schritt 1 (Tabelle und Entität vorhanden)
   - Beschreibung: `GetTombstoneKeysAsync`, `PruneTombstonesAsync`, privates `RecordTombstonesAsync`; Tombstone-Aufzeichnung in `DeleteExpiredAsync` und `DeleteRangeAsync`; Interface-Kommentare ergänzen

3. **`DelegatingItemRepository` um die neuen Interface-Mitglieder ergänzen**
   - Voraussetzungen: Schritt 2 (Interface-Signatur festgelegt)
   - Beschreibung: Zwei virtuelle Delegationsmethoden; alle abgeleiteten Test-Doubles (`CountingCandidatesItemRepository`, `FailingItemRepository`, `CountingItemRepository` u. a.) kompilieren damit unverändert weiter

4. **`FeedSyncService` anpassen**
   - Voraussetzungen: Schritt 2 (Repository-Methoden verfügbar)
   - Beschreibung: `CollectContext`/`CollectResult` erweitern, `tombstoneKeys` laden, `knownKeys`-Vereinigung, `deliveredKeys`/`suppressedKeys`, `PruneTombstonesAsync`-Aufruf, `, N suppressed`-Logsuffix

5. **E2E-Hilfsinfrastruktur erweitern**
   - Voraussetzungen: Schritt 1 (Tabelle existiert im Schema)
   - Beschreibung: `FeedDbAssertions.DeleteAllFeedsAsync` um `item_tombstones` erweitern, `MarkAllItemsExpiredReadAsync` als Write-Helfer ergänzen

6. **Unit-/Integrationstests schreiben**
   - Voraussetzungen: Schritte 2–4
   - Beschreibung: `ItemRepositoryTests` (Tombstone-Aufzeichnung beider Pfade, Dedup über Unique-Index, `GetTombstoneKeysAsync`, `PruneTombstonesAsync`, `DeleteAsync` ohne Tombstone), `RetentionCleanupServiceTests` (beide Regeln), `FeedRepositoryTests` (Kaskade), `ReporterDbContextTests_Schema`/`_Persistence` (Mapping/Roundtrip), `FeedSyncServiceTests` (Unterdrückung, Log-Suffix, keine Notification, Prune)

7. **In-Proc-E2E-Test `RetentionTombstoneTests_E2E`**
   - Voraussetzungen: Schritte 2–4
   - Beschreibung: Nach `KeywordFilterTests_E2E`-Muster: Seed → `RetentionCleanupService.CleanupAsync` → Re-Sync → Ungelesen-Liste/`SyncLog`-Assertions

8. **FlaUI-E2E-Test `RetentionCleanupE2ETests`**
   - Voraussetzungen: Schritte 5 und 7; lokaler Debug-Build der App (`scripts/Run-E2ETests.ps1`-Voraussetzung)
   - Beschreibung: Eigene App-Instanz gegen temp-DB (Muster `DemoSeedTests`): Feed abonnieren → Items abwarten → per SQL `is_read`/`read_at` zurückdatieren → App beenden und mit gleichem `REPORTER_DB_PATH` neu starten (Start-Cleanup läuft) → Feeddetail-Refresh per UI → DB-/UI-Assertions auf kein Reimport

9. **Statische Prüfungen und Testläufe**
   - Voraussetzungen: Schritte 1–8
   - Beschreibung: `.\scripts\Run-StaticChecks.ps1` (muss Exit-Code 0 melden), `dotnet test src/Reporter.Tests` beide Lanes, FlaUI-Lauf für den neuen Test

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `DeleteExpiredAsync_RecordsTombstoneKeys` | `ItemRepositoryTests` | Gelöschte abgelaufene Artikel hinterlassen `(feed_id, guid_or_hash)`-Tombstones |
| `DeleteExpiredAsync_SkipsExistingTombstoneKeys` | `ItemRepositoryTests` | Wiederholte Löschung erzeugt keine Doppeltes (Unique-Index / Vorab-Filter) |
| `DeleteRangeAsync_RecordsTombstoneKeys` | `ItemRepositoryTests` | Keyword-Löschpfad schreibt Tombstones |
| `DeleteAsync_DoesNotRecordTombstone` | `ItemRepositoryTests` | Einzellöschpfad bleibt tombstone-frei |
| `GetTombstoneKeysAsync_ReturnsOnlyFeedKeys` | `ItemRepositoryTests` | Feed-Scoping der Schlüsselabfrage |
| `PruneTombstonesAsync_RemovesUndeliveredKeys_KeepsDelivered` | `ItemRepositoryTests` | Prune-Semantik |
| `CleanupAsync_ExpiredItems_RecordTombstones` | `RetentionCleanupServiceTests` | Fristregel hinterlässt Merksatz |
| `CleanupAsync_KeywordMatchedItems_RecordTombstones` | `RetentionCleanupServiceTests` | Keyword-Regel hinterlässt Merksatz |
| `DeleteAsync_RemovesItemTombstones` | `FeedRepositoryTests` | FK-Kaskade beim Feed-Löschen |
| `ItemTombstone_MappedToExpectedTable` | `ReporterDbContextTests_Schema` | Tabellen-/Spalten-/Index-Mapping |
| `ItemTombstone_PersistRoundtrip` / `_UniqueIndex_Enforced` | `ReporterDbContextTests_Persistence` | Persistenz und Eindeutigkeit |
| `SyncFeedAsync_AfterRetentionDelete_DoesNotReimport` | `FeedSyncServiceTests` | Re-Sync nach Löschung: 0 neue Items, keine ungelesenen Einträge |
| `SyncFeedAsync_TombstoneHit_DoesNotNotify` | `FeedSyncServiceTests` | `NotifyNewItemsAsync` wird nicht aufgerufen |
| `SyncFeedAsync_TombstoneHit_LogsSuppressed` | `FeedSyncServiceTests` | `SyncLog.Message` enthält `, N suppressed` und `0 new` |
| `SyncFeedAsync_PrunesTombstone_WhenFeedDropsKey` | `FeedSyncServiceTests` | Merksatz-Beschnitt bei nicht mehr geliefertem Schlüssel |
| `SyncFeedAsync_TombstoneHit_KeepsNoRecentItemsWarning` | `FeedSyncServiceTests` | `newItems` bleibt 0 → Warnung des ruhenden Feeds bleibt |
| `E2E_CleanupThenResync_NoUnreadReimport` | `RetentionTombstoneTests_E2E` (neu) | Gesamtablauf Cleanup → Re-Sync → Ungelesen-Liste bleibt leer (Muster `KeywordFilterTests_E2E`) |
| `RetentionCleanup_DeletedItems_NotReimported` | `RetentionCleanupE2ETests` (neu, FlaUI) | Zwei App-Starts über dieselbe DB: Cleanup beim zweiten Start → UI-Refresh → kein Reimport in Items/Unread |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `DelegatingItemRepository` (Test-Double) | Neue `IItemRepository`-Mitglieder müssen delegiert werden — ohne Erweiterung kompilieren alle abgeleiteten Doubles nicht |
| `FeedDbAssertions.DeleteAllFeedsAsync` | Explizites Multi-Statement-Cleanup muss `item_tombstones` miträumen, sonst verbleiben Testdaten-Leichen |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | App-Start löscht abgelaufene gelesene Artikel → erneuter Feed-Abruf über UI (Feeddetail-Refresh) → gelöschte Artikel tauchen nicht wieder als ungelesen auf | `src/Reporter.E2ETests/RetentionCleanupE2ETests.cs` | Szenario 1 (Happy Path) | Der eigentliche Benutzerfluss (Start-Cleanup → Sync → sichtbare Ungelesen-Wirkung) läuft über App-Start und UI-Aktion; nur ein Prozess-E2E über zwei App-Starts auf derselben DB deckt den gesamten Weg vom Auslöser zur sichtbaren Wirkung ab (Muster: `DemoSeedTests` mit eigener Instanz, `FeedDbAssertions` für SQL-Seeding/Assertions) |
| Pflicht | In-Proc-Gesamtpfad Cleanup → Re-Sync → Ungelesen-Liste/`SyncLog` | `src/Reporter.Tests/RetentionTombstoneTests_E2E.cs` | Szenario 1, 3 | Stabiler, CI-fähiger Nachweis derselben fachlichen Kette ohne UI (Muster `KeywordFilterTests_E2E`) |

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `FeedDbAssertions.DeleteAllFeedsAsync` (Hilfsmethode, kein Test) | `item_tombstones` muss ins explizite Cleanup-Statement |

Hinweis: Die FlaUI-Suite hat im Baseline-Lauf 22/39 umgebungsabhängige Fehlschläge (App-Prozess beendet sich mittendrin); der neue Test folgt dem eigenständigen `DemoSeedTests`-Muster und ist bei Laufproblemen als Suite-Risiko zu behandeln, nicht als Produktbefund.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: gelöschter Artikel wird erneut ausgeliefert | `App.OnStart` → `CleanupAsync`, danach manueller/Auto-Sync | Feed abonniert; gelesene Artikel mit `read_at`/`published_at` jenseits `RetentionDays`; `item_tombstones` nach Migration leer | Start-Cleanup löscht Items + schreibt Tombstones → Sync liefert dieselben Artikel erneut aus → `CollectNewItems` unterdrückt | `items` bleibt leer für diese Artikel, Ungelesen-Zähler unverändert, keine Benachrichtigung, `SyncLog` „N items, 0 new, K suppressed", `FeedHealth` bleibt `Warning` (`NoRecentItems`) | `RetentionCleanupE2ETests` (FlaUI) + `RetentionTombstoneTests_E2E` + `FeedSyncServiceTests` |
| 2 | Bestandsinstallation ohne Merksatz | Migration beim App-Start | Bestands-DB ohne `item_tombstones`; bereits erfolgte Fehl-Reimporte vorhanden | Migration legt leere Tabelle an; bestehende ungelesene Fehl-Reimports bleiben | App startet normal; keine Datenkorrektur (Ausschluss 1); ab dem ersten Cleanup greift der Schutz | Migrationstest/`ReporterDbContextTests` + reale Abnahme |
| 3 | Keyword-Löschregel erzeugt Tombstones | `CleanupAsync` mit konfiguriertem Schlagwort | Gelesener abgelaufener Artikel matcht Schlagwort; Schlagwort wird später entfernt | `DeleteRangeAsync` schreibt Tombstone → Re-Sync → Unterdrückung | Artikel kehrt auch nach Schlagwort-Entfernung nicht als ungelesen zurück | `RetentionCleanupServiceTests` + `FeedSyncServiceTests` |
| 4 | Feed gelöscht und neu abonniert | Benutzer löscht Feed, abonniert dieselbe URL neu | Feed mit Tombstones | `FeedRepository.DeleteAsync` → FK-Kaskade entfernt Tombstones → neuer Feed, erster Sync | Artikel erscheinen regulär als neue ungelesene Einträge (Merksatz verworfen) | `FeedRepositoryTests.DeleteAsync_RemovesItemTombstones` |
| 5 | Tombstone-Prune bei nicht mehr geliefertem Schlüssel | Erfolgreicher Sync nach Löschung | Tombstone zu Schlüssel K; Feed-Dokument enthält K nicht mehr | `CollectNewItems` sammelt `deliveredKeys` → `PruneTombstonesAsync` entfernt K | Merksatz bleibt beschnitten; kein sichtbarer Effekt solange K nicht wiederkehrt; Restfall dokumentiert | `FeedSyncServiceTests.SyncFeedAsync_PrunesTombstone_WhenFeedDropsKey` |
| 6 | Abruffehler während des Syncs | HTTP-/Parse-Fehler | Tombstones vorhanden | `RunSyncAsync` bricht vor `CollectNewItems` ab | Kein Prune, Tombstones bleiben vollständig erhalten; Fehler-Health/Log wie bisher | `FeedSyncServiceTests` (Fehlerpfad bleibt grün) |

## Offene Punkte

Alle Punkte wurden dem Anwender vorgelegt und am 2026-11-29 bestätigt („die Empfehlungen passen für mich") — Umsetzung jeweils wie empfohlen.

| # | Offener Punkt | Empfohlener Vorschlag | Entscheidung |
|---|---------------|----------------------|--------------|
| 1 | Tombstone-Treffer verwerfen oder als gelesen reimportieren? | Verwerfen (Plan setzt das um): erfüllt das Erwartbild „nie wieder ungelesen" ohne Zustands-Mitschrieb; Restauration nur aufgreifen, wenn der Anwender die Artikel weiterhin sichtbar wünscht | bestätigt (2026-11-29) |
| 2 | Merksatz-Lebensdauer: unbegrenzt, zeitbegrenzt oder Prune im Sync? | Prune im erfolgreichen Sync über `deliveredKeys` (Plan setzt das um): begrenzt Wachstum; Zeitgrenzen würden ruhende Feeds (der Fehlerfall) nach Ablauf wieder reimportieren | bestätigt (2026-11-29) |
| 3 | Gilt die Aufzeichnung nur für `DeleteExpiredAsync` oder auch `DeleteRangeAsync`/`DeleteAsync`? | Beide automatischen Pfade (`DeleteExpiredAsync` + `DeleteRangeAsync`, Plan setzt das um); `DeleteAsync` ohne Tombstone — kein produktiver Aufrufer, explizites Löschen soll einen späteren Reimport nicht dauerhaft unterdrücken | bestätigt (2026-11-29) |
| 4 | `, N suppressed`-Suffix im `SyncLog.Message`/Debug-Log sichtbar machen? | Ja (Plan setzt das um): deckt sich mit dem `, K filtered`-Muster und macht die Unterdrückung im Debug-Report nachvollziehbar | bestätigt (2026-11-29) |
| 5 | Sollen unterdrückte Re-Lieferungen die `NoRecentItems`-Warnung aufheben? | Nein — `newItems` bleibt 0, `DetermineHealth` unverändert (Plan setzt das um); die Warnung für ruhende Feeds bleibt dauerhaft, was der fachlich konsistenten Semantik entspricht | bestätigt (2026-11-29) |
| 6 | Bestandsschaden: genügt „erneut lesen" oder einmalige Bereinigung falsch reimportierter Ungelesener? | Erneut lesen genügt (Scope-Ausschluss 1): eine Heuristik über `PublishedAt` jenseits der Frist würde regelmäßig falsch-positive Treffer bei Feeds erzeugen, die alte Artikel neu ausliefern | bestätigt (2026-11-29) |
