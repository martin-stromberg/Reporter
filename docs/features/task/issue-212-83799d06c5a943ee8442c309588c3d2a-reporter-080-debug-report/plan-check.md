<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Erneut ausgelieferter, zuvor automatisch gelöschter Artikel erscheint nicht wieder als ungelesener Eintrag (kein `items`-Insert, Ungelesen-Liste/-Zähler unverändert) | `knownKeys` = Bestandsitems ∪ `TombstoneKeys` in `CollectNewItems`; Tombstone-Treffer überspringen Insert (Programmablauf „Dedup mit Tombstone-Merksatz", Schritte 2–4) | `FeedSyncServiceTests.SyncFeedAsync_AfterRetentionDelete_DoesNotReimport`, `RetentionTombstoneTests_E2E`, `RetentionCleanupE2ETests` (FlaUI) | Abgedeckt |
| Keine Neue-Artikel-Benachrichtigung bei Tombstone-Treffer | Unterdrückte Treffer landen nicht in `NewItems`; `NotifyNewItemsAsync` bleibt unverändert und läuft nur bei `NewItems.Count > 0` | `FeedSyncServiceTests.SyncFeedAsync_TombstoneHit_DoesNotNotify`; bestehender `SyncFeedAsync_NoNewItems_DoesNotNotify` bleibt grün | Abgedeckt |
| Artikel zählt im `SyncLog` nicht als „new" | `suppressedKeys`-Zählung getrennt von `NewItems`; `SyncLog.Message` erhält `, N suppressed`-Suffix bei `0 new` | `FeedSyncServiceTests.SyncFeedAsync_TombstoneHit_LogsSuppressed` | Abgedeckt |
| Bereits gelesene Artikel bleiben fachlich gelesen | Durch Verwerfen-Semantik entsteht gar kein neuer Eintrag; kein Reimport-Pfad, der `IsRead` anfassen müsste (Designentscheidung „Verwerfen", bestätigt) | Indirekt über `SyncFeedAsync_AfterRetentionDelete_DoesNotReimport` (kein Item ⇒ kein Status) | Abgedeckt |
| Tombstone-Merksatz neu erzeugen (EF-Core-Migration, Bestandsinstallationen starten leer, Fehl-Reimporte unberührt) | Entität `ItemTombstone`, `ConfigureItemTombstone`, Migration `AddItemTombstones` inkl. Snapshot; Akzeptanzszenario 2 (Bestandsinstallation) | `ReporterDbContextTests_Schema.ItemTombstone_MappedToExpectedTable`, `…_Persistence.ItemTombstone_PersistRoundtrip`/`_UniqueIndex_Enforced`; Szenario 2 verweist auf Migrationstest + reale Abnahme | Abgedeckt |
| Tombstones eines gelöschten Feeds verwerfen (FK-Kaskade auf `feed_id`, Muster `items`/`keywords`) | FK `feed_id` → `feeds.id` `ON DELETE CASCADE` in `ConfigureItemTombstone`/Migration; Programmablauf „Feed-Löschung mit Tombstone-Kaskade" | `FeedRepositoryTests.DeleteAsync_RemovesItemTombstones` | Abgedeckt |
| Tombstone-Aufzeichnung in beiden automatischen Löschpfaden (`DeleteExpiredAsync` + `DeleteRangeAsync`) | Tripel `(Id, FeedId, GuidOrHash)` vor dem Löschen lesen + privates `RecordTombstonesAsync` mit Vorab-Filter gegen vorhandene Schlüssel (Unique-Index als Backstop) | `ItemRepositoryTests.DeleteExpiredAsync_RecordsTombstoneKeys`/`_SkipsExistingTombstoneKeys`, `DeleteRangeAsync_RecordsTombstoneKeys`, `RetentionCleanupServiceTests.CleanupAsync_ExpiredItems_RecordTombstones`/`_KeywordMatchedItems_RecordTombstones` | Abgedeckt |
| `DeleteAsync(Guid)` (Einzellöschpfad) schreibt keinen Tombstone | Explizit festgelegt: unverändert, kein produktiver Aufrufer (bestätigte Entscheidung, Offener Punkt 3) | `ItemRepositoryTests.DeleteAsync_DoesNotRecordTombstone` | Abgedeckt |
| Merksatz-Lebensdauer: Prune bei nicht mehr ausgeliefertem Schlüssel | `PruneTombstonesAsync(feedId, deliveredKeys)` nach erfolgreichem `CollectNewItems`; bei Abruf-/Parsefehler kein Prune | `ItemRepositoryTests.PruneTombstonesAsync_RemovesUndeliveredKeys_KeepsDelivered`, `FeedSyncServiceTests.SyncFeedAsync_PrunesTombstone_WhenFeedDropsKey`, Szenario 6 (Abruffehler) | Abgedeckt |
| `NoRecentItems`-Warnung ruhender Feeds bleibt bestehen (`newItems` = 0 bei Unterdrückung) | Unterdrückte Treffer zählen nicht als `newItems`; `DetermineHealth` unverändert (Seiteneffekt benannt und bestätigt) | `FeedSyncServiceTests.SyncFeedAsync_TombstoneHit_KeepsNoRecentItemsWarning` | Abgedeckt |
| Scope-Ausschluss: keine nachträgliche Korrektur von Fehl-Reimporten | Ausschluss 1, bestätigt; Szenario 2 beschreibt unveränderte Bestandsdaten | Szenario 2 (Migration legt nur leere Tabelle an) | Abgedeckt |
| Scope-Ausschluss: keine Änderung an Frist-Semantik, Keyword-Regel, `IsSavedForLater`-Invariante | Ausschluss 2, bestätigt; bestehende `DeleteExpiredAsync`-/`GetExpiredKeywordCandidatesAsync`-Invarianten unverändert | Bestehende Tests (`DeleteExpiredAsync_KeepsSavedForLaterItems` u. a.) bleiben unverändert gültig | Abgedeckt |
| Scope-Ausschluss: keine Behandlung geänderter `guid`-Werte | Ausschluss 3, bestätigt; `NormalizeGuidOrHash` unverändert | Bestehende Dedup-Tests unverändert gültig | Abgedeckt |
| Scope-Ausschluss: keine UI-Änderung | Ausschluss 4, bestätigt; kein UI-Arbeitspaket im Plan | n. a. | Abgedeckt |
| Scope-Ausschluss: keine Wiederherstellung gelöschter Inhalte/Bilder | Ausschluss 5, bestätigt | n. a. | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine — Status ist `Plan vollständig`.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path: App-Start-Cleanup löscht abgelaufene gelesene Artikel → erneuter Feed-Abruf → keine ungelesenen Re-Importe, Ungelesen-Liste/-Zähler unverändert | `RetentionCleanupE2ETests.RetentionCleanup_DeletedItems_NotReimported` (FlaUI, eigene App-Instanz über zwei Starts auf derselbe DB, `FeedDbAssertions`/`MarkAllItemsExpiredReadAsync` für Seeding per SQL) + `RetentionTombstoneTests_E2E.E2E_CleanupThenResync_NoUnreadReimport` (In-Proc, CI-fähig) | Abgedeckt |
| Keine Benachrichtigung / `SyncLog`-Meldung „0 new, N suppressed" | Assertions im In-Proc-E2E (`RetentionTombstoneTests_E2E`) + `FeedSyncServiceTests` (`_DoesNotNotify`, `_LogsSuppressed`) | Abgedeckt |
| Keyword-gelöschter Artikel kehrt nach Schlagwort-Entfernung nicht ungelesen zurück | `RetentionCleanupServiceTests` + `FeedSyncServiceTests` (Service-/Integrationsebene) | Nicht erforderlich mit Begründung: Der Schutzmechanismus ist identisch zum Frist-Pfad (gleiche Tombstone-/Dedup-Strecke); die Schlagwort-Verwaltung ist ein bestehender, unveränderter UI-Flow — Service-Level-Nachweis ausreichend. |
| Feed löschen und dieselbe URL neu abonnieren → Artikel erscheinen regulär neu | `FeedRepositoryTests.DeleteAsync_RemovesItemTombstones` (Kaskade auf DB-Ebene) | Nicht erforderlich mit Begründung: Reine FK-Kaskade ohne geänderten Benutzerfluss; Feed-Löschen/Neuabonnieren ist bestehender UI-Bestand, der durch das Feature nicht angepasst wird. |
| Fehlerfall Abrufabbruch → kein Prune, Tombstones erhalten | `FeedSyncServiceTests` Fehlerpfad (Szenario 6; bestehende Fehler-Tests bleiben grün) | Nicht erforderlich mit Begründung: Nicht sichtbarer Benutzerfluss; Wirkung rein intern (Merksatz-Erhalt), Service-Level-Test ausreichend. |

## Fehlende oder unvollständige Planbestandteile

Keine — Status ist `Plan vollständig`.

## Hinweise

- Der Plan benennt in Schritt 6 „`ReporterDbContextTests_Schema`/`_Persistence` (Mapping/Roundtrip)" und in Szenario 2 „Migrationstest/`ReporterDbContextTests` + reale Abnahme". Da `TestDbContextFactory` das Schema per `EnsureCreated` anlegt (keine Migrationshistorie), ist bei der Umsetzung sicherzustellen, dass die reale Migration (`Migrate()`-Pfad auf `reporter.db`) mindestens über die reale Abnahme/einen migraten Kontext verifiziert wird — das Scaffold-Ergebnis ist ohnehin gegen `ConfigureItemTombstone` zu prüfen (Schritt 1).
- Verifiziert gegen den Codebestand: Alle `IItemRepository`-Test-Doubles (`CountingCandidatesItemRepository`, `FailingItemRepository` ×2, `CountingItemRepository`, `RecordingItemRepository`, `HookedItemRepository`, `FailingMarkPacketRepository`, `GatedItemRepository`) erben von `DelegatingItemRepository` — die Erweiterung der Basisklasse (Schritt 3) genügt für die Kompilierung; es gibt kein direkt implementierendes `FakeItemRepository`.
- `FeedDbAssertions.DeleteAllFeedsAsync` (`src/Reporter.E2ETests/FeedDbAssertions.cs:371-384`) nutzt tatsächlich ein explizites `DELETE FROM items; DELETE FROM keywords …; DELETE FROM feeds` ohne Kaskade — die geplante Erweiterung um `item_tombstones` ist zwingend nötig und korrekt erkannt.
- `ServiceCollectionTests` benötigt keine Anpassung, da kein neuer Vertrag entsteht (Erweiterung von `IItemRepository` statt neuem Repository) — die Bedingung aus der Bestandsaufnahme tritt nicht ein.
- FlaUI-Suite ist im Baseline-Lauf instabil (22/39 umgebungsabhängige Fehlschläge); der Plan klassifiziert dies korrekt als Suite-Risiko. Der neue E2E-Test folgt dem eigenständigen `DemoSeedTests`-Muster und ist damit von der Shared-Fixture-Kaskade entkoppelt.
