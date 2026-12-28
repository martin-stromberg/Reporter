<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Datenmodell

## `Feed` (Domänenmodell)
Datei: `src/Reporter.Core/Models/Feed.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` (required, init) | Eindeutige Feed-ID |
| `Url` | `string` (required, init) | Feed-URL (http oder https möglich) |
| `Title` | `string` (required, init) | Anzeigetitel |
| `CategoryId` | `Guid?` (init) | Optionale Kategorie |
| `LastCheckedAt` | `DateTime?` (init) | Zeitpunkt des letzten Syncs |
| `HealthStatus` | `string?` (init) | `FeedHealth.Ok`/`Warning`/`Error` |
| `HealthLastChange` | `DateTime?` (init) | Zeitpunkt der letzten Statusänderung |
| `NotificationsEnabled` | `bool` (required, init) | Benachrichtigungen ein/aus |
| `FaviconUrl` | `string?` (init) | Gefundene Favicon-URL |
| `LastMessageKind` | `string?` (init) | Kategorie der letzten Sync-Fehlermeldung/Warnung (`FeedSyncErrorKind`- oder `FeedSyncWarningKind`-Wert), `null` bei Erfolg |
| `LastMessage` | `string?` (init) | Technische Detailmeldung des letzten Syncs, `null` bei Erfolg |

**Es existiert keine Eigenschaft für einen Transportzustand** (Schema, Upgrade-Entscheidung o. ä.).

## `FeedListItem` (Anzeigemodell)
Datei: `src/Reporter.Core/Models/FeedListItem.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` (required) | Feed-ID |
| `Title` | `string` (required) | Anzeigetitel |
| `Url` | `string` (required) | Feed-URL |
| `CategoryId` | `Guid?` | Kategorie-ID |
| `CategoryName` | `string?` | Kategorie-Anzeigename |
| `LastCheckedAt` | `DateTime?` | Letzter Sync |
| `HealthStatus` | `string?` | Health-Status für die UI-Badges |
| `HealthLastChange` | `DateTime?` | Letzte Statusänderung |
| `UnreadCount` | `int` (required) | Ungelesene Artikel |
| `NotificationsEnabled` | `bool` (required) | Benachrichtigungen ein/aus |
| `FaviconUrl` | `string?` | Favicon-URL |
| `LastMessageKind` | `string?` | Kategorie der letzten Meldung |
| `LastMessage` | `string?` | Technische Detailmeldung |
| `FeedInitial` | `string` (get) | Fallback-Avatar-Initialbuchstabe via `FeedAvatar.Initial` |

## `SyncLog`
Datei: `src/Reporter.Core/Models/SyncLog.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` (required) | Log-Eintrags-ID |
| `FeedId` | `Guid?` | Zugehöriger Feed |
| `StartedAt` | `DateTime?` | Sync-Start |
| `FinishedAt` | `DateTime?` | Sync-Ende |
| `Status` | `string?` | `FeedHealth`-Status des Laufs |
| `Message` | `string?` | Meldung/Fehlerdetails |

## `Feed` (EF-Entity)
Datei: `src/Reporter.Data/Entities/Feed.cs`

Spiegelt das Domänenmodell mit set-Accessoren (zusätzlich Navigation `Category`). Mapping in `src/Reporter.Data/Repositories/FeedRepository.cs` (Z. 72–77, 120–125, 152–157, 170–175) — alle Felder inkl. `LastMessageKind`/`LastMessage` werden 1:1 gemappt.

## EF-Konfiguration `feeds`-Tabelle
Datei: `src/Reporter.Data/ReporterDbContext.cs` (`ConfigureFeed`, Z. 90–107)

| Spalte | Länge/Constraint |
|--------|------------------|
| `id` | PK |
| `url` | max 2048, required, **Unique-Index** |
| `title` | max 500, required |
| `category_id` | nullable FK, OnDelete SetNull |
| `last_checked_at` | nullable |
| `health_status` | max 50, nullable |
| `health_last_change` | nullable |
| `notifications_enabled` | required, default true |
| `favicon_url` | max 2048, nullable |
| `last_message_kind` | max 50, nullable |
| `last_message` | nullable |

## Migrationen
Verzeichnis: `src/Reporter.Data/Migrations/`

Feed-relevante Migrationen (chronologisch):
- `20260909214617_InitialCreate`
- `20260911181811_AddFeedNotificationsEnabled`
- `20260913211308_AddFeedFaviconUrl`
- `20260914183510_AddFeedLastError`
- `20261002192257_RenameFeedLastErrorToLastMessage` (führt `last_message_kind`/`last_message` in heutiger Form)
- Letzte Migration insgesamt: `20261201040210_AddItemTombstones`

Migrationen werden über `IDatabaseMigrationService`/`DatabaseMigrationService` beim App-Start angewendet (`MauiProgram.MigrateDatabases`, Z. 179–192); der ModelSnapshot ist `src/Reporter.Data/Migrations/ReporterDbContextModelSnapshot.cs`.
