<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Umsetzungsplan: HTTP-Feeds unter iOS sicher, transparent und HTTPS-bevorzugt (Issue #226)

## Übersicht

Der zentrale gemeinsame `HttpClient` erhält eine explizite, plattformübergreifend einheitliche Redirect-/Schema-Pipeline: HTTP→HTTPS- und schema-gleiche Redirects werden kontrolliert gefolgt, HTTPS→HTTP-Downgrades werden verworfen und als verständlicher lokalisierter Fehler sichtbar. HTTPS wird nicht mehr im Hintergrund oder beim Sync erkundet, sondern ausschließlich als nutzerbestätigter Upgrade-Vorschlag beim Hinzufügen, beim Übernehmen eines Suchergebnisses und beim Speichern einer bearbeiteten Feed-URL. Der Transportzustand wird vollständig aus dem gespeicherten URL-Schema abgeleitet — ohne EF-Migration und ohne persistente Probe-Zustände; HTTP-Feeds bleiben nutzbar und werden sichtbar als unverschlüsselt gekennzeichnet. Remote-Subressourcen im Artikel-WebView werden erst zusammen mit der Korrektur der Online-Erstbild-Substitution per CSP verschärft, damit lokal vorhandene Bilder nicht regressieren.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein Feed-Netzwerkzugriff (Feed-XML-Sync, Feed-Suche/Autodiscovery, Favicon-Abruf, Artikelbild-Abruf) samt Redirect-Kette; ergänzend remote eingebettete `<img>`-Subressourcen in der Artikeldarstellung eines einzelnen Artikels. Für die HTTPS-Präferenz ist die Verarbeitungseinheit eine einzelne vom Nutzer ausgelöste URL-Aktion: Direkt-Hinzufügen, Übernehmen eines Suchergebnisses oder Speichern im Edit-Sheet. |
| Auslösende Ereignisse | Nutzeraktionen (Feed hinzufügen, Suchergebnis abonnieren, Feed-URL bearbeiten/speichern, suchen), manueller/automatischer Sync (`FeedSyncService`, `BackgroundRefreshService`), Favicon-/Bildabruf (`FeedIconService`, `ItemImageService`), Artikeldarstellung im WebView. |
| Erwartete Wirkung | HTTPS wird erkennbar bevorzugt, wenn eine explizit eingegebene HTTP-URL schema-getauscht per HTTPS eine feed-artige 2xx-Antwort liefert **und** der Nutzer dem sichtbaren Upgrade-Vorschlag zustimmt; die bestätigte HTTPS-URL wird dann als normale `Feed.Url` gespeichert. Bei Ablehnung oder erfolgloser Probe bleibt die HTTP-URL unverändert. HTTPS→HTTP-Downgrades werden nicht gefolgt und verständlich gemeldet. Aktiv gespeicherte HTTP-Feeds sind auch bei erfolgreichem Sync dauerhaft gekennzeichnet. `docs/app-store-review.md` beschreibt Implementierung, kompensierende Maßnahmen und Restrisiken synchron. |
| Umgang mit fehlenden Objekten | Persistenter Transportzustand: **nicht erzeugen** — die Produktentscheidung ist die Ableitung aus `Feed.Url` (`http` = unverschlüsselt bezogen, `https` = verschlüsselt bezogen); es gibt keine neue Spalte und keine Migration. HTTPS-Probe-Entscheidung: **nicht persistieren** — sie gilt nur für die gerade laufende Nutzeraktion; negative oder abgebrochene Proben werden verworfen und beim nächsten Hinzufügen/Übernehmen/Speichern erneut geprüft. Feed-Objekt beim Hinzufügen: erst nach der Upgrade-Entscheidung mit der final bestätigten URL **erzeugen**. Feed-Objekt beim Bearbeiten: vorhandenes Objekt **wiederverwenden** und nur dessen `Url`/Edit-Felder aktualisieren. Fehlender UI-Bestätigungs-Callback: Upgrade **verwerfen** und die ursprüngliche HTTP-URL verwenden — niemals still upgraden. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine parserbasierte HTML-Sanitization | Eigentümer: Issue #225; Abhängigkeit wird dokumentiert, nicht umgesetzt. | bestätigt |
| 2 | Keine einheitlichen Byte-/Content-Type-/Timeout-/allgemeinen Ressourcenlimits | Eigentümer: Issue #227; hier liegt nur die sicherheitsrelevante Schema-Semantik. Die vorhandenen Limits (5 MB Bilder, 2-s-Suchbudget, 30-s-Client-Timeout) bleiben unverändert. Die vorläufige Redirect-Hop-Begrenzung auf 5 Hops ist eine Sicherheitsbegrenzung dieses Issues und wird ausdrücklich als zu übernehmender #227-Referenzwert markiert. | bestätigt |
| 3 | Keine Reduktion sensibler URL-Bestandteile in Debugberichten | Eigentümer: Issue #231; dieses Issue vermeidet nur neue sensitive Transportdetails in Logs/UI. Neue Fehlertexte und der Upgrade-Dialog verwenden höchstens Schema/Host/Port, keine Credentials, Pfade oder Queries. | bestätigt |
| 4 | Keine Domain-Whitelist, keine implizite HTTP-Blockade, keine Abschwächung der TLS-Zertifikatsvalidierung, keine nutzerseitige Vertrauensausnahme, kein zentrales Backend/Proxy | Verbindliche Produktentscheidung aus #224 bzw. Anforderung: HTTP-only-Feeds müssen nutzbar bleiben, TLS-Validierung wird nicht geschwächt. | bestätigt |
| 5 | Keine Titeländerung des Features gegenüber der Kundenanforderung | Festlegung der Anforderung. | bestätigt |
| 6 | Kein HTTPS-Endpunkt und keine Zertifikatsinfrastruktur im E2E-`StubFeedServer` | Der E2E-Server bleibt der HTTP-only-Testserver und deckt genau die Klartext-Szenarien ab, für die `NSAllowsArbitraryLoads` existiert. HTTPS-Upgrade-/Downgrade-Pfade werden durch hermetische Pipeline-/Service-/ViewModel-Tests und — soweit die Umgebung es zulässt — dokumentierte manuelle HTTPS-Nachweise abgedeckt, nicht durch einen falschen E2E-Anspruch. | bestätigt |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|------------------|------------|
| HTTPS-Präferenz | **Nutzerbestätigter Upgrade-Vorschlag ausschließlich im Kontext von Direkt-Hinzufügen, Abonnieren eines Suchergebnisses und Speichern einer bearbeiteten Feed-URL.** Nur wenn die eingegebene bzw. zu speichernde URL explizit das Schema `http` hat, ruft `FeedHttpsUpgradeService` einmalig die schema-getauschte HTTPS-URL ab. Bei positivem Ergebnis fragt die UI sichtbar per Plattform-`DisplayAlert`, ob HTTPS verwendet werden soll. Zustimmung speichert die bestätigte schema-getauschte HTTPS-URL als normale `Feed.Url`; Ablehnung, fehlender Callback oder erfolglose Probe speichern unverändert die HTTP-URL. | Das ist die vom Issue erlaubte einfache Produktentscheidung: keine stille Umschreibung, keine Sync-Zeit-Parallelprobe, keine Hintergrundprobe, keine Negative-State-Persistenz, keine EF-Migration und kein Same-feed-Vergleich. Die Zusatzlatenz ist auf eine bewusste Nutzeraktion und ein kurzes Timeout begrenzt. |
| Probe-Kriterium und Ziel-URL | Die Probe ist ein GET mit `HttpCompletionOption.ResponseHeadersRead`, verkettetem 5-s-Probe-Timeout und dem äußeren CancellationToken. Positiv ist nur eine 2xx-Antwort, die mit denselben XML-/Feed-Reader-Regeln wie der Sync als Feed parsebar ist. Fehler jeder Art — nicht-2xx, TLS-/Zertifikatsfehler, Redirect-Überlauf, abgelehntes Downgrade, Timeout, Parsefehler, Cancellation durch das Probe-Timeout — ergeben `null` und damit keinen Vorschlag. Als Ziel wird nur das Schema getauscht: impliziter HTTP-Standardport wird zum impliziten HTTPS-Standardport, ein explizit geschriebener Port bleibt unverändert; Userinfo, Host, Pfad, Query und Fragment bleiben unverändert. Ob ein Default-Port explizit geschrieben wurde (z. B. `:80`), muss anhand des ursprünglichen URI-Texts bzw. der Authority erkannt werden, weil `Uri.IsDefaultPort` implizite und explizite Default-Ports nicht unterscheidet. Der Vorschlag ist immer diese schema-getauschte URL, nicht eine Redirect-Ziel-URL. | Ein parsebares Feed-Dokument ist ein ausreichendes „feed-artig"-Kriterium, ohne komplexe Inhaltsvergleiche. Keine Port-Raterei und keine Übernahme fremder Redirect-Ziele halten die Entscheidung klein und erklärbar. Explizite Ports bleiben erhalten, damit lokale/verwaltete Spezialserver nicht falsch umgeschrieben werden. |
| Transparenz und Reversibilität der Upgrade-Entscheidung | Ein akzeptiertes Upgrade ist allein an der normal gespeicherten `Feed.Url` erkennbar; es gibt keinen versteckten zweiten URL- oder Probe-Zustand. Der Nutzer kann die Feed-Adresse später im Edit-Sheet wieder auf HTTP ändern. Beim Speichern wird dann erneut geprüft und ggf. erneut sichtbar gefragt; erst eine erneute Ablehnung bzw. eine erfolglose Probe lässt die bewusst eingetragene HTTP-Adresse gespeichert. | Das erfüllt Transparenz/Reversibilität ohne Negativzustand oder Migration. Die erneute Frage ist bewusst Teil der gewählten einfachen Produktentscheidung, weil abgelehnte Proben nicht dauerhaft unterdrückt werden. |
| Serverseitige Redirects bei der Suche | Die bestehende Übernahme finaler Redirect-URLs in `FeedSearchService` bleibt unverändert. Wenn eine gesuchte HTTP-Adresse serverseitig auf HTTPS umleitet, kann das Suchergebnis daher bereits eine HTTPS-`FeedUrl` tragen. Das ist kein versteckter Probe-Upgrade-Pfad: Die resultierende URL wird vor dem Abonnieren in der Suchtrefferkarte angezeigt und stammt aus einer ausdrücklichen Server-Weiterleitung. Der neue Bestätigungsdialog gilt nur für die schema-getauschte Probe einer noch explizit vorliegenden HTTP-Feed-URL. | Diese Unterscheidung verhindert einen Widerspruch zwischen bestehender Autodiscovery und dem Verbot stiller Umschreibung: Die App erfindet keine neue Zieladresse, sondern zeigt das vom Server erreichte Ergebnis an. |
| Bestehende HTTP-Feeds | Für bestehende HTTP-Feeds ist die sichtbare HTTP-Kennzeichnung das vollständige Produktverhalten. Es gibt keinen automatischen Upgrade-Versuch im Sync und keine erneute Probe im Hintergrund. Erst wenn der Nutzer die Adresse im Edit-Sheet tatsächlich ändert und speichert, wird die geänderte HTTP-URL nach denselben Regeln geprüft und ein positiver Treffer sichtbar angeboten; das Speichern einer unveränderten Adresse probt nicht erneut und fragt nicht erneut. | Diese Entscheidung liegt innerhalb der Issue-Optionen und vermeidet Migration, Negativzustände und wiederholte Hintergrundaufrufe. Sie ist transparent: Unverschlüsselt abonnierte Feeds bleiben erkennbar, eine Verbesserung erfolgt nur auf erneute Nutzerhandlung hin. |
| Transportzustand und Kennzeichnung | `FeedListItem.IsInsecureTransport` wird direkt aus dem Schema der gespeicherten `Url` abgeleitet; `Feed` und die Datenbank bleiben unverändert. Ein statischer, nicht interaktiver lokalisierter Chip „Unverschlüsselt (HTTP)" erscheint auf der Feed-Karte und im Detail-Header. | Die gespeicherte URL ist die einzige verlässliche, einfache Wahrheit. Es gibt keine Migration, keine Gleichzeitigkeitsprobleme durch Probe-Felder und keine verlorenen Updates. Wenn ein HTTP-Feed später per Redirect auf HTTPS ausgeliefert wird, kennzeichnet der Chip weiterhin den unverschlüsselten Bezug der abonnierten URL — das ist bewusst konservativ. |
| Redirect-/Schema-Verhalten | Eigener `DelegatingHandler` `FeedTransportHandler` um einen Inner-Handler mit `AllowAutoRedirect = false`; der Redirect-Loop (max. **5 Hops**) ist eigenimplementiert und auf iOS, MacCatalyst und Windows identisch. | Plattform-Defaults sind gerade bei Schema-Downgrades nicht eindeutig. Ein expliziter Loop ist hermetisch testbar und benötigt keine neue externe Abhängigkeit. |
| Inner-Handler und Cookies | `new HttpClientHandler { AllowAutoRedirect = false }` auf allen Plattformen. `UseCookies` wird **nicht** verändert; das bisherige Cookie-Verhalten des Plattform-Handlers bleibt bewusst erhalten. Der eigene Klon entfernt bei Originwechseln nur die im ursprünglichen Request explizit gesetzten Header `Authorization`, `Cookie` und `Proxy-Authorization`. Origin bedeutet hier Schema, normalisierter Host und effektiver Port. | Es gibt keine fachliche Begründung, Cookies zu deaktivieren; eine stillschweigende Änderung könnte Feeds mit sitzungsbasierten Weiterleitungen beschädigen. Die Header-Filterung ist minimale Defense-in-Depth, ohne das bestehende Handler-Verhalten umzudefinieren. Sie verhindert zusätzlich, dass explizit gesetzte Credentials bei einem Port- oder Schema-Wechsel an einen technisch anderen Dienst desselben Hosts wandern. |
| Downgrade-Meldung | Der Handler wirft bei HTTPS→HTTP-Redirect eine eigene `SecureTransportException`; `FeedSyncErrorKind.Classify` bildet den Grund `Downgrade` auf den neuen Wert `HttpsDowngradeBlocked` ab. Meldungen enthalten ausschließlich Schema und Host/Port von Quelle und Ziel — niemals Pfad, Query, Fragment oder Userinfo. | Ohne eigene Ausnahme wäre die Sicherheitsablehnung von generischen Netzwerkfehlern nicht unterscheidbar. Der vorhandene persistierbare Kind-/Lokalisierungsmechanismus wird wiederverwendet. |
| Redirect-Matrix (verbindlich) | 301/302/303/307/308 werden verarbeitet. `http→http`, `https→https` und `http→https` werden same-host und cross-host gefolgt; `https→http` wird same-host und cross-host abgelehnt. Wird in einer Kette nach einem erreichten HTTPS-Hop erneut auf HTTP verwiesen, gilt das als Downgrade. Nicht-http(s)-Ziele werden nicht gefolgt; die Redirect-Antwort wird dann als finale Antwort an den Aufrufer weitergereicht. Kettenlänge max. 5 Hops. | Cross-host-Upgrades sind für reale Feeds nötig (CDN/URL-Umzüge), Downgrades sind dagegen immer eine Verschlechterung. Die nicht verfolgte Nicht-http(s)-Antwort bleibt für Aufrufer ein normaler HTTP-Status statt eines neuen Fehlermodus. |
| #227-Koordination | `FeedTransportHandler.MaxRedirectHops = 5` ist eine vorläufige Sicherheitsbegrenzung dieses Issues und exakt der von #227 genannte Referenzwert. Die Konstante wird in Code-Kommentar, `app-store-review.md` und technischer Doku als **Ownership von #227** markiert: Sobald #227 zentrale Ressourcenlimits einführt, übernimmt oder ersetzt #227 die Konstante ohne Wertänderung. | Ein eindeutiger Ownership-Pfad verhindert zwei konkurrierende Redirect-Limits. Da beide Issues denselben Wert verwenden, entsteht unabhängig von der Merge-Reihenfolge kein Konflikt. |
| Upgrade-Bestätigungs-UI | Wiederverwendung des bestehenden Callback-Musters (`ConfirmDirectAddAsync`): neue `ConfirmHttpsUpgradeAsync`-Callbacks in `FeedsViewModel` und `FeedDetailViewModel`, verdrahtet in den Page-Code-Behinds mit `DisplayAlertAsync`. Es entsteht kein eigenes Overlay/Panel. Der Dialogtext nennt Host und ggf. Port, nicht Pfad/Query/Credentials. | Das Projekt besitzt bereits ein UI-freies ViewModel-Bestätigungsmuster. Plattform-Alerts sind mobil üblich, vermeiden neue Layout-/Geometrieprobleme und erzeugen keine neue Abhängigkeit. |
| Downgrade-Wirkung außerhalb des Syncs | `SecureTransportException` ist sicherheitsrelevant und darf in nutzer-ausgelösten Pfaden nicht still verschwinden: `FeedSearchService` reicht sie aus der Quellen-Isolierung durch; `FeedsViewModel` setzt beim Suchen nur für Grund `Downgrade` den vorhandenen, sichtbaren `SearchErrorMessage`-Fehlerkanal auf den lokalisierten `FeedErrorKindHttpsDowngradeBlocked`-Text statt auf die generische Such-Nichtverfügbarkeit. `RedirectOverflow` bleibt dort ein generischer Netzwerk-/Verfügbarkeitsfehler und wird nicht fälschlich als Downgrade ausgewiesen. Beim Direkt-Hinzufügen entsteht kein zusätzlicher Downgrade-Netzwerkpfad; die Upgrade-Probe für HTTP-URLs behandelt ein abgelehntes Downgrade als erfolglose Probe. Favicon- und Bildabrufe bleiben isoliert (kein Icon/Bild), weil sie keine eigenständige Nutzeraktion sind; der Downgrade wird aber auch dort niemals gefolgt. | Suche/Autodiscovery erhält eine verständliche Erklärung am etablierten Fehlerort, ohne neue Dialog-Infrastruktur. Hintergrund-Subressourcen behalten ihr bisheriges Fehlerisolation-Verhalten ohne unverschlüsselte Auslieferung. |
| Subressourcen | Von der App ausgelöste Favicon- und Artikelbild-Downloads erben die gemeinsame Pipeline. Native `Image`-Controls binden keine Remote-HTTP(S)-URLs mehr, weil plattformeigene Image-Loader Redirects außerhalb dieser Pipeline folgen könnten; Listen zeigen nur lokal bereits durch die Pipeline geladene Artikelbilder bzw. die vorhandenen Initialen-Fallbacks. Im Artikel-WebView wird die CSP nur zusammen mit einer Sanitizer-Korrektur verschärft: `ArticleHtmlSanitizer` ersetzt das erste `<img>` unabhängig von `forOffline` durch ein lokal vorhandenes `data:`-Bild; anschließend darf `ArticleHtmlBuilder` `img-src` von `* data: blob:` auf `https: data: blob:` verschärfen. | Das ist die kleinste sichere Behandlung ohne neue Cache-Infrastruktur: keine unbeobachtete zweite Transportspur in nativen Image-Loadern, keine kaputten Bildflächen und keine Regression lokaler Erstbilder. Remote-Favicons bleiben allenfalls als gespeicherte Metadaten erhalten, werden aber nicht mehr nativ nachgeladen. |
| Mac Catalyst | Gleicher Verhaltensumfang wie iOS durch plattformunabhängigen Code; beide `Info.plist`-Dateien und `NSAllowsArbitraryLoads` bleiben unverändert; Dokumentation nennt beide Plattformen. | Kein plattformspezifischer Code nötig; Dokumentationspflicht statt Zusatzimplementierung. |
| Nachweisarchitektur | Primärer automatisierter Benutzerfluss-Nachweis ist der Windows-E2E für HTTP-only-Nutzung, sichtbare Kennzeichnung und reale Redirect-Kontrolle. HTTPS-Upgrade-Service, Redirect-Matrix und Downgrade-Klassifikation werden hermetisch über die echte Handler-Pipeline sowie Service-/ViewModel-Integrationstests nachgewiesen. Für iOS ist der manuelle Simulator-Nachweis mit lokalem HTTP-only-Server der verbindliche HTTP-Kompatibilitätsnachweis. Echte HTTPS-Upgrade-/Downgrade-Beobachtungen werden nicht als automatisierter E2E behauptet. | Das ist realistisch und ehrlich: Lokale TLS-Vertrauensinstallation ist umgebungsabhängig und kein Ersatz für hermetische Tests. Die Trennung verhindert Scheinnachweise. |
| Bedingter iOS-HTTPS-Lifecycle-Blocker | Manuelle iOS-HTTPS-Beobachtung ist nur eine Ergänzung: ein geeigneter öffentlicher Feed kann den Upgrade-Vorschlag zeigen; ein echter Downgrade erfordert einen kontrollierten TLS-Endpunkt. Sind macOS/Simulator, geeigneter öffentlicher Feed oder kontrollierter TLS-Endpunkt in der Umgebung nicht verfügbar, ist dies der benannte Lifecycle-Blocker **`IOS-HTTPS-MANUAL-VERIFY`**. Er muss in `test-results.md` und im PR als nicht erbracht ausgewiesen und eskaliert werden; hermetische Tests dürfen nicht als manueller iOS-Nachweis umdeklariert werden. | Der Plan behauptet keine unmöglichen Tests. Gleichzeitig bleibt eindeutig, welcher Nachweis fehlt und dass er nicht still durch Unit-Tests ersetzt werden darf. |

## Programmabläufe

### Redirect-Verarbeitung im `FeedTransportHandler`

Verbindliche minimale Spezifikation:

1. Inner-Handler: `HttpClientHandler` mit `AllowAutoRedirect = false`; keine Änderung an `UseCookies` oder anderen Handler-Eigenschaften. Alle Requests der vier Services laufen durch `FeedTransportHandler.SendAsync`.
2. Der Handler prüft nur Antworten mit Status 301, 302, 303, 307 oder 308 und auflösbarem `Location`-Header. Relative `Location`-Werte werden gegen die aktuelle Request-URI aufgelöst. Ziele mit einem Schema außer `http`/`https` werden nicht verfolgt; die ursprüngliche Redirect-Antwort wird als finale Antwort zurückgegeben.
3. Schema-Regeln je Hop und über die Kette: `http→http`, `https→https` und `http→https` folgen; `https→http` wird abgelehnt. Sobald irgendein Hop in der Kette `https` war, ist ein späteres `http`-Ziel ebenfalls ein Downgrade. Bei Downgrade wirft der Handler `SecureTransportException` mit Grund `Downgrade` und redaktionssicherer Meldung.
4. Hop-Limit: Maximal 5 Redirect-Hops. Der sechste Folgeversuch wird nicht gesendet; der Handler wirft `SecureTransportException` mit Grund `RedirectOverflow`.
5. Request-Klon je Hop:
   - 303: Methode wird `GET`, kein Content.
   - 301/302: `POST` wird zu `GET` ohne Content; andere Methoden bleiben unverändert. Bestehender Content wird nur übernommen, wenn die Methode unverändert bleibt.
   - 307/308: Methode und Content bleiben unverändert.
   - Ein vorhandener Content wird vor der ersten Sendung einmal gepuffert, damit er bei 307/308 bzw. methodenerhaltenden 301/302-Folgen erneut gesendet werden kann. Die derzeitigen Services verwenden ausschließlich GET; diese Regel ist nur Vollständigkeit der Handler-Konvention.
   - `Version`, `VersionPolicy` und alle Einträge in `HttpRequestMessage.Options` werden in jeden Klon übernommen.
   - Request-Header und — bei übernommenem Content — Content-Header werden kopiert.
   - Bei Originwechsel werden `Authorization`, `Cookie` und `Proxy-Authorization` nicht in den Klon kopiert. Originwechsel bedeutet eine Änderung von Schema, case-insensitiv verglichenem normalisiertem Host oder effektivem Port (implizite Default-Ports werden je Schema aufgelöst). Das Handler-eigene Cookie-Verhalten bleibt davon unberührt.
6. Cancellation: Der ursprüngliche `CancellationToken` wird unverändert an jeden Hop weitergereicht; `OperationCanceledException` wird nicht in eine fachliche Fehlerklassifikation konvertiert.
7. Ressourcenfreigabe: Jede verfolgte Zwischenantwort wird nach dem Auslesen von `Location` disposed. Nur die finale Antwort wird zurückgegeben. Ihr `RequestMessage` ist der zuletzt gesendete Klon, sodass `response.RequestMessage.RequestUri` weiterhin die finale URL liefert.
8. Keine Cookie-Neudefinition: Es wird weder `UseCookies = false` gesetzt noch ein eigener Cookie-Store eingeführt. Der Handler ändert nichts an Caches, TLS-Validierung, Proxy- oder Plattformverhalten außer dem deaktivierten Auto-Redirect.

Beteiligte Klassen/Komponenten: `FeedTransportHandler`, `SecureTransportException`, `MauiProgram`

### Nutzerbestätigter HTTPS-Upgrade-Vorschlag

1. `FeedHttpsUpgradeService.TryGetHttpsUpgradeUrlAsync(url, cancellationToken)` wird nur aufgerufen, wenn `url` eine absolute URI mit explizitem Schema `http` ist. Für HTTPS-URLs, schema-lose Eingaben (die bereits bestehend zu `https://` normalisiert werden) und ungültige Werte gibt es keine Probe.
2. Der Service bildet die schema-getauschte Kandidaten-URL: Userinfo, Host, Pfad, Query, Fragment und explizit geschriebener Port bleiben gleich; ohne expliziten Port nutzt der Kandidat den HTTPS-Standardport. Die bevorzugte Implementierung ersetzt nur das validierte, case-insensitiv erkannte `http:`-Schema-Präfix im ursprünglichen URI-Text durch `https:` und lässt den Rest unverändert, statt die URI zu zerlegen und verlustbehaftet neu zusammenzusetzen. Dadurch bleibt auch ein explizit geschriebener Default-Port (z. B. `:80`) automatisch erhalten; falls dennoch eine `Uri`-Rekonstruktion verwendet wird, muss diese Unterscheidung anhand des ursprünglichen URI-Texts bzw. der Authority erfolgen, nicht allein über `Uri.IsDefaultPort`. Die Kandidaten-URL ist auch der spätere Vorschlag — Redirect-Ziele werden nicht als neue Feed-URL übernommen.
3. Der Service startet genau einen initialen GET mit `ResponseHeadersRead` auf die Kandidaten-URL über die gemeinsame Handler-Pipeline; allfällige Redirect-Folgeaufrufe entstehen ausschließlich innerhalb dieser Pipeline und gelten nicht als erneute Probe. Ein verkettetes Probe-Token bricht nach 5 Sekunden ab; ein vom Aufrufer gesetztes CancellationToken bleibt wirksam.
4. Nur bei 2xx wird der Antwortinhalt zunächst unter dem verketteten Probe-CancellationToken vollständig gepuffert (damit das 5-s-Timeout auch den Body-Download abdeckt) und anschließend aus dem Speicher mit `XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore }` — einschließlich der vorhandenen Atom-0.3-Normalisierung — als `SyndicationFeed` geparst. Ein parsebarer Feed gilt als feed-artig. Jeder andere Ausgang ergibt `null`. Eine Cancellation durch das interne Probe-Timeout zählt dabei als erfolglose Probe; eine vom Aufrufer ausgelöste Cancellation wird dagegen wie üblich propagiert und nicht als negativer Probe-Befund interpretiert.
5. Die ViewModels rufen den Service nur online und nur im Kontext der drei erlaubten Nutzeraktionen auf:
   - Direkt-Hinzufügen und das Direct-Add-Angebot nach erfolgloser Suche im `FeedsViewModel`;
   - Abonnieren eines `FeedSearchResult`, dessen `FeedUrl` explizit HTTP ist;
   - Speichern des Edit-Sheets in `FeedDetailViewModel.SaveEditAsync` nach einer tatsächlichen Änderung der Feed-Adresse; eine unverändert gebliebene Adresse wird nicht erneut geprobt.
6. Liefert der Service `null`, wird ohne weitere Meldung die ursprüngliche HTTP-URL verwendet. Liefert er eine Kandidaten-URL, ruft das ViewModel `ConfirmHttpsUpgradeAsync(originalUrl, candidateUrl)` auf. Der Page-Code-Behind zeigt einen lokalisierten Plattform-Alert mit Host/Port des Kandidaten und den vorhandenen Ja/Nein-Schaltflächen.
7. Bei „Ja" wird die Kandidaten-URL als normale Feed-URL weiterverwendet und erst danach Duplikatprüfung/Persistierung ausgeführt. Bei „Nein", fehlendem Callback oder Dialogfehler wird die ursprüngliche HTTP-URL weiterverwendet. Es gibt keinen gespeicherten Negativzustand; eine spätere gleiche Nutzeraktion darf erneut proben.
8. Wartesituation: Die laufende Nutzeraktion wartet maximal das 5-s-Probe-Timeout. Es entsteht kein persistenter Zwischenzustand. Nach internem Probe-Timeout wird dieselbe Aktion mit der ursprünglichen HTTP-URL fortgesetzt; der Nutzer muss nichts erneut auslösen. Eine externe Cancellation bricht die Aktion dagegen ab. Die Kommandos bleiben durch die vorhandene `AsyncRelayCommand`-Ausführung vor parallelem Mehrfachstart geschützt.

Beteiligte Klassen/Komponenten: `IFeedHttpsUpgradeService`, `FeedHttpsUpgradeService`, `FeedsViewModel`, `FeedDetailViewModel`, `FeedsPage.xaml.cs`, `FeedDetailPage.xaml.cs`, `AppResources`

### Downgrade-Ablehnung beim Sync

1. Server antwortet beim Sync eines HTTPS-Feeds mit Redirect `https→http` direkt oder nach einem vorangegangenen `http→https`-Hop in derselben Kette.
2. `FeedTransportHandler` bricht mit `SecureTransportException` (Grund `Downgrade`) ab.
3. `FeedSyncErrorKind.Classify` bildet die Ausnahme auf `HttpsDowngradeBlocked` ab; `FeedHealthUpdate` setzt Health `Error`, `LastMessageKind = HttpsDowngradeBlocked` und eine redaktionssichere technische Kurzmeldung.
4. Die UI nutzt den bestehenden Meldungsweg: `ButtonShowMessage` im ActionSheet, `GetFeedMessage` liefert den neuen lokalisierten `AppResources.FeedErrorKindHttpsDowngradeBlocked`-Text plus technischer Kurzmeldung. Bereits gespeicherte Artikel bleiben erhalten; es gibt keinen HTTP-Fallback.

Beteiligte Klassen/Komponenten: `FeedTransportHandler`, `FeedSyncErrorKind`, `FeedSyncService`, `FeedDetailViewModel`, `AppResources`

### Downgrade-Ablehnung in Suche/Autodiscovery/Hinzufügen

1. `FeedSearchService` fängt Netzwerkfehler seiner Quellen weiterhin isoliert ab, lässt `SecureTransportException` aber durchfallen, weil sie kein Verfügbarkeits-, sondern ein Sicherheitsbefund ist. Das gilt auch im `HttpRequestException`-Catch der Standardpfad-Probes.
2. `FeedsViewModel` erkennt `SecureTransportException` mit Grund `Downgrade` in der Such-Fehlerbehandlung gesondert und setzt die sichtbare `SearchErrorMessage` auf den lokalisierten `FeedErrorKindHttpsDowngradeBlocked`-Text statt auf die generische Such-Nichtverfügbarkeit; keine sensitive Pfad-/Query-Angabe. Grund `RedirectOverflow` erhält keinen Downgrade-Text und bleibt im generischen Netzwerk-/Verfügbarkeitskanal.
3. Ein per Direct-Add gespeicherter HTTPS-Feed löst den Downgrade typischerweise erst beim ersten Sync aus; dann greift der reguläre Health-/Meldungspfad. Direct-Add selbst erzeugt keinen zusätzlichen Netzwerkzugriff außer der optionalen HTTPS-Probe für eingegebene HTTP-URLs, und diese Probe behandelt ein abgelehntes Downgrade wie jeden anderen Fehlschlag als `null`.

Beteiligte Klassen/Komponenten: `FeedSearchService`, `FeedsViewModel`, `FeedTransportHandler`, `AppResources`

### HTTP-Kennzeichnung in der UI

1. `FeedListItem.IsInsecureTransport` ist `true`, wenn die gespeicherte `Url` das Schema `http` hat; sonst `false`. Es gibt keine weiteren Zustände.
2. `FeedsPage.xaml`: nicht interaktiver Chip „Unverschlüsselt (HTTP)" in einer eigenen Zeile direkt unter dem vorhandenen Health-Badge der Feed-Karte, `IsVisible` an `IsInsecureTransport`, Text per `AppResources`. Layout und visuelle Sprache verwenden das bereits vorhandene `Border`-/`HorizontalStackLayout`-Muster des Health-Badges mit den vorhandenen Warning-Farben (`LightStatusWarningTint`/`DarkStatusWarningTint`, `LightStatusWarningText`/`DarkStatusWarningText` und Warning-Punkt) per `AppThemeBinding`; die eigene Zeile vermeidet horizontale Verdrängung auf 390-pt-Breite und es entsteht keine neue Listen- oder Aktionsstruktur.
3. `FeedDetailPage.xaml`: derselbe nicht interaktive Chip in einer eigenen Zeile direkt unter dem vorhandenen Health-Badge im Header, ebenfalls an `Feed.IsInsecureTransport` bzw. der gebundenen `FeedListItem`-Eigenschaft und mit denselben Warning-Farben.
4. Der Chip ist rein informativ, besitzt kein eigenes Touch-Target und verändert die bestehenden kartenbasierten `TapGestureRecognizer`/`DisplayActionSheet`-Interaktionen nicht. Eine erfolgreiche HTTPS-Speicherung lässt den Chip beim nächsten UI-Refresh verschwinden, weil die gespeicherte URL nun `https` ist.

Beteiligte Klassen/Komponenten: `FeedListItem`, `FeedsPage.xaml`, `FeedDetailPage.xaml`, `AppResources`

### Subressourcen-Behandlung

1. Favicons und Artikelbilder bleiben in `FeedIconService` und `ItemImageService` beim von der App ausgelösten Abruf unverändert und erben Upgrade-Folgen/Downgrade-Schutz über die gemeinsame Handler-Pipeline. Fehler bleiben wie bisher isoliert. Native `Image`-Controls erhalten dagegen keine Remote-HTTP(S)-URL mehr: Sie zeigen nur lokale/inline Quellen oder die vorhandenen Initialen-/Platzhalter-Fallbacks, damit der plattformeigene Bild-Loader keine zweite, unkontrollierte Redirect-Spur eröffnet.
2. `ArticleHtmlSanitizer.Sanitize` ersetzt das erste `<img>` durch das lokale `data:`-Bild, wenn `localImage` vorhanden ist — unabhängig von `forOffline`; enthält der Content kein `<img>`, wird wie bisher ein Header-Bild vorangestellt. Der Offline-Pfad entfernt weiterhin Links und alle übrigen Bilder; der Online-Pfad belässt übrige Remote-Bilder im HTML.
3. Erst mit dieser Korrektur verschärft `ArticleHtmlBuilder.Build` die CSP auf `default-src 'none'; style-src 'unsafe-inline'; img-src https: data: blob:; font-src 'none'; script-src 'none';`.
4. Wirkung online: lokal vorhandenes Erstbild bleibt sichtbar, HTTPS- und `data:`-Bilder bleiben sichtbar, Klartext-Nachladebilder werden blockiert. Offline bleibt das Verhalten unverändert.

Beteiligte Klassen/Komponenten: `ArticleHtmlSanitizer`, `ArticleHtmlBuilder`, `ArticleDetailViewModel`, `FeedIconService`, `ItemImageService`

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `FeedTransportHandler` | Klasse (`DelegatingHandler`, `src/Reporter.Core/Services`) | Eigenimplementierter minimaler Redirect-Loop gemäß verbindlicher Spezifikation: Schema-Matrix, max. 5 Hops, Request-Klon inklusive Methoden-/Header-/Options-Regeln, Cancellation, Dispose. |
| `SecureTransportException` | Klasse (`HttpRequestException`-Ableitung, `src/Reporter.Core/Services`) | Ausnahme für abgelehntes HTTPS→HTTP-Downgrade und Redirect-Überlauf; trägt den maschinell auswertbaren Grund als `SecureTransportReason Reason { get; }` und eine redaktionssichere Meldung. Die Ableitung ordnet sie als Transportfehler ein, darf sie aber nicht in Quellen-Isolationen verschwinden lassen. |
| `SecureTransportReason` | Enum (`src/Reporter.Core/Services`) | `Downgrade`, `RedirectOverflow`. |
| `IFeedHttpsUpgradeService` | Interface (`src/Reporter.Core/Interfaces`) | Abstraktion der einmaligen nutzeraktionsgebundenen HTTPS-Probe für testbare ViewModels. |
| `FeedHttpsUpgradeService` | Klasse (`src/Reporter.Core/Services`) | Bildet die schema-getauschte HTTPS-Kandidaten-URL und prüft sie per GET/`ResponseHeadersRead`, 5-s-Timeout, 2xx und Feed-Parse; zustandslos. |
| `TestFeedServer.py` | Testskript (`scripts/devtools`, Python-stdlib only) | Manueller iOS-Nachweis: HTTP-only-Testserver mit statischem Feed, Redirect-Kette und Loop-Zähler; bewusst kein TLS. |

## Änderungen an bestehenden Klassen

### `FeedListItem` (Anzeigemodell)

- **Neue Eigenschaften:** `IsInsecureTransport` (`bool`, get) — abgeleitet aus `Url`: `true` bei Schema `http`, sonst `false`.
- **Keine neuen Persistenzfelder:** `TransportProbeState`, `UpgradedUrl` und vergleichbare Zustände entfallen vollständig.

### `Feed` (Domänenmodell und EF-Entity)

- Keine Änderung. `Feed.Url` bleibt die einzige gespeicherte Feed-Adresse.

### `FeedSyncErrorKind`

- **Neue Werte:** `HttpsDowngradeBlocked = "HttpsDowngradeBlocked"` — aktiv abgelehnte HTTPS→HTTP-Umleitung.
- **Geänderte Methoden:** `Classify` — `SecureTransportException` mit Grund `Downgrade` → `HttpsDowngradeBlocked`; Grund `RedirectOverflow` → `Network`; Prüfung vor den bestehenden `HttpRequestException`-Regeln.

### `FeedSearchService`

- **Geänderte Methoden:** `SearchAsync` bzw. Quellen-Isolierung — `SecureTransportException` wird nicht als Verfügbarkeitsfehler verschluckt, sondern durchgereicht. Weil die Ausnahme von `HttpRequestException` ableitet, erhält auch der Kandidaten-Catch in `ProbeStandardPathsAsync` einen expliziten Ausschluss (`when (ex is not SecureTransportException)`) bzw. rethrowt diesen Typ, damit ein Downgrade nicht als bloßer toter Standardpfad weitergesucht wird. Die bestehende Übernahme finaler Redirect-URLs bleibt unverändert.

### `FeedsViewModel` / `FeedsViewModel.Search`

- **Neue Abhängigkeit:** `IFeedHttpsUpgradeService` im Konstruktor.
- **Neue Eigenschaften:** `ConfirmHttpsUpgradeAsync` (`Func<string, string, Task<bool>>?`) — Page-Callback für den sichtbaren Upgrade-Vorschlag; Parameter sind Original-URL und schema-getauschte Kandidaten-URL.
- **Geänderte Methoden:** `TryPersistNewFeedAsync` — vor Duplikatprüfung und Persistierung die URL über einen kleinen internen Upgrade-Entscheidungsablauf auflösen; dadurch sind Direct-Add, Direct-Add-Angebot und `SubscribeResultAsync` einheitlich abgedeckt.
- **Geänderte Methoden:** `SearchAsync`/`HandleSearchFailure` — `SecureTransportException` mit Grund `Downgrade` gesondert erkennen und `SearchErrorMessage` auf `AppResources.FeedErrorKindHttpsDowngradeBlocked` setzen; `RedirectOverflow` bleibt im generischen Suchfehlerpfad.

### `FeedDetailViewModel`

- **Neue Abhängigkeit:** `IFeedHttpsUpgradeService` im Konstruktor.
- **Neue Eigenschaften:** `ConfirmHttpsUpgradeAsync` (`Func<string, string, Task<bool>>?`) — gleicher Callback-Vertrag wie in `FeedsViewModel`.
- **Geänderte Methoden:** `SaveEditAsync` — nach Validierung und vor Duplikatprüfung/Update die zu speichernde explizite HTTP-URL einmalig prüfen und bei Zustimmung als HTTPS speichern; bei Ablehnung oder erfolgloser Probe unverändert HTTP speichern. Unveränderte HTTP-URLs werden beim Speichern nicht erneut geprüft; die Probe erfolgt nur nach einer tatsächlichen Adressänderung.
- **Geänderte Methoden:** `GetFeedMessage` — Mapping für `HttpsDowngradeBlocked` ergänzen.

### `FeedsPage.xaml` / `FeedsPage.xaml.cs`

- Nicht interaktiver HTTP-Chip in einer eigenen Zeile unter dem Health-Badge der Feed-Karte (`IsVisible` an `IsInsecureTransport`, `AppThemeBinding`, lokalisierter Text, kein eigenes Touch-Target).
- `ConfirmHttpsUpgradeAsync` im Konstruktor/OnBindingContext mit `DisplayAlertAsync` verdrahten; Dialogtitel/-text lokalisiert, Host/Port statt vollständiger URL.

### `FeedDetailPage.xaml` / `FeedDetailPage.xaml.cs`

- Nicht interaktiver HTTP-Chip in einer eigenen Zeile unter dem Health-Badge im Detail-Header.
- `ConfirmHttpsUpgradeAsync` analog verdrahten; keine neue Aktionszeile, kein zusätzliches Sheet.

### `ArticleHtmlSanitizer`

- **Geänderte Methoden:** `Sanitize` — Erstbild-Substitution durch `localImage` unabhängig von `forOffline` inklusive Header-Bild bei bildlosem Content; Offline-Link-/Bildentfernung unverändert.

### `ArticleHtmlBuilder`

- **Geänderte Methoden:** `Build` — CSP `img-src * data: blob:` → `img-src https: data: blob:`.

### `MauiProgram`

- **Geänderte Registrierung (Z. 93):** `HttpClient` mit Pipeline `new FeedTransportHandler(new HttpClientHandler { AllowAutoRedirect = false })`, Timeout 30 s unverändert. Keine Änderung an `UseCookies`; keine neue externe Abhängigkeit.
- **Neue Registrierung:** `IFeedHttpsUpgradeService` → `FeedHttpsUpgradeService` mit dem gemeinsamen `HttpClient`.

### `AppResources.resx` / `AppResources.de.resx` (+ Designer)

- Neue Keys in beiden Sprachen: `FeedErrorKindHttpsDowngradeBlocked`, `FeedTransportInsecureLabel`, `FeedHttpsUpgradePromptTitle`, `FeedHttpsUpgradePromptMessage` (mit Platzhalter für Host/Port, nicht vollständige URL). Vorhandene `ButtonYes`/`ButtonNo` werden wiederverwendet.
- Verbindliche Textanforderungen: Der Chip lautet en. „Unencrypted (HTTP)" / de. „Unverschlüsselt (HTTP)". Der Downgrade-Text erklärt sinngemäß, dass der Server von verschlüsseltem HTTPS auf unverschlüsseltes HTTP zurückverwiesen hat, die App dies blockiert hat und der Feed aktualisiert bzw. der Anbieter kontaktiert werden sollte. Der Upgrade-Dialog fragt sinngemäß „HTTPS verwenden?" und erklärt, dass dieselbe Feed-Adresse verschlüsselt unter `{0}` (Host/Port) erreichbar ist und die sichere Adresse verwendet werden soll; keine technische Exception und keine vollständige URL.

### `StubFeedServer` (E2E-Testinfrastruktur, bleibt HTTP-only)

- **Neue Endpunkte/Zähler:** `/redirect-loop` als Endlosschleife mit serverseitigem Zugriffszähler, `/loop-stats` zur Zählerauswertung und `/loop-stats/reset` zur testseitigen Isolation; `/redirect-chain` als http→http-Kette auf ein gültiges Feed-Dokument als Kontrollfall; zusätzlich ein benannter, testseitig direkt les- und zurücksetzbarer Zähler für ein Klartext-Nachladebild (z. B. `/images/remote-followup.png` mit `RemoteFollowupImageHitCount`/`ResetImageHitCounts()`), damit die CSP-Blockade serverseitig statt nur visuell geprüft werden kann.

## Datenbankmigrationen

Keine. Der Transportzustand wird ausschließlich aus dem gespeicherten URL-Schema abgeleitet; es gibt weder `transport_probe_state` noch `upgraded_url` noch eine sonstige Schemaänderung.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `Feed.Url` | `FeedUrlValidator` bleibt unverändert: absolute `http`- und `https`-URIs sind zulässig. | Ungültige URL → bestehender `ErrorFeedUrlInvalid`-Fehler; keine Verschärfung gegenüber der Domain. |
| HTTPS-Probe-Auslösung | Nur absolute URLs mit explizitem `http`-Schema im Kontext der drei definierten Nutzeraktionen; keine Probe bei `https`, schema-losen Eingaben, Offline-Zustand oder Hintergrundsync. | Nicht erfüllte Bedingung → keine Probe und keine Fehlermeldung; Originalverhalten bleibt. |
| Probe-Kandidat | Nur Schema-Tausch; Userinfo/Host/Pfad/Query/Fragment unverändert; impliziter HTTP-Port → impliziter HTTPS-Port, expliziter Port einschließlich explizit geschriebenem `:80` unverändert. | Kandidat nicht absolut/ungültig → `null`, keine Probe. |
| Probe-Antwort | Nur 2xx und als Feed parsebar ist positiv. | Jeder andere Ausgang → `null`; die Nutzeraktion wird mit der ursprünglichen HTTP-URL fortgesetzt. |
| Redirect-Ziel | `Location` muss zu einer absoluten http/https-URL auflösbar sein. | Nicht-http(s)/nicht auflösbar → nicht folgen; Redirect-Antwort bleibt finale Antwort. |
| `SecureTransportException`-Texte | Nur Schema/Host/Port; keine Userinfo, kein Pfad, keine Query, kein Fragment; IDN in Punycode-Darstellung. | Verstoß wird durch Redaktionstests mit Userinfo/Query/Token/Port/IDN verhindert. |

## Konfigurationsänderungen

Keine. ATS-Konfiguration (`NSAllowsArbitraryLoads`) bleibt in beiden `Info.plist`-Dateien unverändert; die 5-s-Probezeit und das 5-Hop-Limit sind Code-Konstanten, keine Nutzer- oder App-Konfiguration.

## Seiteneffekte und Risiken

- **Zusatzaufruf nur bei Nutzeraktion:** Eine erfolglos geprüfte HTTP-URL erzeugt bei jedem erneuten Hinzufügen/Übernehmen/Speichern erneut genau einen Probe-GET. Das ist bewusst so gewählt, weil keine Negativzustände persistiert werden; der Aufruf bleibt nutzeraktionsgebunden und durch 5 s begrenzt.
- **Probe kann Spezialfälle nicht erkennen:** Ein HTTPS-Endpunkt mit abweichendem Inhalt kann theoretisch ebenfalls feed-artig sein. Der Plan akzeptiert dieses einfache Kriterium als Produktentscheidung; die Zustimmung erfolgt sichtbar durch den Nutzer, es gibt keine stille Übernahme und keine Cross-host-URL-Übernahme aus Redirects.
- **Explizite Ports:** Bei `http://host:8080/feed` wird `https://host:8080/feed` geprüft. Server mit getrennten HTTP-/TLS-Ports (z. B. 8080/8443) erzeugen daher keinen Vorschlag. Das ist bewusst einfach und vermeidet Port-Raterei.
- **HTTP-Chip ist schema-basiert:** Ein HTTP-Feed, dessen Server jeweils sofort auf HTTPS umleitet, bleibt als unverschlüsselt gekennzeichnet, solange die gespeicherte Abo-URL HTTP ist. Das ist konservativ und entspricht der gewählten Ableitung ohne neue Persistenz.
- **ViewModel-Konstruktoren ändern sich:** Bestehende `FeedsViewModelTests` und `FeedDetailViewModelTests` benötigen ein Fake des neuen Upgrade-Service. Das ist eine kontrollierte Testanpassung ohne Produktivverhalten außerhalb der Add-/Edit-Flows.
- **Redirect-Endlosschleifen/Missbrauch:** Das 5-Hop-Limit begrenzt die Kette; allgemeine Byte-/Zeitbudgets bleiben #227.
- **Cookie-Kompatibilität:** Weil `UseCookies` unverändert bleibt, soll es keine Regression für Feeds mit cookie-basierten Weiterleitungen geben. Gleichzeitig werden explizit gesetzte sensitive Header bei Originwechseln nicht blind kopiert.
- **Online-Bildverhalten ändert sich sichtbar (gewollt):** Das erste `<img>` wird auch online durch die lokale `data:`-Kopie ersetzt. Das ist Voraussetzung für die regressionsfreie CSP-Verschärfung und wird in Nutzerdoku/Release Notes vermerkt.
- **Plattform-Wirksamkeit:** Der manuelle iOS-Redirect-Loop-Zählernachweis prüft plattformnah, ob `AllowAutoRedirect = false` wirksam ist. TLS/ATS selbst werden nicht verändert.
- **E2E-Begrenzung:** HTTPS-Upgrade-/Downgrade-Nutzerflüsse können mit dem HTTP-only-E2E-Server nicht echt ausgelöst werden. Sie werden nicht als E2E behauptet; der benannte manuelle Zusatznachweis bzw. der Lifecycle-Blocker `IOS-HTTPS-MANUAL-VERIFY` ist Teil der Abschlussdokumentation.
- **Keine neue Drittanbieter-Abhängigkeit:** Kein Lizenzrisiko.

### Querschnittsliste

| Fundstelle | Entscheidung | Begründung |
|------------|-------------|------------|
| `src/Reporter/MauiProgram.cs:93` | Migriert | Zentraler Erweiterungspunkt: Handler-Pipeline mit `FeedTransportHandler` und deaktiviertem Auto-Redirect; zusätzlich Registrierung des Upgrade-Service. |
| `src/Reporter.Core/Services/FeedSyncService.cs:195` | Migriert | Der Abruf bleibt `feed.Url`, läuft aber durch die neue Pipeline; Downgrade-Ausnahmen werden klassifiziert. Keine Sync-Zeit-Probe und keine Transportpersistenz. |
| `src/Reporter.Core/Services/FeedSearchService.cs:116` | Migriert | `SecureTransportException` wird durchgereicht statt als Verfügbarkeitsfehler verschluckt; Verzeichnis-Endpunkt erbt Schema-Verhalten über die Pipeline. |
| `src/Reporter.Core/Services/FeedSearchService.cs:172` | Migriert | Wie Z. 116 — Durchreichen der Sicherheitsausnahme; Übernahme finaler URLs bleibt unverändert. |
| `src/Reporter.Core/Services/FeedSearchService.cs:230` | Migriert | Wie Z. 116 — Durchreichen der Sicherheitsausnahme bei Pfad-Probes; kein zusätzliches Probe-Budget im 2-s-Suchbudget. |
| `src/Reporter.Core/Services/FeedIconService.cs:55` | Bewusst unverändert | Erbt Schema-Schutz über die Pipeline; Fehlerisolation bleibt ausreichend, weil Favicons keine eigenständige Nutzeraktion sind. |
| `src/Reporter.Core/Services/FeedIconService.cs:146` | Bewusst unverändert | Wie oben — Verifikations-GETs folgen automatisch der Matrix. |
| `src/Reporter.Core/Services/ItemImageService.cs:64` | Bewusst unverändert | Erbt Schema-Schutz über die Pipeline; 5-MB-Limit und Fehlerisolation unverändert. |
| `src/Reporter/Views/ArticleDetailPage.xaml:331-339` | Migriert | Subressourcen-Schutz über verschärfte CSP in `ArticleHtmlBuilder` plus modusunabhängige Erstbild-Substitution im Sanitizer. |
| `src/Reporter.Core/ViewModels/FeedsViewModel.Search.cs:223-230` | Migriert | Bestehende `https://`-Normalisierung bleibt; zusätzlich nutzerbestätigter Upgrade-Vorschlag für explizite HTTP-URLs und sichtbare Downgrade-Behandlung. |
| `src/Reporter.Core/Services/FeedSyncErrorKind.cs:57-61` | Migriert | `Classify` wird um `SecureTransportException`/`HttpsDowngradeBlocked` erweitert. |
| `src/Reporter.Core/Services/FeedUrlValidator.cs:16-20`, `ItemImageService.cs:58-62/180-208`, `FeedIconService.cs:43-46/134-137`, `FeedSearchService.cs:197-198` | Bewusst unverändert | Reine Scheme-Whitelists: HTTP muss weiterhin zulässig bleiben (Produktentscheidung #224); Präferenz-/Upgrade-Logik gehört nicht in die Validierung. |

## Umsetzungsreihenfolge

1. **`SecureTransportException` und `SecureTransportReason` anlegen**
   - Voraussetzungen: Keine.
   - Beschreibung: Ausnahme mit Grund und redaktionssicherer Meldungskonstruktion in `Reporter.Core`.

2. **`FeedTransportHandler` implementieren**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: Redirect-Loop gemäß verbindlicher Spezifikation inklusive Request-Klon, Methodenregeln, Header-Filterung, `Version`/`VersionPolicy`/`Options`, Cancellation und Dispose.

3. **`FeedSyncErrorKind` erweitern**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: Neuer Wert `HttpsDowngradeBlocked` und Klassifikation der neuen Ausnahme.

4. **`IFeedHttpsUpgradeService` und `FeedHttpsUpgradeService` implementieren**
   - Voraussetzungen: Schritt 2 (Probe nutzt die gemeinsame Pipeline); vorhandene `Atom03NormalizingXmlReader`-/`SyndicationFeed`-Infrastruktur ist im Repo vorhanden.
   - Beschreibung: Interface, schema-getauschte Zielbildung, GET/`ResponseHeadersRead`, 5-s-Timeout, 2xx-/Feed-Parse-Prüfung, fehlerisolierter `null`-Rückgabewert.

5. **`HttpClient`- und Service-Registrierung in `MauiProgram` umbauen**
   - Voraussetzungen: Schritte 2 und 4.
   - Beschreibung: Pipeline mit `HttpClientHandler { AllowAutoRedirect = false }` ohne `UseCookies`-Änderung; Upgrade-Service registrieren; `ServiceCollectionTests` müssen auflösbar bleiben.

6. **Upgrade-Bestätigung in Add-/Subscribe-Flows integrieren**
   - Voraussetzungen: Schritte 4 und 5.
   - Beschreibung: `FeedsViewModel`-Konstruktor, `ConfirmHttpsUpgradeAsync`, zentrale URL-Auflösung in `TryPersistNewFeedAsync`, Page-Verdrahtung und lokalisierte Plattform-Alert-Texte.

7. **Upgrade-Bestätigung im Edit-Flow integrieren**
   - Voraussetzungen: Schritte 4 und 5.
   - Beschreibung: `FeedDetailViewModel`-Konstruktor, `ConfirmHttpsUpgradeAsync`, Aufruf in `SaveEditAsync`, Page-Verdrahtung.

8. **Downgrade in Suche und Sync-Meldung sichtbar machen**
   - Voraussetzungen: Schritt 3.
   - Beschreibung: `FeedSearchService` reicht `SecureTransportException` durch; `FeedsViewModel` und `FeedDetailViewModel.GetFeedMessage` nutzen den neuen lokalisierten Text.

9. **HTTP-Chip und Lokalisierung**
   - Voraussetzungen: Keine neuen Datenbankvoraussetzungen; vorhandene `FeedListItem`-Projektion ist ausreichend.
   - Beschreibung: `FeedListItem.IsInsecureTransport`, `AppResources`-Keys, Chip in `FeedsPage.xaml` und `FeedDetailPage.xaml` mit `AppThemeBinding`.

10. **Sanitizer-Erstbild-Substitution und CSP-Verschärfung**
    - Voraussetzungen: Keine.
    - Beschreibung: Zuerst modusunabhängige lokale Erstbild-Substitution im `ArticleHtmlSanitizer`, dann CSP-Verschärfung im `ArticleHtmlBuilder`; bestehende Tests anpassen.

11. **Unit-/Integrationstests**
    - Voraussetzungen: Schritte 1–10.
    - Beschreibung: Redirect-Matrix und Klon-Semantik über echte Handler-Pipeline, Upgrade-Service, ViewModel-Entscheidungen, Klassifikation, Redaktion, CSP/Sanitizer, Chip-Ableitung und DI-Registrierung.

12. **E2E-Erweiterungen (`StubFeedServer` + Windows-E2E)**
    - Voraussetzungen: Schritte 2–10; bestehende E2E-Infrastruktur (`ReporterAppFixture`, `FeedDbAssertions`) ist vorhanden.
    - Beschreibung: Loop-/Ketten-Endpunkte mit Zähler, HTTP-only-Happy-Path mit Chip, Hop-Limit-Nachweis über Zugriffszähler, Anpassung der `ArticleImageTests`.

13. **iOS-Testserver-Skript und manuelle iOS-Nachweise**
    - Voraussetzungen: Schritte 2–10; `scripts/iOS-Deployment.ps1` vorhanden; macOS-Umgebung für die Durchführung erforderlich.
    - Beschreibung: `scripts/devtools/TestFeedServer.py` als HTTP-only-Server; Klartext-Happy-Path, Chip-Screenshots und Redirect-Loop-Zählernachweis im Simulator dokumentieren. Manuelle HTTPS-Zusatzbeobachtung nur bei verfügbarer geeigneter öffentlicher/kontrollierter TLS-Umgebung; sonst `IOS-HTTPS-MANUAL-VERIFY` als Lifecycle-Blocker dokumentieren.

14. **Dokumentation**
    - Voraussetzungen: Schritte 2–10 (finale Verhaltensfestlegung).
    - Beschreibung: `docs/app-store-review.md` (ATS-Begründung, kompensierende Maßnahmen, Redirect-Matrix, 5-Hop/#227-Ownership, Upgrade-Produktentscheidung, CSP, Restrisiken, Mac Catalyst, #231-Abgrenzung), Nutzerdoku (`synchronisation.md`, `architektur.md`, `feed-suche-technisch.md`, `artikeldetailansicht.md`) und `docs/RELEASE_NOTES.md` synchronisieren.

15. **UI-Nachweis und lokale statische Checks**
    - Voraussetzungen: Schritte 9–14; `scripts/Run-E2ETests.ps1` und `scripts/Run-StaticChecks.ps1` vorhanden.
    - Beschreibung: Windows-Handysize-Fenster 390 × 844 pt: Chip in Light/Dark prüfen, mit `design-draft/stitch_local_rss_feed_reader/feeds_health_status/screen.png` (Light) und `design-draft/stitch_local_rss_feed_reader/feeds_health_status_dark_mode/screen.png` (Dark) vergleichen, Screenshot und getestete Größen in `docs/help/anwendung/mobile-ui-design.md` bzw. `test-results.md` dokumentieren; `.\scripts\Run-StaticChecks.ps1` muss mit Exit-Code 0 bestehen.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `SendAsync_HttpToHttpRedirectSameHost_Follows` | `FeedTransportHandlerTests` | Matrix-Zeile http→http same-host wird gefolgt, finale `RequestUri` korrekt. |
| `SendAsync_HttpToHttpRedirectCrossHost_Follows` | `FeedTransportHandlerTests` | Matrix-Zeile http→http cross-host. |
| `SendAsync_HttpToHttpsRedirectSameHost_Follows` | `FeedTransportHandlerTests` | Matrix-Zeile http→https same-host. |
| `SendAsync_HttpToHttpsRedirectCrossHost_Follows` | `FeedTransportHandlerTests` | Matrix-Zeile http→https cross-host. |
| `SendAsync_HttpsToHttpsRedirect_Follows` | `FeedTransportHandlerTests` | Matrix-Zeile https→https same/cross-host. |
| `SendAsync_HttpsToHttpRedirectSameHost_ThrowsSecureTransport` | `FeedTransportHandlerTests` | Matrix-Zeile https→http same-host → Grund `Downgrade`. |
| `SendAsync_HttpsToHttpRedirectCrossHost_ThrowsSecureTransport` | `FeedTransportHandlerTests` | Matrix-Zeile https→http cross-host → abgelehnt. |
| `SendAsync_UpgradeThenDowngradeInChain_Throws` | `FeedTransportHandlerTests` | Kette http→https→http gilt als Downgrade. |
| `SendAsync_MoreThan5Hops_ThrowsRedirectOverflow` | `FeedTransportHandlerTests` | Der sechste Folgeversuch wird nicht gesendet; Grund `RedirectOverflow`. |
| `SendAsync_NonHttpRedirectTarget_NotFollowed` | `FeedTransportHandlerTests` | `file:`/`ftp:`-Ziele werden nicht gefolgt; Redirect-Antwort bleibt final. |
| `SendAsync_RedirectPreservesVersionPolicyAndOptions` | `FeedTransportHandlerTests` | `Version`, `VersionPolicy` und `HttpRequestMessage.Options` werden über alle Hops übernommen. |
| `SendAsync_RedirectAppliesMethodRules` | `FeedTransportHandlerTests` | 301/302/303/307/308-Methoden- und Content-Regeln. |
| `SendAsync_OriginChangeRedirect_StripsSensitiveHeaders` | `FeedTransportHandlerTests` | `Authorization`/`Cookie`/`Proxy-Authorization` werden bei Host-, Schema- oder Portwechsel nicht kopiert, bei unveränderter Origin schon. |
| `SendAsync_IntermediateResponsesDisposed` | `FeedTransportHandlerTests` | Zwischenantworten sind disposed (Tracking-Fake). |
| `SendAsync_CancellationToken_PropagatesToEachHop` | `FeedTransportHandlerTests` | Abbruch mitten in der Kette → `OperationCanceledException`, keine Fehlerkonvertierung. |
| Hilfsmethode `CreatePipeline(innerHandler)` | `FeedTransportHandlerTests` | `HttpClient` über echtem `FeedTransportHandler` plus `FakeHttpMessageHandler` mit `Location`-Antworten; hermetische Primärabsicherung aller HTTPS-Szenarien. |
| `SecureTransportException_Message_ContainsOnlySchemeAndHostPort` | `FeedTransportHandlerTests` | Redaktion mit Userinfo, Query, Token, Port und IDN. |
| `Classify_SecureTransportDowngrade_ReturnsHttpsDowngradeBlocked` | `FeedSyncErrorKindTests` | Neue Klassifikation. |
| `Classify_RedirectOverflow_ReturnsNetwork` | `FeedSyncErrorKindTests` | Überlauf bleibt generischer Netzwerkfehler. |
| `TryGetHttpsUpgradeUrlAsync_HttpsOrInvalidUrl_ReturnsNull` | `FeedHttpsUpgradeServiceTests` | Keine Probe für HTTPS/ungültige URLs. |
| `TryGetHttpsUpgradeUrlAsync_ImplicitPort_UsesHttpsDefaultPort` | `FeedHttpsUpgradeServiceTests` | `http://example.com/feed` → `https://example.com/feed`. |
| `TryGetHttpsUpgradeUrlAsync_ExplicitPort_PreservesPort` | `FeedHttpsUpgradeServiceTests` | `http://example.com:8080/feed` → `https://example.com:8080/feed`; zusätzlich bleibt explizit geschriebenes `http://example.com:80/feed` als `https://example.com:80/feed` erhalten; Userinfo, Pfad, Query und Fragment bleiben in einem kombinierten Fall unverändert. |
| `TryGetHttpsUpgradeUrlAsync_FeedResponse_ReturnsSchemaSwappedOriginal` | `FeedHttpsUpgradeServiceTests` | 2xx + parsebarer Feed → Vorschlag ist schema-getauschte Original-URL, nicht Redirect-Ziel; der Service sendet genau einen initialen Probe-GET je Aufruf (Redirect-Folgeaufrufe der Handler-Pipeline ausgenommen). |
| `TryGetHttpsUpgradeUrlAsync_Non2xxOrNonFeed_ReturnsNull` | `FeedHttpsUpgradeServiceTests` | 4xx/5xx, HTML, valide XML-Nichtfeed-Dokumente und Parsefehler sind negativ. |
| `TryGetHttpsUpgradeUrlAsync_TlsNetworkTimeoutOrDowngrade_ReturnsNull` | `FeedHttpsUpgradeServiceTests` | Erfolglose Probe ist fehlerisoliert; kein Wurf in die UI. |
| `TryGetHttpsUpgradeUrlAsync_SlowBody_TimesOutAndReturnsNull` | `FeedHttpsUpgradeServiceTests` | Das verkettete 5-s-Probe-Timeout deckt auch den Body-Download ab; die Nutzeraktion erhält `null` statt hängenzubleiben. |
| `TryGetHttpsUpgradeUrlAsync_ExternalCancellation_Propagates` | `FeedHttpsUpgradeServiceTests` | Aufrufer-Cancellation wird nicht als erfolglose Probe geschluckt. |
| `DirectAdd_HttpUpgradeAccepted_PersistsHttpsUrl` | `FeedsViewModelTests` | Zustimmung speichert HTTPS als normale `Feed.Url`. |
| `DirectAdd_HttpUpgradeRejectedOrUnavailable_PersistsOriginalHttpUrl` | `FeedsViewModelTests` | Ablehnung, `null`-Probe und fehlender Callback führen nicht zum Upgrade. |
| `DirectAdd_Offline_DoesNotProbe` | `FeedsViewModelTests` | Offline wird keine HTTPS-Probe ausgelöst; die validierte HTTP-URL bleibt wie bisher direkt speicherbar. |
| `SubscribeResult_HttpUpgradeAcceptedOrRejected_PersistsChosenUrl` | `FeedsViewModelTests` | Gleiche Entscheidung beim Übernehmen eines Suchergebnisses. |
| `AddFlow_DuplicateCheckUsesConfirmedUrl` | `FeedsViewModelTests` | Duplikatprüfung erfolgt erst nach der Nutzerentscheidung. |
| `SaveEdit_HttpUpgradeAccepted_PersistsHttpsUrl` | `FeedDetailViewModelTests` | Edit-Speichern mit Zustimmung speichert HTTPS. |
| `SaveEdit_HttpUpgradeRejectedOrFailed_PersistsOriginalHttpUrl` | `FeedDetailViewModelTests` | Ablehnung/Fehlschlag lässt HTTP unverändert. |
| `SaveEdit_HttpsToHttpUpgradeRejected_PersistsManualDowngradeChoice` | `FeedDetailViewModelTests` | Nutzer kann eine gespeicherte HTTPS-Adresse bewusst auf HTTP zurückändern; bei Ablehnung der erneuten Upgrade-Frage bleibt diese reversible Entscheidung gespeichert. |
| `SaveEdit_UnchangedHttpUrl_DoesNotProbe` | `FeedDetailViewModelTests` | Bestehende HTTP-Feeds werden beim Speichern einer unveränderten Adresse nicht erneut geprüft; eine erneute Adressänderung probt wieder. |
| `SaveEdit_Offline_DoesNotProbe` | `FeedDetailViewModelTests` | Offline keine Probe, HTTP bleibt speicherbar. |
| `SearchAsync_DowngradeRedirect_SurfacesSecureTransportError` | `FeedSearchServiceTests` / `FeedsViewModelTests` | Downgrade wird nicht als generische Such-Nichtverfügbarkeit verschluckt und ist verständlich sichtbar; ein `RedirectOverflow` erhält dagegen nicht den Downgrade-Text. |
| `SyncFeedAsync_DowngradeRedirect_SetsErrorHttpsDowngradeBlocked` | `FeedSyncServiceTests` | Service-End-to-end: Health Error, `LastMessageKind`, redaktionssichere persistierte Meldung. |
| `FeedListItem_IsInsecureTransport_DerivesFromUrlScheme` | `FeedsViewModelTests` oder eigene Modelltests | HTTP → `true`; HTTPS → `false`; keine Persistenz nötig. |
| `Sanitize_Online_SubstitutesLocalFirstImage` | `ArticleHtmlSanitizerTests` | Erstbild-Substitution auch bei `forOffline: false`; übrige Remote-Bilder bleiben online erhalten. |
| `Build_Csp_AllowsOnlyHttpsDataBlobImages` | `ArticleHtmlBuilderTests` | CSP enthält `img-src https: data: blob:`, nicht mehr `img-src *`. |
| `AddReporterServices_ResolvesFeedHttpsUpgradeService` | `ServiceCollectionTests` | Neue DI-Registrierung und Handler-Pipeline bleiben auflösbar. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `FeedsViewModelTests` | Neuer Konstruktorparameter `IFeedHttpsUpgradeService`; Add-/Subscribe-Tests müssen das Standardergebnis `null` oder eine gewünschte Kandidaten-URL konfigurieren. |
| `FeedDetailViewModelTests` | Neuer Konstruktorparameter `IFeedHttpsUpgradeService`; Edit-Tests müssen Probe-/Callback-Verhalten konfigurieren. |
| `FeedSearchServiceTests` | Mindestens ein zusätzlicher Fall für das Durchreichen von `SecureTransportException`; bestehende Redirect-Tests bleiben fachlich unverändert. |
| `FeedSyncErrorKindTests` | Neue Klassifikationsfälle. |
| `ArticleHtmlBuilderTests` | CSP-String ändert sich. |
| `ArticleHtmlSanitizerTests` (Online-Fälle) | Erstbild-Substitution gilt jetzt auch online. |
| `ServiceCollectionTests` | Zusätzliche Registrierung des Upgrade-Service und geänderte `HttpClient`-Pipeline. |

### E2E-Tests (primärer Funktionsnachweis)

Nachweisarchitektur gemäß bestätigtem Scope-Ausschluss 6: Der Windows-E2E ist der primäre Benutzerfluss-Nachweis für HTTP-only-Kompatibilität, sichtbare Kennzeichnung und die reale Redirect-Kontrolle. Echte HTTPS-Upgrade-/Downgrade-Pfade werden **nicht** als automatisierter E2E behauptet, weil der E2E-Server bewusst HTTP-only bleibt und lokale TLS-Vertrauensstellungen umgebungsabhängig sind. Diese Pfade sind durch hermetische Pipeline-, Service- und ViewModel-Integrationstests abgedeckt; manuelle iOS-HTTPS-Beobachtungen sind optionaler Zusatznachweis bzw. benannter Lifecycle-Blocker `IOS-HTTPS-MANUAL-VERIFY`.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Happy Path: HTTP-only-Feed vom `StubFeedServer` hinzufügen → explizit kein Dialog mit dem lokalisierten `FeedHttpsUpgradePromptTitle` erscheint → Sync erfolgreich → Artikel erscheinen → Chip „Unverschlüsselt (HTTP)" auf Feed-Karte und Detailansicht sichtbar | `src/Reporter.E2ETests/FeedTransportTests.cs` | HTTP-only-Feeds bleiben nutzbar; HTTP-Kennzeichnung bei erfolgreichem Sync sichtbar | Nur E2E zeigt den vollständigen Nutzerfluss inklusive XAML-Binding, Lokalisierung und realem App-Netzwerkpfad. |
| Pflicht | Redirect-Kontrolle durch die echte App: `/redirect-chain` synchronisiert erfolgreich; `/redirect-loop` schlägt fehl und `/loop-stats` zeigt exakt 6 Zugriffe (1 initial + 5 Hops) | `FeedTransportTests.cs` | Redirect-Verhalten und Hop-Limit wirken in der realen App | Serverseitige Trefferzählung belegt, dass der eigene Loop und nicht ein plattformseitiger Auto-Redirect aktiv ist. |
| Pflicht | Artikeldarstellung nach CSP-Änderung: Artikel mit lokal gespeichertem Erstbild zeigt dieses online sichtbar (`data:`-Substitution); ein zusätzliches `data:`-Bild bleibt sichtbar; das benannte Klartext-Nachladebild ist blockiert | bestehende `ArticleImageTests` anpassen + neuer Fall | Keine Regression lokaler Bilder bei verschärften Subressourcen | Konkret messbar über ein angepasstes/neues Bild-Fixture (erstes Inline-Bild passend zur lokalen Enclosure, zweites HTTP-Nachladebild `/images/remote-followup.png`, winziges `data:`-Kontrollbild), Windows-UIA-Sichtbarkeit von Erst-/data-Bild und serverseitigem Zähler `/images/remote-followup.png`: nach dem Rendern darf kein neuer Hit entstehen. Die `https:`-Erlaubnis wird hermetisch über `ArticleHtmlBuilderTests` an der CSP belegt; der Windows-E2E behauptet keinen nicht-hermetischen HTTPS-Bildnachweis. |
| Empfohlen | Chip in Dark Mode und bei 390 × 844 pt korrekt | manueller UI-Nachweis + Screenshot in `mobile-ui-design.md`/`test-results.md` | Mobile-UI-Regeln (AGENTS.md) | Theme/Geometrie sind nicht Teil der FlaUI-Basis. Es entsteht kein eigenes Overlay/Panel; die Plattform-Alerts des Upgrade-Dialogs sind keine App-Layout-Container, daher entfallen geometrische BoundingBox-Assertions. |

Anzupassende bestehende E2E-Tests:

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `ArticleImageTests` | CSP-Verschärfung und modusunabhängige Erstbild-Substitution ändern das Online-Ladeverhalten. |
| `FeedDetailTests` | Neuer Chip im Header kann UI-Tree-Selektoren beeinflussen. |

### iOS-Nachweisstrategie (manuell, verbindlich dokumentiert)

**Umgebung:** iOS-Simulator der macOS-Build-Maschine via `scripts/iOS-Deployment.ps1`; konkrete iOS-/Xcode-Version, Build/Commit und verwendete Testfeeds werden zwingend in `test-results.md` festgehalten. `scripts/devtools/TestFeedServer.py` läuft als HTTP-only-Server auf dem macOS-Host (`0.0.0.0`, dokumentierter Port, Zugriff aus dem Simulator über `localhost` oder LAN-IP). Der Server enthält kein TLS und erzeugt keine falsche HTTPS-Erwartung.

**Nachweise:**

1. **Verbindlicher Klartext-Happy-Path:** HTTP-only-Feed vom lokalen Server hinzufügen → Sync erfolgreich → Artikel erscheinen → Chip auf Feed-Karte und in der Detailansicht sichtbar (Screenshots beider Ansichten in Light + Dark, iPhone-Formfaktor). Das ist der ausreichende iOS-Nachweis für HTTP-Kompatibilität und Kennzeichnung.
2. **Verbindliche plattformnahe Redirect-Kontrolle:** `/redirect-loop` synchronisieren → Sync schlägt fehl; Server-Zähler zeigt exakt 6 Zugriffe. Damit ist auf iOS belegt, dass Auto-Redirect wirksam deaktiviert und der eigene 5-Hop-Loop aktiv ist.
3. **Bedingte HTTPS-Zusatzbeobachtung:** Mit einem geeigneten öffentlichen Feed, der HTTP und HTTPS unter derselben Adresse anbietet, kann der sichtbare Upgrade-Vorschlag manuell gezeigt werden. Ein echtes HTTPS→HTTP-Downgrade erfordert einen kontrollierten TLS-Endpunkt. Wenn keiner dieser Wege in der Umgebung zuverlässig durchführbar ist, wird `IOS-HTTPS-MANUAL-VERIFY` in `test-results.md` und im PR als Lifecycle-Blocker ausgewiesen; es darf kein manueller HTTPS-Nachweis behauptet werden.
4. Screenshots, Server-Log-/Zählerauszug, Versionen und nicht durchführbare Teilnachweise werden im PR und `test-results.md` dokumentiert.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | **Happy Path: HTTP-only-Feed bleibt nutzbar und ist gekennzeichnet** | Nutzer fügt explizit eine HTTP-only-Feed-URL hinzu | Frisch installierte App, keine Feeds; keine Migration nötig; Online-Zustand; lokaler HTTP-only-Server erreichbar | Direkt-Add → HTTPS-Probe läuft einmalig und scheitert → kein Upgrade-Dialog mit `FeedHttpsUpgradePromptTitle` erscheint → Feed wird unverändert mit HTTP gespeichert → Sync läuft über Klartext → Artikel werden importiert | Artikel erscheinen; Feed-Karte und Detailansicht zeigen dauerhaft den Chip „Unverschlüsselt (HTTP)"; Health OK; kein Hintergrund-Reprobe beim Sync | Windows-E2E `FeedTransportTests` + manueller iOS-Simulator-Nachweis |
| 2 | HTTPS-Upgrade wird vorgeschlagen und bei Zustimmung normal gespeichert | Nutzer fügt eine explizite HTTP-URL hinzu oder übernimmt ein HTTP-Suchergebnis | Noch kein Feed-Objekt; HTTPS-Endpunkt derselben Adresse liefert 2xx und parsebaren Feed | Probe erfolgreich → Plattform-Alert fragt sichtbar → Nutzer wählt „Ja" → Duplikatprüfung/Persistierung verwendet die schema-getauschte HTTPS-URL | Feed erscheint mit HTTPS-URL; kein HTTP-Chip; es gibt keinen zusätzlichen Upgrade-Status und keinen Hinweis auf eine versteckte zweite URL | `FeedHttpsUpgradeServiceTests` + `FeedsViewModelTests`; optionaler manueller iOS-Zusatznachweis, sonst `IOS-HTTPS-MANUAL-VERIFY` |
| 3 | HTTPS-Upgrade wird abgelehnt oder ist nicht verfügbar | Nutzer fügt HTTP-URL hinzu und wählt „Nein", oder die Probe scheitert | wie Szenario 2 | Probe positiv + Ablehnung oder Probe negativ → Original-HTTP-URL wird persistiert | HTTP-Chip erscheint; keine stille Umschreibung; bei späterem Hinzufügen/Speichern darf erneut gefragt werden | `FeedsViewModelTests` |
| 4 | Bestehender HTTP-Feed wird nach tatsächlicher Adressänderung erneut geprüft | Nutzer öffnet Edit-Sheet eines HTTP-Feeds, ändert die Adresse und speichert | Feed existiert mit HTTP-URL; keine fehlenden Objekte; Online-Zustand | `SaveEditAsync` prüft nur die tatsächlich geänderte HTTP-URL → bei positivem Ergebnis erscheint die Bestätigung → Entscheidung bestimmt die gespeicherte URL; das Speichern einer unveränderten Adresse probt nicht erneut | Bei Zustimmung HTTPS und kein Chip; bei Ablehnung/Fehlschlag unverändert HTTP mit Chip; unverändertes Speichern erzeugt keine wiederholte Abfrage | `FeedDetailViewModelTests` |
| 5 | Probe-Wartesituation endet ohne festhängende Nutzeraktion | Nutzer speichert/hinzufügt, HTTPS-Endpunkt antwortet nicht | Keine persistente Probe-Entscheidung vorhanden | Aktion wartet maximal 5 s → Probe-Timeout ergibt `null` → ursprüngliche HTTP-URL wird ohne weitere Fehlermeldung verwendet | Die ursprüngliche Nutzeraktion wird abgeschlossen; Nutzer muss nicht erneut tippen; kein falscher Upgrade-Dialog | `FeedHttpsUpgradeServiceTests` Timeoutfall + ViewModel-Test |
| 6 | Downgrade beim Sync wird abgelehnt und verständlich erklärt | Manueller oder automatischer Sync eines HTTPS-Feeds, dessen Server auf HTTP umleitet | Feed existiert mit HTTPS-URL; Artikel dürfen bereits vorhanden sein | Handler erkennt Downgrade → `SecureTransportException` → Health Error `HttpsDowngradeBlocked`; kein HTTP-Fallback | Health-Badge Error; ActionSheet „Meldung anzeigen" liefert verständlichen lokalisierten Text ohne Credentials/Pfad/Query; vorhandene Artikel bleiben | `FeedTransportHandlerTests` + `FeedSyncServiceTests` + `GetFeedMessage`-Test; optionaler manueller HTTPS-Zusatznachweis |
| 7 | Downgrade beim Suchen wird verständlich statt generisch behandelt | Nutzer sucht eine HTTPS-URL, deren Server auf HTTP umleitet | Keine Feed-Objekte nötig; Online-Zustand | `FeedSearchService` reicht `SecureTransportException` durch → `FeedsViewModel` zeigt lokalisierten sicherheitsbezogenen Hinweis | Verständliche Meldung; keine stille „Suche nicht verfügbar"-Verwirrung | `FeedSearchServiceTests` + `FeedsViewModelTests` |
| 8 | Online-Artikeldarstellung nach CSP-Verschärfung ohne Bildregression | Nutzer öffnet online einen Artikel mit lokalem Erstbild und weiteren Remote-Bildern | Artikel mit lokaler `data:`-Kopie des Erstbildes; das Bild-Fixture enthält ein erstes Inline-Bild passend zur Enclosure, ein weiteres HTTP-`<img>` und ein `data:`-Kontrollbild | Sanitizer substituiert Erstbild auch online; WebView wendet verschärfte CSP an | Erstbild und `data:`-Kontrollbild sichtbar; serverseitiger Zähler des Klartext-Nachladebilds steigt nicht; Artikeltext vollständig | Angepasste `ArticleImageTests` + `ArticleHtmlSanitizerTests`/`ArticleHtmlBuilderTests`; `https:`-CSP-Erlaubnis hermetisch im Builder-Test |

## Offene Punkte

Keine.
