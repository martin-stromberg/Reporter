<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Datenmodell — Bestandsaufnahme

Persistierte Entitäten liegen in `Reporter.Data.Entities` (SQLite `reporter.db` über `ReporterDbContext`), Domänenmodelle in `Reporter.Core.Models`. Artikelinhalte und -bilder liegen separat in `reporter-content.db` (`ContentDbContext`, Entität `ItemContent`) — für die Anforderung nur als Lösch-Nebenpfad relevant.

## `Item` (Entität)

Datei: `src/Reporter.Data/Entities/Item.cs`
Tabelle `items`, Mapping in `ReporterDbContext.ConfigureItem` (`src/Reporter.Data/ReporterDbContext.cs:104-121`): Unique-Index `(feed_id, guid_or_hash)` (`:120`), FK `feed_id` → `feeds.id` mit `ON DELETE CASCADE` (`:119`).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel. |
| `FeedId` | `Guid` | FK auf `feeds.id` (erforderlich, Kaskade). |
| `Title` | `string` | Titel, max. 500 Zeichen, erforderlich. |
| `Link` | `string?` | Artikel-URL, max. 2048 Zeichen. |
| `PublishedAt` | `DateTime?` | Veröffentlichungszeitpunkt; einer der beiden Retention-Stichtage. |
| `GuidOrHash` | `string` | Dedup-Schlüssel (Feed-`guid` ≤ 500 Zeichen oder SHA256-Hash), erforderlich — **der einzige Wiedererkennungs-Anker**. |
| `IsRead` | `bool` | Lesestatus; `false` = erscheint in Ungelesen-Liste/Zähler. |
| `IsSavedForLater` | `bool` | Lösch-Invariante: wird von keiner automatischen Regel entfernt. |
| `ReadAt` | `DateTime?` | Lesezeitpunkt; primärer Retention-Stichtag (`ReadAt ?? PublishedAt`). |
| `Tags` | `string?` | Schlagworte, U+001F-verknüpft. |
| `Feed` | `Feed` | Navigation. |

## `Feed` (Entität)

Datei: `src/Reporter.Data/Entities/Feed.cs`
Tabelle `feeds`, Mapping `ReporterDbContext.ConfigureFeed` (`:84-102`): Unique-Index `url` (`:100`), FK `category_id` → `categories.id` mit `ON DELETE SET NULL` (`:101`).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel. |
| `Url` | `string` | Feed-URL, max. 2048 Zeichen, eindeutig. |
| `Title` | `string` | Anzeigetitel, max. 500 Zeichen. |
| `CategoryId` | `Guid?` | Optionale Kategorie (SetNull beim Kategorie-Löschen). |
| `LastCheckedAt` | `DateTime?` | Zeitpunkt des letzten Abrufs. |
| `HealthStatus` | `string?` | `FeedHealth`-Wert (`OK`/`Warning`/`Error`), max. 50 Zeichen. |
| `HealthLastChange` | `DateTime?` | Zeitpunkt des letzten Statuswechsels. |
| `NotificationsEnabled` | `bool` | Feed-Schalter für Benachrichtigungen, Default `true`. |
| `FaviconUrl` | `string?` | Favicon-URL, max. 2048 Zeichen. |
| `LastMessageKind` | `string?` | `FeedSyncWarningKind`-/`FeedSyncErrorKind`-Wert der letzten Warnung/Fehlermeldung, max. 50 Zeichen. |
| `LastMessage` | `string?` | Technische Meldung der letzten Warnung/Fehlermeldung. |
| `Category` | `Category?` | Navigation. |

## `Keyword` (Entität) — Kaskaden-Referenzmuster

Datei: `src/Reporter.Data/Entities/Keyword.cs`
Tabelle `keywords`, Mapping `ReporterDbContext.ConfigureKeyword` (`:123-134`): nullable FK `feed_id` mit `ON DELETE CASCADE` (`:131`), Unique-Index `(feed_id, keyword_text)` plus gefilterter Unique-Index `keyword_text WHERE feed_id IS NULL`. Das `feed_id`-Kaskadenmuster ist die Vorlage für eine Tombstone-Tabelle.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel. |
| `KeywordText` | `string` | Schlagwort, max. 500 Zeichen, erforderlich. |
| `FeedId` | `Guid?` | `null` = globales Schlagwort, sonst feed-spezifisch (Kaskade). |
| `Feed` | `Feed?` | Navigation. |

