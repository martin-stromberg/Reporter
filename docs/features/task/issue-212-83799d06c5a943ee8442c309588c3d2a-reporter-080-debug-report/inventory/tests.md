<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Tests — Bestandsaufnahme und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- **Zeitpunkt (mit Zeitzone):** 2026-11-30, ca. 05:44–05:58 MEZ (UTC+01:00)
- **Branch und Commit-ID:** `task/issue-212-83799d06c5a943ee8442c309588c3d2a-reporter-080-debug-report`, HEAD `6a70c1befe88192b2cda07e37dd51b8a5e4d94c9` („Backmerge from main to staging (#219)", 2026-11-25)
- **Uncommittete Änderungen im getesteten Stand:** keine Codeänderungen; einziges untracked Verzeichnis `docs/features/task/issue-212-…/` mit `requirement.md` und `todo.md` (Dokumentation, kein Einfluss auf den Teststand). Build-Artefakte (`bin/`, `obj/`, `TestResults/`) sind git-ignoriert.
- **Testumgebung und Runtime-/SDK-Versionen:** Windows, interaktive Konsolensitzung; .NET SDK `11.0.100` (`global.json` pin `11.0.100`, rollForward `latestPatch`; zweites SDK `10.0.404` vorhanden); installierte Workloads `maui-windows`, `android`, `ios`, `maccatalyst`. Test-Runner: Microsoft.Testing.Platform (`global.json` `test.runner`), xunit.v3 `4.0.3`.
- **Ermittelte Testsuiten und Quellen der Testbefehle:**
  - `src/Reporter.Tests` (net11.0, xunit.v3) — Befehle aus `.github/workflows/pr-staging-ci.yml` (Job `build-and-test`: `--filter-not-trait "Category=OsInterface"`; Job `os-interface-tests`: `--filter-trait "Category=OsInterface"`, non-blocking).
  - `src/Reporter.E2ETests` (net11.0-windows10.0.19041.0, FlaUI/UIA3, interaktive Session erforderlich) — Befehl `scripts/Run-E2ETests.ps1`; läuft **nicht** in der PR-CI.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| 1 — Unit, Haupt-Lane | `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release -- --filter-not-trait "Category=OsInterface" --report-trx --report-trx-filename test-results-main.trx` | Repo-Root | 0 | 801 | 0 | 0 | [test-results-main.trx](test-results/test-results-main.trx) |
| 2 — Unit, OsInterface | `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release --no-build -- --filter-trait "Category=OsInterface" --report-trx --report-trx-filename test-results-os-interface.trx` | Repo-Root | 0 | 4 | 0 | 0 | [test-results-os-interface.trx](test-results/test-results-os-interface.trx) |
| 3 — E2E (FlaUI) | `.\scripts\Run-E2ETests.ps1` (intern: `dotnet test --project src/Reporter.E2ETests/Reporter.E2ETests.csproj -c Debug -f net11.0-windows10.0.19041.0` mit `REPORTER_APP_PATH` auf den Debug-Build) | Repo-Root | 1 (Testplattform-Exitcode 2) | 17 | 22 | 0 | [e2e-run.log](test-results/e2e-run.log) |

### Nachgewiesene bestehende Testfehler

**Unit-Suite (`Reporter.Tests`): keine.** Beide Lanes liefen ohne Fehlschlag (801 + 4 Tests, 0 übersprungen).

**E2E-Suite (`Reporter.E2ETests`):** 22 Fehlschläge in Lauf 3. Auffälliges Muster: nach den ersten Fehlschlägen beendet sich `Reporter.exe` mittendrin (`[E2E] Reporter.exe exited at 05:54:21.275 with code 0`); danach scheitern alle UI-Tests einheitlich mit `The Reporter.exe process is not running anymore`. Das Bild spricht für eine umgebungs-/laufzeitbedingte Kaskade, nicht für 22 Einzeldefekte — eine Unterscheidung „echter Produktfehler vs. Umgebung" ist aus diesem Lauf nicht ableitbar.

| Test-ID | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|---------|-------------------|----------------------------|-------------------|
| `SmokeTests.Search_SubscribesResult_PersistsFeed` | `src/Reporter.E2ETests/SmokeTests.cs:139` | `TimeoutException`: Element `name 'Ja'` nicht gefunden (20 s) | Lauf 3, [e2e-run.log](test-results/e2e-run.log) |
| `SmokeTests.AppStarts_FeedListRenders` | `SmokeTests.cs:76` | „Neither feed cards nor the empty placeholder were rendered." | Lauf 3 |
| `UnreadPacketTests.MarkAllRead_Descending_MarksOnlyNewestDay_ThenLoadsNextPacket` | `UnreadPacketTests.cs:147` | „The day-packet stub feed was not synced." | Lauf 3 |
| `FeedDetailTests.FeedDetail_ChangeCategory_IncludingNone` | `FeedDetailTests.cs:362` | `TimeoutException`: Element `name 'Aktionen'` nicht gefunden (20 s) | Lauf 3 |
| `FeedDetailTests.FeedDetail_Rename_UpdatesTitle` | `FeedDetailTests.cs:326` | `TimeoutException`: Element `name 'Aktionen'` nicht gefunden (20 s) | Lauf 3 |
| `FeedDetailTests.FeedDetail_Edit_AddKeyword_PersistsAndShowsChip` | `FeedDetailTests.cs` | `InvalidOperationException`: Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Navigation_ShowsFeedItems` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Search_FiltersItems` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_RefreshAction_SyncsFeed` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Edit_FeedKeywordValidation_ShowsErrors` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Search_FiltersByTag` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_FeedKeyword_FiltersOnlyOwnFeed` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Delete_ReturnsToList` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Edit_RemoveKeyword_RemovesChipAndRow` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Edit_PersistsChanges` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_FeedKeyword_NotInGlobalSettings` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Message_ForErrorFeed` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_InfiniteScroll_LoadsNextPage` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_MetaInfo_WrapsInsteadOfOverlappingActionsButton` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `FeedDetailTests.FeedDetail_Message_ForWarningFeed` | `FeedDetailTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `ArticleImageTests.ArticleImage_StoredLocally_AndShownOnCardAndDetail` | `ArticleImageTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |
| `ArticleImageTests.BrokenImage_DoesNotFailSync_StoresNoImage` | `ArticleImageTests.cs` | Reporter.exe nicht mehr aktiv | Lauf 3 |

Erfolgreich in Lauf 3 (17): `E2EProcessGuardTests` (8), `DemoSeedTests` (1), `ArticleLinkTests` (1), `ArticleTagsTests` (2), `SmokeTests` (3 von 5), `UnreadPacketTests` (2 von 3) — UI-Automatisierung funktionierte also teilweise, bis der App-Prozess mitten im Lauf endete.

### Testlücken und Ausführungsprobleme

- **Keine übersprungenen/deaktivierten Tests** in `Reporter.Tests` (0 skipped in beiden Lanes).
- **E2E-Suite instabil in dieser Umgebung:** Der App-Prozess beendet sich mitten im Lauf (Exitcode 0); ob Ursache Umgebung (Session-/UIA3-Kontext des Agenten-Prozesses) oder Produktfehler ist, kann aus dem Baseline-Lauf nicht entschieden werden. Die Suite ist nicht Teil des blockierenden PR-Gates (kein E2E-Job in `pr-staging-ci.yml`; die `os-interface-tests`-Lane läuft `continue-on-error`).
- **Fachliche Lücke für die Anforderung:** Kein bestehender Test deckt „gelöschter Artikel wird erneut ausgeliefert" ab — `SyncFeedAsync_Duplicates_SkipsExistingItems` prüft nur die Dedup gegen **gespeicherte** Items. Es existiert kein Test, der `RetentionCleanupService.CleanupAsync`/`DeleteExpiredAsync` mit einem anschließenden Re-Sync verbindet, und keinerlei Test für einen Tombstone-Merksatz (Existenz wie erwartet nicht vorhanden).

## Testklassen

### `FeedSyncServiceTests` (`src/Reporter.Tests/FeedSyncServiceTests.cs`)

Integrationstests gegen echte SQLite-In-Memory-Repositories (`TestDbContextFactory`, `FeedRepository`, `ItemRepository`, `SyncLogRepository`, `SettingsRepository`, `KeywordRepository`, `KeywordFilter`) mit `FakeHttpMessageHandler`-gestubbtem HTTP, `FakeNotificationService`/`FakeNetworkStatusService`, `FakeFeedIconService`, `FakeItemImageService`, `FakeItemContentStore`. Hilfsmethoden: `CreateService`/`CreateFailingService`/`CreateServiceWithImageDownload`/`CreateNotificationService` (`:54-100`), `SeedThenShrinkFeedAsync`/`SeedThenEmptyFeedAsync`/`SeedStaleFeedThenResyncAsync` (`:106-166`).

- `SyncFeedAsync_ValidRss_CreatesItems_AndSetsHealthOk` — RSS-Sync legt Items an, Health OK, SyncLog finalisiert.
- `SyncFeedAsync_Duplicates_SkipsExistingItems` — Re-Sync desselben Dokuments erzeugt 0 neue Items (Dedup nur gegen gespeicherte Items).
- `SyncFeedAsync_DuplicatesWithinSameDocument_InsertsOnce` — Dedup innerhalb eines Dokuments.
- `SyncFeedAsync_MixedNewAndExisting_BatchInsertsOnlyNew` — nur Neuzugänge werden eingefügt.
- `SyncFeedAsync_Unreachable_KeepsItemsAndLogsError` — HTTP-Fehler → Error, Bestand bleibt.
- `SyncFeedAsync_InvalidXml_SetsError` — Parsefehler → Error + Log.
- `SyncFeedAsync_FewerItems_SyncsOk` — schrumpfendes Dokument ohne Warnung.
- `SyncFeedAsync_EmptyFeed_SetsWarning` / `_PersistsWarningMessage` — `NoItems`-Warnung + `LastMessageKind`/`LastMessage`.
- `SyncFeedAsync_NoNewItemsForThirtyDays_SetsWarning` / `_PersistsWarningMessage` — `NoRecentItems`-Warnung.
- `SyncFeedAsync_SuccessAfterWarning_ClearsLastMessage` — Meldungsfelder werden bei OK geleert.
- `SyncFeedAsync_ErrorAfterWarning_OverwritesLastMessage` — Error-Kind ersetzt Warning-Kind.
- `SyncAllAsync_WithTwoFeeds_CreatesItemsForBoth` — Aggregation über zwei Feeds.
- `SyncAllAsync_WhenOffline_ReturnsErrorWithoutSyncLog` / `SyncFeedAsync_WhenOffline_ReturnsErrorWithoutHealthChange` — Offline-Verhalten.
- `SyncFeedAsync_NewItems_NotifiesWithFeedAndItems` — Notification bei Neuzugängen.
- `SyncFeedAsync_SummaryMode_SendsSingleSummaryNotification` — Summary-Modus.
- `SyncFeedAsync_NoNewItems_DoesNotNotify` — keine Notification ohne Neuzugänge (relevant: Tombstone-Treffer dürfen hier nicht durchrutschen).
- `SyncFeedAsync_FeedDisabled_NoNotifications` — Feed-Schalter.
- `SyncFeedAsync_NotificationThrows_SyncStillSucceeds` — Fehlerisolation Notification.
- `SyncFeedAsync_WhenTitleIsPlaceholder_UpdatesTitleFromFeedDocument` / `_WhenTitleIsHostPlaceholder_…` / `_WhenTitleIsFileNamePlaceholder_…` / `_WhenTitleIsSet_DoesNotOverwriteTitle` — Titelauflösung.
- `SyncFeedAsync_KeywordTitleMatch_NotSaved` / `_KeywordContentHtmlMatch_NotSaved` / `_KeywordNoMatch_SavesNormally` / `_EmptyKeywords_SavesAll` / `_KeywordFiltered_NotNotified` / `_KeywordFiltered_ResyncStaysFiltered` / `_KeywordFiltered_LogCountsFiltered` / `_KeywordTitleMatch_AtomFeed_NotSaved` / `_FeedKeywordMatch_NotSaved` / `_FeedKeyword_OtherFeedUnaffected` / `_FeedKeyword_CombinedWithGlobal` — Ingest-Keywordfilter inkl. `, N filtered`-Logsuffix.
- `SyncFeedAsync_MissingFavicon_BackfillsFromFeedAuthority` / `_ExistingFavicon_SkipsLookup` / `_FaviconLookupFails_SyncStillSucceeds` / `_MissingFavicon_ForwardsCancellationTokenToIconLookup` — Favicon-Backfill.
- `SyncFeedAsync_Failure_PersistsErrorKindAndMessage` / `_Success_ClearsLastMessage` / `_HttpFeedNetworkFailure_ClassifiedAsInsecureHttpBlocked` / `_HttpStatusError_ClassifiedAsHttpStatus` / `_InvalidXml_ClassifiedAsParse` / `_HttpsFeedNetworkFailure_ClassifiedAsNetwork` — Fehlerklassifikation.
- `SyncFeedAsync_Atom03_CreatesItems_AndSetsHealthOk` / `_Atom03_MapsIssuedToPublishedAt` / `_Atom03_PlaceholderTitle_UpdatesTitleFromFeedDocument` — Atom-0.3-Pfad.
- `SyncFeedAsync_BackfillsMissingContent` / `_KeepsExistingContent` — Content-Backfill bei vorhandenem Schlüssel.
- `SyncFeedAsync_EnclosureImage_StoresImageLocally` / `_FirstImgSrc_StoresImageLocally` / `_RelativeImgSrc_DownloadsResolved` / `_ImageDownloadFails_SyncStillSucceeds` / `_OversizedImage_StoresNoImage` / `_ExistingItemsWithoutImage_BackfillsImage` / `_ExistingItemWithoutContentAndImage_BackfillsBoth` / `_ExistingImage_NotRedownloaded` — Bild-Download/-Backfill.

### `FeedSyncServiceTests_Concurrency` (`src/Reporter.Tests/FeedSyncServiceTests_Concurrency.cs`)

- `SyncFeedAsync_ConcurrentCallsOnSameFeed_AreSerialized` — per-Feed-Lock serialisiert; keine doppelten Items.

### `FeedSyncServiceTests_DebugLog` (`src/Reporter.Tests/FeedSyncServiceTests_DebugLog.cs`)

- `SyncFeedAsync_Failure_LogsErrorEntry` — Fehler landet im Session-Debug-Log.
- `SyncFeedAsync_Failure_WithoutDebugLogService_StillReportsError` — optionaler DebugLogService.

### `FeedSyncServiceTests_Tags` (`src/Reporter.Tests/FeedSyncServiceTests_Tags.cs`)

- `SyncFeedAsync_AppTags_StoredOnItem` / `_NoTags_ItemHasNoTags` / `_Tags_TrimsAndDropsEmptyEntries` / `_TagsInOtherNamespace_Stored` / `_AtomCategory_StoredAsTag` / `_RssCategory_StoredAsTag` / `_TagsAndCategory_DuplicatesRemoved` / `_FeedLevelTags_NotStoredOnItem` / `_ExistingItemWithoutTags_BackfillsTags` / `_ExistingItemWithTags_KeepsTags` — Tag-Extraktion und -Backfill.

### `FeedSyncServiceTests_TitleNormalization` (`src/Reporter.Tests/FeedSyncServiceTests_TitleNormalization.cs`)

- `SyncFeedAsync_TitleWithSurroundingWhitespace_StoresTrimmedTitle` / `GetUnreadByDateAsync_PagedStoredTitleWithLineBreak_ReturnsTrimmedTitle`.

### `ItemRepositoryTests` (`src/Reporter.Tests/ItemRepositoryTests.cs`)

Gleiche Infrastruktur (`TestDbContextFactory` + `FakeItemContentStore`). Für die Anforderung relevante Lösch-/Dedup-Tests:

- `DeleteAsync_RemovesItem` — Einzellöschung.
- `DeleteExpiredAsync_RemovesExpiredReadItems` / `_KeepsSavedForLaterItems` / `_KeepsUnreadItems` / `_KeepsNonExpiredItems` / `_UsesReadAtOverPublishedAt` / `_CancelledToken_ThrowsOperationCanceled` — Fristregel inkl. Stichtag `ReadAt ?? PublishedAt` und Invarianten.
- `DeleteExpiredAsync_RemovesStoredContent` / `_RemovesStoredImage` — Content-Store-Mitlöschung.
- `DeleteRangeAsync_DeletesOnlyGivenIds` / `_EmptyList_ReturnsZero` / `_RemovesStoredContent` / `_RemovesStoredImage` — ID-Löschung (Keyword-Regel-Pfad).
- `GetExpiredKeywordCandidatesAsync_UsesPublishedAtOverReadAt` / `_KeepsUnreadAndSaved` / `_FallsBackToReadAt` — Keyword-Kandidaten, Stichtag `PublishedAt ?? ReadAt`.
- `DeleteAsync_RemovesStoredContent` / `_RemovesStoredImage` — Einzellöschung räumt Content-Store.
- `GetAllIdsAsync_ReturnsAllItemIds` — Waisen-Sweep-Basis.
- `GetByFeedAsync_ReturnsOnlyMatchingFeed` / `_NonExistingFeed_ReturnsEmpty` / `_HydratesContentFromStore` + paged-Varianten (`_Paged_ReturnsOnlyMatchingFeed`, `_Paged_ReturnsPage`, `_Paged_OrdersByPublishedAtDescending`, `_Paged_FiltersBySearchTerm`, `_Paged_SearchTermMatchesTags`, `_Paged_SearchTermMatchesTitleOrTags`) — Feed-Item-Lesepfade.
- `AddAsync_ThenGetByIdAsync_ReturnsItem` / `_ReturnsContentHtml` / `_WithoutContent_StoresNoContentEntry` / `_WithImage_StoresImage` / `_ImageOnlyItem_StoresEntry` / `…RoundtripsTags` / `…TagContainingComma` — Schreib-/Lese-Roundtrips.
- `AddRangeAsync_InsertsAllItems` / `_EmptyList_DoesNothing` / `_ImageOnlyItem_StoresEntry` — Batch-Insert (Sync-Pfad).
- `UpdateAsync_PersistsChanges` / `_UpdatesStoredContent` / `_NullContent_RemovesStoredContent` / `_KeepsStoredImage` / `_PersistsTags`, `UpdateTagsAsync_UpdatesOnlyTags` — Update-Pfade.
- Übrige: Ungelesen-/Gespeichert-Listen und -Zähler (`GetUnreadByDateAsync*` incl. Projektionen `ReadingTimeText`/`FeedFaviconUrl`/`LocalImageLoader`, `GetUnreadCountAsync`, `MarkAllAsRead*` indirekt, `MarkAsReadAsync_SetsIsRead`, `ToggleSavedForLaterAsync_*`, `GetSavedForLaterAsync_*`, `GetSavedCountAsync` indirekt), `GetByCategoryAsync*`, `GetAllAsync*`, `GetByIdAsync_HydratesImage`.

### `ItemRepositoryTests_UnreadPacket` (`src/Reporter.Tests/ItemRepositoryTests_UnreadPacket.cs`)

21 Tests zur `UnreadPacket`-Semantik (`ResolveUnreadPacketAsync`, `GetUnreadPacketCountAsync`, `MarkUnreadPacketAsReadAsync`, Paket-Filter in `GetUnreadByDateAsync`) — betrifft die Anforderung nur indirekt (Ungelesen-Listenbildung).

### `RetentionCleanupServiceTests` (`src/Reporter.Tests/RetentionCleanupServiceTests.cs`)

Echte `ItemRepository`/`SettingsRepository`/`KeywordRepository` + `KeywordFilter` + `FakeItemContentStore`; Hilfsmethode `SetRetentionDaysAsync` (`:44-64`), inneres Test-Double `CountingCandidatesItemRepository` (`:578-602`).

- `CleanupAsync_DeletesExpiredButKeepsSaved` — Fristregel, Invarianten.
- `CleanupAsync_ZeroOrNegativeRetentionDays_Skips(0|-5)` — deaktivierte Retention.
- `CleanupAsync_RespectsConfiguredRetentionDays` — konfigurierter Cutoff.
- `CleanupAsync_CancelledToken_ThrowsOperationCanceled` — Abbruch.
- `CleanupAsync_DeletesKeywordMatchedExpired` — Keyword-Regel.
- `CleanupAsync_KeywordMatch_KeepsUnreadAndSaved` — Invarianten der Keyword-Regel.
- `CleanupAsync_KeywordMatch_UsesPublishedAtOverReadAt` — Stichtag der Keyword-Regel.
- `CleanupAsync_FeedKeywordMatch_DeletesOnlyOwnFeed` — Feed-scope.
- `CleanupAsync_GlobalKeyword_StillDeletesAcrossFeeds` — globaler Scope.
- `CleanupAsync_NoKeywords_SkipsKeywordCandidateQuery` — Skip ohne Schlagworte.
- `CleanupAsync_RemovesOrphanedContent` / `_ZeroOrNegativeRetentionDays_StillRemovesOrphanedContent(0|-5)` / `_RemovesOrphanedImages` — Content-Waisen-Sweep.

### `FeedRepositoryTests` (`src/Reporter.Tests/FeedRepositoryTests.cs`)

- `DeleteAsync_RemovesFeed` / `_CascadeDeletesSavedItems` / `_RemovesItemContents` / `_RemovesItemImages` / `_RemovesFeedScopedKeywords_KeepsGlobal` — Feed-Löschkaskade (Muster für Tombstone-Kaskade).
- `AddAsync_ThenGetByIdAsync_ReturnsFeed` / `GetAllAsync_ReturnsFeedsOrderedByTitle` / `UpdateAsync_PersistsChanges` / `_PersistsFaviconUrl` / `_PersistsLastMessage` / `GetByIdAsync_NonExisting_ReturnsNull` / `GetAllWithDetailsAsync_ProjectsNotificationsEnabled` / `_ProjectsFaviconUrl` / `_ProjectsLastMessage` — Basis-CRUD und Projektionen.

### `ReporterDbContextTests_Schema` / `…_Persistence` (`src/Reporter.Tests/ReporterDbContextTests_Schema.cs`, `…_Persistence.cs`)

- `EnsureCreatedAsync_CreatesQueryableTables` / `DebugLogEntries_MappedToExpectedTable` / `Feed_LastMessage_MappedToExpectedColumns` / `Item_TagsColumn_MappedToExpectedColumn` — Schema-Mapping-Muster für neue Tabellen/Spalten.
- `SaveChangesAsync_PersistsFeedWithCategory` / `Items_WithInclude_ReturnsFeedAndCategory` / `Settings_DebugCollectionEnabled_PersistRoundtrip` / `DebugLogEntry_PersistRoundtrip` / `Feed_PersistRoundtrip_LastMessage` / `Item_PersistRoundtrip_Tags` — Persistenz-Roundtrips (Muster für einen Tombstone-Persistenztest).

### `KeywordFilterTests_E2E` (`src/Reporter.Tests/KeywordFilterTests_E2E.cs`)

In-Proc-End-to-End (SettingsViewModel → KeywordRepository → FeedSyncService → Ungelesen-Liste/`SyncLog`): `E2E_KeywordFilter_MatchedItemNotInUnreadList` / `_MatchedItemNoNotification` / `_SyncLogReportsFiltered` / `_FeedScoped_NotInUnreadList`. Vorlage für einen Test „Cleanup löscht → Re-Sync legt nichts neu an".

### `AutoRefreshServiceTests` (`src/Reporter.Tests/AutoRefreshServiceTests.cs`) + `…_DebugLog.cs`

Timer-Loop- und Start-Abruf-Auslöser (`FakeFeedSyncService`, `FakeTimeProvider`): `StartAsync_InvokesSyncAfterInterval`, `StartAsync_StartupRefreshEnabled_SyncsImmediately`, `StartAsync_StartupRefreshDisabled_DoesNotSyncImmediately`, `StartAsync_Offline_SkipsStartupSync`, `Tick_WhenOffline_SkipsSyncAll`, `CoalescedTicks_DoNotStartParallelSync`, `ApplySettings_*` u. a.

### `ScheduledSyncRunnerTests` (`src/Reporter.Tests/ScheduledSyncRunnerTests.cs`)

- `RunAsync_SyncSucceeds_ReturnsTrueAndReschedules` / `_SyncFails_…` / `_SyncCancelled_…` / `_ReschedulingFails_…` — OS-Hintergrundabruf-Auslöser.

### `ServiceCollectionTests` (`src/Reporter.Tests/ServiceCollectionTests.cs`)

- `AddReporterRepositories_ResolvesAllRepositories` / `AddReporterServices_Resolves*` — DI-Verdrahtungstests; ein neuer Repository-/Service-Vertrag müsste hier mitaufgenommen werden.

### `DatabaseMigrationServiceTests` (`src/Reporter.Tests/DatabaseMigrationServiceTests.cs`)

- `MigrateAsync_MigratesLegacyContentBeforeReporterSchema` / `_LegacyCopyFailure_DoesNotMigrateSchema` — Reihenfolge-Invariante der Migrationen.

## Hilfsmethoden

### `TestDbContextFactory` / `TestDbContextFactoryBase` (`src/Reporter.Tests/TestDbContextFactory*.cs`)

- Shared-In-Memory-SQLite (`Mode=Memory;Cache=Shared`, Keep-Alive-Connection, `Default Timeout=30`); `TestDbContextFactory` erzeugt das `ReporterDbContext`-Schema per `EnsureCreated` — ein neuer `DbSet`/eine neue Entität wird dort automatisch angelegt, eine Migration dagegen **nicht** ausgeführt (Migrationstests brauchen `Migrate()` wie `TestContentDbContextFactory`).

### `TestContentDbContextFactory` (`src/Reporter.Tests/TestContentDbContextFactory.cs`)

- Gleiche Basis, aber Schema per `Migrate()` (Migrationshistorie) für `reporter-content.db`.

### `TestDataSeeder` (`src/Reporter.Tests/TestDataSeeder.cs`)

- `SeedFeedAsync(TestDbContextFactory, url, notificationsEnabled)` — direkter Entitäts-Seed; `SeedFeedAsync(IFeedRepository, …)` — über das Repository.

### `TestFeedXml` (`src/Reporter.Tests/TestFeedXml.cs`)

- `Rss`, `RssWithEnclosure`, `Atom`, `AtomWithTags`, `RssWithTags`, `Atom03` — Builder für Feed-Dokumente mit `guid`-/`id`-Steuerung je Eintrag (Grundlage für Re-Delivery-Szenarien).

### HTTP-/Service-Doubles (`src/Reporter.Tests/`)

- `FakeHttpMessageHandler` (Response-Factory, auch Faults/Delays), `TestHttpResponses` (`Png`-Builder), `FakeItemContentStore` (In-Memory-`IItemContentStore` mit Upsert-Semantik), `FakeNotificationService`, `FakeLocalNotificationService` (`ShownNotifications`), `FakeNetworkStatusService` (`IsOnline` steuerbar), `FakeFeedIconService`, `FakeItemImageService`, `FakeDebugLogService` (`LoggedEntries`, `IsEnabled`), `FakeFeedSyncService` (Call-Counter, `SyncResult`-/Exception-/Blocker-Steuerung), `FakeAutoRefreshService`, `FakeBackgroundRefreshService`, `FakeAppThemeService`, `FakeFeedSearchService`, `FakeBackupExclusionService`, `FakeDeviceInfoProvider`, `FakeEmailService`.

### Repository-Dekoratoren (`src/Reporter.Tests/`)

- `DelegatingItemRepository` — virtuelle Delegation aller `IItemRepository`-Mitglieder (Basis für Verhaltens-Doubles wie `CountingCandidatesItemRepository`; neue Interface-Mitglieder müssen hier ergänzt werden).
- `DelegatingFeedRepository`, `DelegatingKeywordRepository` — analog für `IFeedRepository`/`IKeywordRepository`.
- `ThrowingFeedRepository`, `ThrowingCategoryRepository` — Fehlerinjektion.

### Sonstige Helfer (`src/Reporter.Tests/`)

- `TestSettingsHelper`, `TestWaitHelper`, `TempDirectoryCleanup`, `TestCategories` (`OsInterface`/`Flaky`-Trait-Namen), `OsInterfaceAttribute`, `FlakyAttribute`, `TestClassificationConventionTests` (Trait-Konventionen), `KeywordFilter`-/`KeywordMatcher`-Echte-Implementierungen in den Tests.

### E2E-Infrastruktur (`src/Reporter.E2ETests/`)

- `ReporterAppFixture` (Collection-Fixture: `StubFeedServer` + `Reporter.exe` mit `REPORTER_DB_PATH`/`REPORTER_FEEDSEARCH_ENDPOINT`, FlaUI-Attach), `StubFeedServer`, `E2EPageHelpers`, `FeedDbAssertions`, `UiRetry`, `E2EProcessGuard`, `E2ETestCollection`.
