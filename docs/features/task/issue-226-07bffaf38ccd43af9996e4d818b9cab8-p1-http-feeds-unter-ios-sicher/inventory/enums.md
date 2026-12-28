<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Enums und Konstanten

Hinweis: Die „Enums" dieses Bereichs sind als statische Klassen mit String-Konstanten umgesetzt (persistierbar in der DB), nicht als echte CLR-Enums.

## `FeedSyncErrorKind`
Datei: `src/Reporter.Core/Services/FeedSyncErrorKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `InsecureHttpBlocked = "InsecureHttpBlocked"` | Fehlgeschlagener Request auf eine **http**-Feed-URL ohne HTTP-Antwort (blockierter/verweigerter Klartext) |
| `HttpStatus = "HttpStatus"` | Server antwortete mit Nicht-Erfolgs-Statuscode |
| `Network = "Network"` | Netzwerk-/Verbindungsfehler ohne HTTP-Antwort (bei https oder unklarer URL) |
| `Parse = "Parse"` | Feed-Dokument nicht parsebar (`XmlException`) |
| `Unknown = "Unknown"` | Sonstige Fehler |

Statische Hilfsmethode: `Classify(Exception, string feedUrl)` — `HttpRequestException` mit Statuscode → `HttpStatus`; ohne Statuscode bei `http`-Schema → `InsecureHttpBlocked`, sonst `Network`; `XmlException` → `Parse`; sonst `Unknown`. **Es existiert kein Wert für eine aktiv abgelehnte HTTPS→HTTP-Downgrade-Umleitung** (wäre heute nicht vom generischen `Network`-/`InsecureHttpBlocked`-Fall unterscheidbar).

## `FeedSyncWarningKind`
Datei: `src/Reporter.Core/Services/FeedSyncWarningKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `NoItems = "NoItems"` | Feed lieferte keine Items |
| `NoRecentItems = "NoRecentItems"` | Keine neuen Items und neuester Artikel älter als 30 Tage |

**Es existiert kein Warn-Wert für „Sync erfolgreich, aber unverschlüsselt (http)".**

## `FeedHealth`
Datei: `src/Reporter.Core/Services/FeedHealth.cs`

| Wert | Bedeutung |
|------|-----------|
| `Ok = "OK"` | Gesund |
| `Warning = "Warning"` | Warnung |
| `Error = "Error"` | Fehler |

Hilfsmethode `Changed(string?, string?)`. Die Werte werden in `feeds.health_status` persistiert und in der UI per `DataTrigger` auf die Strings `"OK"`/`"Warning"`/`"Error"` gematcht (`FeedsPage.xaml` Z. 216–291, `FeedDetailPage.xaml` Z. 131–164).

## `FeedHealthUpdate` (Record)
Datei: `src/Reporter.Core/Services/FeedHealthUpdate.cs`

| Komponente | Typ | Bedeutung |
|------------|-----|-----------|
| `ResolvedTitle` | `string?` | Aus dem Feed-Dokument aufgelöster Titel |
| `FaviconUrl` | `string?` | Während des Syncs gefundene Favicon-URL |
| `MessageKind` | `string?` | Klassifizierte Error-/Warning-Kind-Konstante oder `null` zum Leeren |
| `Message` | `string?` | Technische Rohmeldung oder `null` zum Leeren |

## `WebViewNavigationAction` (echtes Enum)
Datei: `src/Reporter.Core/Services/WebViewNavigationAction.cs` — `Proceed`, `CancelAndOpenExternally`, `CancelAndShowOfflineHint` (für Link-Navigation im Artikel-WebView).

## `FeedSearchMatchKind` (echtes Enum)
Datei: `src/Reporter.Core/Models/FeedSearchMatchKind.cs` — Match-Art der Feed-Suche (`ExactUrl`, `Directory`, `Discovered`); steuert die Sortierung in `FeedSearchService.SearchAsync`.
