<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Wertebereiche — Bestandsaufnahme

Das Projekt verwendet für die relevanten Wertebereiche keine `enum`-Typen, sondern statische Klassen mit `string`-Konstanten (persistiert als Textspalten, z. B. `feeds.health_status`, `feeds.last_message_kind`, `sync_logs.status`).

## `FeedHealth`

Datei: `src/Reporter.Core/Services/FeedHealth.cs`

| Wert | Bedeutung |
|------|-----------|
| `Ok` = `"OK"` | Feed synchronisiert erfolgreich. |
| `Warning` = `"Warning"` | Feed lieferte keine/keine neuen Artikel (`FeedSyncWarningKind`). |
| `Error` = `"Error"` | Abruf/Parsing fehlgeschlagen (`FeedSyncErrorKind`). |

Hilfsmethode `Changed(current, next)` steuert das `HealthLastChange`-Update in `FeedSyncService.UpdateFeedHealthAsync`.

## `FeedSyncWarningKind`

Datei: `src/Reporter.Core/Services/FeedSyncWarningKind.cs` — persistiert in `feeds.last_message_kind`.

| Wert | Bedeutung |
|------|-----------|
| `NoItems` | Feed-Dokument enthielt kein einziges Item. |
| `NoRecentItems` | Keine neuen Items und jüngstes gespeichertes `PublishedAt` älter als 30 Tage — Kennzeichen eines ruhenden Feeds. Bleibt wirksam, solange `newItems == 0` bleibt (`FeedSyncService.DetermineHealth`, `FeedSyncService.cs:452-474`). |

## `FeedSyncErrorKind`

Datei: `src/Reporter.Core/Services/FeedSyncErrorKind.cs` — persistiert in `feeds.last_message_kind`; `Classify(ex, feedUrl)` bildet Sync-Ausnahmen auf die Kategorien ab.

| Wert | Bedeutung |
|------|-----------|
| `InsecureHttpBlocked` | Klartext-`http`-Abruf ohne HTTP-Antwort (blockiert/abgelehnt). |
| `HttpStatus` | Serverantwort mit Nicht-Erfolgs-Statuscode. |
| `Network` | Netzwerkfehler ohne HTTP-Antwort. |
| `Parse` | Nicht parse-bares Feed-XML (`XmlException`). |
| `Unknown` | Sonstige Fehler. |

## `DebugLogCategory` / `DebugLogLevel`

Dateien: `src/Reporter.Core/Services/DebugLogCategory.cs`, `DebugLogLevel.cs` — Konstanten für das Session-Debug-Log (`debug_log_entries.category`/`.level`): `Lifecycle`, `Sync`, `Exception`, `Notification`, `Settings`, `Report` bzw. `Info`, `Warning`, `Error`. `FeedSyncService` schreibt Sync-Fehler, Bild-Download-Fehlschläge und Notification-Fehler (`FeedSyncService.cs:120-124`, `:217-221`, `:268-272`).