## `SyncLog` (Entität)

Datei: `src/Reporter.Data/Entities/SyncLog.cs`
Tabelle `sync_logs`, Mapping `ReporterDbContext.ConfigureSyncLog` (`:160-172`): nullable FK `feed_id` mit `ON DELETE SET NULL` (`:171`) — Logzeilen überleben den Feed.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel. |
| `FeedId` | `Guid?` | Zugehöriger Feed (SetNull beim Feed-Löschen). |
| `StartedAt` | `DateTime?` | Sync-Beginn. |
| `FinishedAt` | `DateTime?` | Sync-Ende. |
| `Status` | `string?` | `FeedHealth`-Wert, max. 50 Zeichen. |
| `Message` | `string?` | Ergebnistext, Muster `Synchronized N items, M new[, K filtered]` (Zusammensetzung in `FeedSyncService.cs:240-243`). |

## `Settings` (Entität)

Datei: `src/Reporter.Data/Entities/Settings.cs`
Tabelle `settings`, Singleton (`DefaultId`), Seed via `HasData` (`ReporterDbContext.cs:157`). Für die Anforderung relevant ist nur `RetentionDays` (`int`, Default `30`, `:26`); übrige Spalten (AutoMarkRead-, Notification-, AutoRefresh-, Layout-, Theme-, Language-, Debug-Flags) sind unbeteiligt.

## `Item` (Domänenmodell)

Datei: `src/Reporter.Core/Models/Item.cs`
`init`-only-Modell mit denselben Kernfeldern wie die Entität; `GuidOrHash` ist `required` (`:38`), `ContentHtml` und `Image` sind nicht-persistierte Transportfelder aus dem Content-Store (`Image` hat ausnahmsweise einen `set`-Accessor für den Bild-Download im Sync, `:71`).

## `Feed`, `SyncLog`, `Settings` (Domänenmodelle)

Dateien: `src/Reporter.Core/Models/Feed.cs`, `SyncLog.cs`, `Settings.cs`
Spiegeln die Entitäten; `Settings.RetentionDays` ist `required int` (`Settings.cs:24`), UI-seitig auf 1–365 geclampt (`SettingsViewModel.cs:20-21`, `:663`, `:848`). `Settings.RetentionDays <= 0` ist nur über direkte Persistenz erreichbar und schaltet die Fristregel ab (`RetentionCleanupService.cs:46-49`).

## `ItemListItem`

Datei: `src/Reporter.Core/Models/ItemListItem.cs`
Flache Listenprojektion für Ungelesen-/Gespeichert-/Feeddetail-Listen. Enthält **kein** `GuidOrHash` — die Tombstone-Prüfung kann nicht über dieses Modell laufen.

## `ItemImage`, `ItemContentEntry`

Dateien: `src/Reporter.Core/Models/ItemImage.cs`, `ItemContentEntry.cs`
Records für den Content-Store-Transport (`ItemImage(byte[] Data, string? ContentType, string? Url)`; `ItemContentEntry(Guid ItemId, string? ContentHtml, ItemImage? Image)`).

## `SyncResult`, `FeedHealthUpdate`

Dateien: `src/Reporter.Core/Services/SyncResult.cs`, `FeedHealthUpdate.cs`
`SyncResult(string Status, int NewItems, string? Message)` — Rückgabewert beider Sync-Methoden; `NewItems` treibt die Ungelesen-Anzeige im UI. `FeedHealthUpdate` bündelt die beim Health-Update mitgeschriebenen Felder (`ResolvedTitle`, `FaviconUrl`, `MessageKind`, `Message`).

## Nicht vorhanden

- Keine Tombstone-/Merksatz-Entität (kein `ItemTombstone` o. ä.) in `Reporter.Data.Entities`, kein `DbSet` in `ReporterDbContext`, keine Spalte wie `LastSeenInFeedAt` auf `items`.
- 15 EF-Core-Migrationen für `reporter.db` unter `src/Reporter.Data/Migrations/` (Stand: `20261017045445_AddItemTags` als jüngste) — keine davon betrifft gelöschte Artikel.
- `ContentDbContext` (`src/Reporter.Data/ContentDbContext.cs`) hält nur `ItemContent`-Zeilen (Content/Bilder) — dort werden pro gelöschtem Item die Inhalte mitentfernt; er ist als Ablageort für den Merksatz fachlich ungeeignet (Backup-ausgeschlossen, siehe `App.xaml.cs:134-139`).
