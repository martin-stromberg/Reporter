<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Interfaces

## `IFeedSyncService`
Datei: `src/Reporter.Core/Interfaces/IFeedSyncService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `SyncFeedAsync` | `Guid feedId`, `CancellationToken` | `Task<SyncResult>` | Einzel-Feed-Sync |
| `SyncAllAsync` | `CancellationToken` | `Task<SyncResult>` | Gesamt-Sync aller Feeds |

`SyncResult` (`src/Reporter.Core/Services/SyncResult.cs`): Status (`FeedHealth`), NewItems, Message.

## `IFeedSearchService`
Datei: `src/Reporter.Core/Interfaces/IFeedSearchService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `SearchAsync` | `string query`, `CancellationToken` | `Task<IReadOnlyList<FeedSearchResult>>` | Verzeichnis- + Autodiscovery-Suche; wirft `FeedSearchUnavailableException` |

## `IFeedIconService`
Datei: `src/Reporter.Core/Interfaces/IFeedIconService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `FindFaviconUrlAsync` | `string siteUrl`, `CancellationToken` | `Task<string?>` | Favicon-URL der Website finden und verifizieren |
| `TryFindFaviconUrlAsync` | `string feedUrl`, `string? siteUrl`, `CancellationToken` | `Task<string?>` | Isolierte (niemals werfende) Variante mit Site-Fallback |

## `IItemImageService`
Datei: `src/Reporter.Core/Interfaces/IItemImageService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ResolveImageUrl` | `SyndicationItem`, `string? contentHtml`, `string? itemLink`, `string? feedUrl` | `string?` | Bildkandidaten-URL des Feed-Items auflösen |
| `TryDownloadImageAsync` | `string imageUrl`, `CancellationToken` | `Task<ItemImage?>` | Isolierter Bild-Download mit 5-MB-Limit |

## `IFeedRepository`
Datei: `src/Reporter.Core/Interfaces/IFeedRepository.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetAllAsync` | — | `Task<IReadOnlyList<Feed>>` | Alle Feeds |
| `GetByIdAsync` | `Guid` | `Task<Feed?>` | Feed per ID |
| `AddAsync` | `Feed` | `Task` | Anlegen |
| `UpdateAsync` | `Feed` | `Task` | Aktualisieren (alle Felder inkl. Health/Message) |
| `DeleteAsync` | `Guid` | `Task` | Löschen |
| `GetAllWithDetailsAsync` | — | `Task<IReadOnlyList<FeedListItem>>` | Feeds inkl. Kategorie-/Unread-/Message-Daten für die UI |
| `GetByUrlAsync` | `string url` | `Task<Feed?>` | Duplikatprüfung beim Hinzufügen (exakter Stringvergleich auf `url`, Unique-Index) |

**Es existiert kein Interface für Redirect-/Schema-Behandlung oder einen `HttpMessageHandler`-Erweiterungspunkt** — der `HttpClient` wird in `MauiProgram.cs` Z. 93 ohne Handler-Pipeline direkt instanziiert.
