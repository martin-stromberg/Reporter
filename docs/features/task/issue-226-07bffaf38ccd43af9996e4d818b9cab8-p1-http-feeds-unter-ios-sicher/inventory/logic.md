<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Logikklassen

## `FeedSyncService`
Datei: `src/Reporter.Core/Services/FeedSyncService.cs` (688 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SyncFeedAsync(Guid, CancellationToken)` | public | Sync eines Feeds; Offline-Check, per-Feed-Semaphore, `SyncLog`-Eintrag, Fehlerklassifikation via `FeedSyncErrorKind.Classify(ex, feed.Url)` (Z. 117), Health-Update, Debug-Log |
| `SyncAllAsync(CancellationToken)` | public | Serieller Gesamt-Sync aller Feeds über `_syncAllLock`; aggregiert Status/Neuzähler |
| `RunSyncAsync(Feed, SyncLog, CancellationToken)` | private | Kernlogik: **`_httpClient.GetStreamAsync(feed.Url, …)` (Z. 195)** — einziger Netzwerkzugriff; XML-Parsing (`DtdProcessing.Ignore`), Atom-0.3-Normalisierung, Item-Sammlung, Bild-Downloads, Health-Bestimmung, Favicon-Backfill, Benachrichtigungen |
| `CollectNewItems(CollectContext, CancellationToken)` | private | Dedup über `GuidOrHash` + Tombstones; Keyword-Filterung; Backfill-Kandidaten für Content/Bilder/Tags |
| `DownloadImagesAsync(...)` | private | Sequentielle Bild-Downloads über `_imageService.TryDownloadImageAsync` |
| `ResolveFeedTitle` / `IsHostPlaceholderTitle` | private static | Platzhaltertitel-Erkennung |
| `DetermineHealth` | private static | Warning `NoItems` (leerer Feed) / `NoRecentItems` (> 30 Tage), sonst `Ok` mit Kind/Message = null |
| `UpdateFeedHealthAsync` | private | Persistiert Health-Status, `LastCheckedAt`, `LastMessageKind`, `LastMessage` über `IFeedRepository.UpdateAsync` (Z. 505–526) |
| `TryFindFaviconUrlAsync` | private | Favicon-Backfill über `IFeedIconService.TryFindFaviconUrlAsync` mit `alternate`-Link des Feed-Dokuments |
| `UpdateLogAsync` | private | Schließt den `SyncLog`-Eintrag |
| `GetContentHtml`, `ExtractTags`, `NormalizeGuidOrHash`, `PrepareFeedReader` | private static | Parse-Hilfen |

Abonnierte Events: keine.
Publizierte Events: keine (Benachrichtigungen laufen über `INotificationService.NotifyNewItemsAsync`).

**Transportbezug:** Es gibt keinerlei explizites Redirect-/Schema-Verhalten; der Sync ruft `feed.Url` so auf, wie sie gespeichert ist. `GetStreamAsync` folgt den .NET-/Plattform-Default-Redirects des gemeinsamen `HttpClient`. Es wird nicht ausgewertet, welches Schema die finale Antwort-URL hatte.

## `FeedSearchService`
Datei: `src/Reporter.Core/Services/FeedSearchService.cs` (305 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SearchAsync(string, CancellationToken)` | public | Verzeichnis-Suche (feedsearch.dev, `https://feedsearch.dev/api/v1/search`) plus Autodiscovery als Fallback; gemeinsames 2-s-Zeitbudget pro Aufruf; wirft `FeedSearchUnavailableException` nur wenn beide Quellen scheitern; Dedup/Sortierung nach `MatchKind`, Score, URL |
| `SearchDirectoryAsync` | private | GET auf Verzeichnis-Endpunkt, JSON-Parsing, `bozo`-Filter |
| `DiscoverFeedsAsync` | private | GET auf die eingegebene URL mit `Accept: text/html`; nutzt **`response.RequestMessage.RequestUri`** (finale URL nach Redirects, Z. 182/189) als Basis; bei Feed-Content-Type direkter Treffer, bei HTML `<link rel="alternate">`-Extraktion, sonst Standard-Pfad-Probes |
| `ProbeStandardPathsAsync` | private | Probiert `/feed`, `/rss`, `/rss.xml`, `/atom.xml`, `/feed.xml`, `/index.xml` gegen den Origin; Redirects werden implizit gefolgt, finale URL übernommen (Z. 236) |
| `ExtractFeedLinks`, `IsFeedMediaType`, `GetString` | private static | Regex-basierte HTML-/JSON-Hilfen (Regex-Timeout 1 s) |

**Transportbezug:** Redirects folgen Plattform-Default; die finale (ggf. hochgestufte) URL fließt in `FeedSearchResult.FeedUrl` ein. Kein Schema-Bewusstsein, keine HTTPS-Präferenz.

## `FeedIconService`
Datei: `src/Reporter.Core/Services/FeedIconService.cs` (154 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `FindFaviconUrlAsync(string, CancellationToken)` | public | Lädt Site-HTML (`Accept: text/html`), extrahiert `<link rel="icon|shortcut icon|apple-touch-icon">`, ergänzt `/favicon.ico`-Fallback am Origin, verifiziert jeden Kandidaten per GET |
| `TryFindFaviconUrlAsync(string, string?, CancellationToken)` | public | Isolierte Variante (niemals throwend); Site-Auflösung über `FeedSiteResolver.ResolveSiteUrl` |
| `ExtractIconLinks` | private static | Regex-Extraktion, nur http/https-Kandidaten |
| `VerifyAsync` | private | GET pro Kandidat, Erfolg = 2xx |

**Transportbezug:** alle Requests über den gemeinsamen `HttpClient`; Redirects implizit. Es wird nicht geprüft/gespeichert, über welches Schema das Icon schließlich geladen wurde.

## `ItemImageService`
Datei: `src/Reporter.Core/Services/ItemImageService.cs` (232 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ResolveImageUrl(SyndicationItem, string?, string?, string?)` | public | Kandidatenpriorität: enclosure (image/*) → media:thumbnail/content → itunes:image → erstes `<img src>` im Content; relative URLs gegen Item-Link bzw. Feed-URL aufgelöst; nur http/https |
| `TryDownloadImageAsync(string, CancellationToken)` | public | GET mit `ResponseHeadersRead`; nur `image/*`-Content-Type; hartes Limit **5 MB** (`MaxImageBytes`, Z. 18) sowohl über Content-Length als auch capped Stream-Read; Fehler → `null` (isoliert) |
| `ExtractFirstImageUrl(string?)` | public static | Regex-Extraktion des ersten `<img src>`; geteilt mit `ItemRepository.ExtractImageUrl` |
| `ResolveMediaRssUrl`/`ResolveItunesImageUrl`/`IsImageMediaContent`/`ResolveCandidateUrl`/`TryResolveAgainst`/`ReadCappedAsync` | private static | Auflösungs- und Lesehilfen |

**Transportbezug:** Download über den gemeinsamen `HttpClient`; das 5-MB-Limit ist ein bereits vorhandenes Ressourcenlimit (relevant für die #227-Abgrenzung). Keine Schema-Behandlung.

## `FeedUrlValidator`
Datei: `src/Reporter.Core/Services/FeedUrlValidator.cs` (21 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `IsValidFeedUrl(string)` | public static | Akzeptiert ausschließlich absolute http/https-URIs; keine weitere Schema-Logik |

Verwendet von `FeedsViewModel` (Search/Add, `TryResolveSearchUrl` in `FeedsViewModel.Search.cs` Z. 203) und `FeedDetailViewModel` (`SaveEditAsync`, ~Z. 705 ff.).

## `ArticleHtmlBuilder`
Datei: `src/Reporter.Core/Services/ArticleHtmlBuilder.cs` (76 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Build(string, IReadOnlyList<string>, int)` | public static | Komponiert das vollständige HTML-Dokument für das Artikel-WebView mit Inline-CSS (Light/Dark über `prefers-color-scheme`) und **CSP-Meta-Tag** (Z. 38): `default-src 'none'; style-src 'unsafe-inline'; img-src * data: blob:; font-src 'none'; script-src 'none';` |

**Transportbezug:** `img-src *` erlaubt beliebige Remote-Bilder (http und https) im WebView; `script-src 'none'`, `font-src 'none'`, `default-src 'none'` blockieren andere Subressourcen. Die CSP ist statisch im String hartcodiert.

## `ArticleHtmlSanitizer`
Datei: `src/Reporter.Core/Services/ArticleHtmlSanitizer.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Sanitize(string?, bool forOffline, ItemImage? localImage = null)` | public static | **Regex-basierter** Best-Effort-Sanitizer (kein Parser — die parserbasierte Sanitization ist Scope von #225): entfernt script/iframe/style/object/embed/form/applet/audio/video, `on*`-Handler, `javascript:`; im Offline-Modus werden `<a>` durch Text und `<img>` entfernt bzw. das erste Bild durch das lokale `data:`-Bild ersetzt |

**Transportbezug:** Online (`forOffline: false`) bleiben Remote-`<img>`-URLs im HTML — sie werden vom WebView geladen (daher CSP `img-src *`). Aufgerufen in `src/Reporter/ViewModels/ArticleDetailViewModel.cs` Z. 355 (`forOffline: !IsOnline`).

## `WebViewNavigationGuard`
Datei: `src/Reporter.Core/Services/WebViewNavigationGuard.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `IsExternalUrl(string?)` | public static | http/https = extern |
| `DecideAction(string?, bool)` | public static | Externe Navigation: online `CancelAndOpenExternally` (System-Browser via `Browser.OpenAsync` in `ArticleDetailPage.xaml.cs` Z. 72–80), offline `CancelAndShowOfflineHint`; lokale Loads `Proceed` |

**Hinweis:** Der Guard gilt nur für *Navigation* (Link-Klicks), nicht für Subressourcen wie `<img>` — diese werden von der WebView-Engine ohne Guard geladen und nur durch die CSP begrenzt.

## `FeedSiteResolver`
Datei: `src/Reporter.Core/Services/FeedSiteResolver.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ResolveSiteUrl(string, string?)` | public static | Fallback der Site-URL auf die Authority der Feed-URL; verwendet von `FeedIconService.TryFindFaviconUrlAsync` |

## `FeedsViewModel` / `FeedsViewModel.Search` (Hinzufügen von Feeds)
Dateien: `src/Reporter.Core/ViewModels/FeedsViewModel.cs`, `src/Reporter.Core/ViewModels/FeedsViewModel.Search.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SearchAsync` | private | Validiert/normalisiert Eingabe (`TryResolveSearchUrl`): direkte http/https-URL oder Domain-Normalisierung **mit fest verdrahtetem `https://`-Präfix** (`TryNormalizeDomainUrl`, Z. 214–231 — einzige bestehende HTTPS-Präferenz); startet Suche, Direct-Add-Angebot bei leerem/fehlgeschlagenem Suchlauf |
| `DirectAddAsync` | private | Direktes Persistieren ohne Suche |
| `TryPersistNewFeedAsync(string, string, string?)` | private | Duplikatprüfung per `GetByUrlAsync(url)` (exakter String!), Favicon-Lookup, `AddAsync` mit Defaults (`HealthStatus = Ok`); speichert die URL unverändert wie eingegeben/gefunden |
| `SubscribeResultAsync` | private | Abo eines Suchergebnisses über dessen `FeedUrl` |
| `ConfirmDirectAddAsync` | public property | Callback in den Page-Code-Behind (`FeedsPage.xaml.cs` Z. 117) |

## `FeedDetailViewModel` (Bearbeiten von Feeds, Health-Anzeige)
Datei: `src/Reporter.Core/ViewModels/FeedDetailViewModel.cs` (871 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SaveEditAsync` | private (Z. 713) | Edit-Sheet speichern: `FeedUrlValidator.IsValidFeedUrl(EditUrl.Trim())` als einzige Validierung, dann `IFeedRepository.UpdateAsync` mit neuer URL — keine Schema-/Upgrade-Behandlung |
| `GetFeedMessage(FeedListItem)` | public (Z. 491–509) | Mappt `LastMessageKind` auf lokalisierte `AppResources.FeedErrorKind*`/`FeedWarningKind*`-Strings und hängt die rohe `LastMessage` als zweiten Absatz an |
| `RenameFeedAsync`/`ChangeFeedCategoryAsync`/`DeleteFeedAsync` | public | Feed-Aktionen aus dem ActionSheet |
| `MakeUniqueOptionLabels` | public static | Eindeutige ActionSheet-Labels |
| `RefreshAsync`/`LoadMoreAsync`/… | private | Paging/Sync des Artikel-Lists |

## `MauiProgram` (HttpClient-Registrierung)
Datei: `src/Reporter/MauiProgram.cs`

Z. 93: `.AddSingleton<HttpClient>(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(30) })` — **ein einziger gemeinsamer `HttpClient` als Singleton, ohne expliziten `HttpMessageHandler`**, ohne Redirect-Konfiguration (es gelten die Plattform-Defaults des jeweiligen Handlers: Redirects werden gefolgt, Schema-Downgrades plattformabhängig). Z. 94–98: `FeedSearchService` (mit optionalem Endpoint-Override aus `REPORTER_FEEDSEARCH_ENDPOINT`), `FeedIconService`, `ItemImageService`, `FeedSyncService` erhalten denselben Client per Konstruktorinjektion.
