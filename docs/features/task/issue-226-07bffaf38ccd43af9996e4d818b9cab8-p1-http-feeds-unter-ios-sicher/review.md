<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Plan-Review

Implementierungsiteration 3 (finale Lifecycle-Planreview) — geprüft gegen den
aktuellen uncommitted Diff (Basisbranch `staging`) sowie `plan.md` und
`requirement.md`. Zusätzlich bewertet: die konservative Entscheidung, native
Remote-Bilder/Favicons nicht mehr direkt zu laden, und die
E2E-Testinfrastruktur-Fixes.

## Ergebnis

**Status:** Vollständig umgesetzt

Alle Planelemente sind im Code vorhanden; die beiden bewussten, review-basiert
getroffenen Abweichungen (Probe-Zeitpunkt im Edit-Flow, native Remote-Bilder)
sind in `review-usability.md`/`test-results.md` und den Nutzerdokumenten
festgehalten. Verbleibende Punkte sind keine Implementierungslücken, sondern
Nachweis-Blocker und Dokumentationsreste — siehe Hinweise.

## Umgesetzte Planelemente

### Neue Klassen / Interfaces / Enums / Skripte

- [x] `FeedTransportHandler` (`src/Reporter.Core/Services/FeedTransportHandler.cs`) — eigener Redirect-Loop, Schema-Matrix inkl. Ketten-Downgrade (`secureTransportUsed` über Hops kumuliert, Z. 55/107), max. 5 Hops mit #227-Ownership-Kommentar (Z. 12–18), sechster Folgeversuch wird nicht gesendet (Z. 85–92), Request-Klon mit 301/302/303/307/308-Methodenregeln, Content-Pufferung, `Version`/`VersionPolicy`/`Options`-Übernahme, Originwechsel-Filterung von `Authorization`/`Cookie`/`Proxy-Authorization` (Schema/IDN-Host/effektiver Port, Z. 197–202), Zwischenantworten disposed, Cancellation unverändert durchgereicht, Nicht-http(s)-Ziele bleiben finale Antwort
- [x] `SecureTransportException` (`SecureTransportException.cs`) — `HttpRequestException`-Ableitung mit `Reason`; redaktionssichere Meldung nur mit Schema/IDN-Host/Port (Z. 47–53)
- [x] `SecureTransportReason` (`SecureTransportReason.cs`) — `Downgrade`, `RedirectOverflow`
- [x] `IFeedHttpsUpgradeService` (`src/Reporter.Core/Interfaces/IFeedHttpsUpgradeService.cs`)
- [x] `FeedHttpsUpgradeService` (`FeedHttpsUpgradeService.cs`) — Probe nur bei explizitem `http`-Schema, Schema-Präfix-Tausch im Originaltext (Z. 76–82, explizite Ports inkl. `:80` bleiben erhalten), genau ein initialer GET mit `ResponseHeadersRead`, verkettetes 5-s-Probe-Timeout inkl. Body-Pufferung, 2xx + `SyndicationFeed`-Parse mit `DtdProcessing.Ignore` und gemeinsamer Atom-0.3-Normalisierung, internes Timeout/Fehler → `null`, externe Cancellation propagiert (Filter `when (!cancellationToken.IsCancellationRequested)`, Z. 55–62)
- [x] `TestFeedServer.py` (`scripts/devtools/`) — HTTP-only, Python-stdlib, statischer Feed, `/redirect-chain`, `/redirect-loop` mit `/loop-stats`(+Reset), Zähler `/images/remote-followup.png`, Lizenzheader
- [x] Zusätzlich (plankonforme Verfeinerungen aus den Review-Iterationen): `HttpsUpgradeUrlResolver` (gemeinsamer Upgrade-Entscheid beider ViewModels), `HttpsUpgradeDialog` (zentraler `DisplayAlertAsync`-Presenter mit Host/Port-Redaktion — weiterhin Plattform-Alert, kein Overlay), `SecureRemoteImageUrl` (positive Sperre für native Bildquellen)

### Änderungen an bestehenden Klassen

- [x] `FeedListItem.IsInsecureTransport` — rein aus dem URL-Schema abgeleitet (`FeedListItem.cs:83–92`); `Feed`/EF-Entity/Datenbank unverändert, keine Migration
- [x] `FeedSyncErrorKind.HttpsDowngradeBlocked` + `Classify` — `Downgrade` → `HttpsDowngradeBlocked`, `RedirectOverflow` → `Network`, Prüfung vor den `HttpRequestException`-Regeln (`FeedSyncErrorKind.cs:55–60`)
- [x] `FeedSearchService` — `SecureTransportException` wird aus Quellen-Isolation und dem `HttpRequestException`-Catch der Standardpfad-Probes durchgereicht (`FeedSearchService.cs:79,95,243`); Übernahme finaler Redirect-URLs unverändert
- [x] `FeedsViewModel`/`FeedsViewModel.Search` — `IFeedHttpsUpgradeService` im Konstruktor, `ConfirmHttpsUpgradeAsync`-Callback, zentrale Upgrade-Auflösung in `TryPersistNewFeedAsync` für Direct-Add/Direct-Add-Angebot/`SubscribeResultAsync` einheitlich, Duplikatprüfung erst nach der Nutzerentscheidung, `SearchErrorMessage` bei Grund `Downgrade` auf `FeedErrorKindHttpsDowngradeBlocked` (`FeedsViewModel.Search.cs:193–198`), `RedirectOverflow` bleibt generisch; Cancellation-Härtung (`_addFlowCancellation`, Sheet-Schließen/Input-Änderung verwirft Probe ohne Persistierung oder Spät-Dialog)
- [x] `FeedDetailViewModel` — gleicher Callback-Vertrag, `SaveEditAsync` probt vor Duplikatprüfung/Update, `_editProbeCancellation`/`CancelEditProbe` verwirft Probe bei Sheet-Schließen oder weiterer URL-Eingabe, `GetFeedMessage`-Mapping für `HttpsDowngradeBlocked` (Z. 516)
- [x] `ArticleHtmlSanitizer.Sanitize` — Erstbild-Substitution durch `localImage` unabhängig von `forOffline` inkl. Header-Bild bei bildlosem Content; Offline-Link-/Bildentfernung unverändert, übrige Remote-Bilder bleiben online erhalten (werden dann per CSP geblockt)
- [x] `ArticleHtmlBuilder.Build` — CSP `img-src https: data: blob:` statt `img-src * data: blob:`
- [x] `MauiProgram` — `HttpClient` über `new FeedTransportHandler(new HttpClientHandler { AllowAutoRedirect = false })`, Timeout 30 s unverändert, kein `UseCookies`-Eingriff, keine neue externe Abhängigkeit; `IFeedHttpsUpgradeService` registriert
- [x] `AppResources` EN+DE+Designer — `FeedErrorKindHttpsDowngradeBlocked` (verständlicher Handlungstext), `FeedTransportInsecureLabel` („Unencrypted (HTTP)“/„Unverschlüsselt (HTTP)“), `FeedHttpsUpgradePromptTitle`/`Message` mit Host/Port-Platzhalter; `ButtonYes`/`ButtonNo` wiederverwendet
- [x] HTTP-Chip in `FeedsPage.xaml` (Z. 275–297) und `FeedDetailPage.xaml` (Z. 148–170) — eigene Zeile unter dem Health-Badge, `InputTransparent`, `AppThemeBinding` mit Warning-Farben, Badge-Muster des Design-Entwurfs
- [x] Page-Verdrahtung `ConfirmHttpsUpgradeAsync` in `FeedsPage.xaml.cs:29` und `FeedDetailPage.xaml.cs:31` über `HttpsUpgradeDialog.ConfirmAsync`
- [x] `StubFeedServer` — `/redirect-loop` mit serverseitigem Zähler, `/loop-stats`, `/loop-stats/reset`, `/redirect-chain`(2 Hops auf gültigen Feed), benannter Zähler `/images/remote-followup.png` mit Reset; HTTP-only

### Tests und Nachweise

- [x] Alle geplanten Testklassen vorhanden: `FeedTransportHandlerTests_Redirects` (vollständige Matrix inkl. Ketten-Downgrade, Überlauf, Nicht-http-Ziele), `…_RequestCloning`, `…_Redaction` (Userinfo/Query/Token/Port/IDN), `FeedHttpsUpgradeServiceTests_UrlFormation`/`…_ProbeResults`, `FeedsViewModelTests_HttpsUpgrade`/`…_SecureTransportSearch`, `FeedDetailViewModelTests_HttpsUpgrade`, `FeedSearchServiceTests_SecureTransport`, `FeedSyncServiceTests_SecureTransport`, `FeedListItemTests_Transport`, `FeedSyncErrorKindTests`, `ArticleHtmlSanitizerTests`, `ArticleHtmlBuilderTests`, `ServiceCollectionTests`, `SecureRemoteImageUrlTests`, `HttpsUpgradeUrlResolverTests`
- [x] Haupt-Lane **918/918 grün**, App-Build Windows 0 Warnungen/0 Fehler, E2E-Projekt kompiliert (test-results.md, Abschlussvalidierung 2026-12-06)
- [x] `FeedTransportTests` (3 FlaUI-Tests: Chip Happy Path inkl. kein Upgrade-Dialog, Redirect-Kette, Redirect-Loop mit exakt 6 serverseitigen Zugriffen) + `ArticleImageTests.RemoteFollowupImage_BlockedByCsp_NotFetched` — **4/4 bestanden** im interaktiven FlaUI-Lauf 2026-12-06
- [x] `image-followup-feed.xml`-Fixture; `FeedDetailTests`-Selektoren geprüft (Chip additiv, keine Anpassung nötig)
- [x] Dokumentation synchron: `app-store-review.md`, `architektur.md`, `artikeldetailansicht.md`, `feed-suche-technisch.md`, `mobile-ui-design.md`, `RELEASE_NOTES.md` (EN+DE inkl. HTTPS-Upgrade und geändertem Bildverhalten)

## Bewertung: konservative Entscheidung gegen native Remote-Bilder/Favicons

Die Iteration-3-Verschärfung — native `Image`-Controls erhalten **gar keine**
entfernten HTTP(S)-URLs mehr (`SecureRemoteImageUrl.ForDisplay` lässt nur
`data:`/`file`/`ms-appx`/`ms-appdata` durch; alle Remote-Bildzweige in
`ArticleCardView`/`ArticleRowView`/`ArticleHeroCardView`/`FeedsPage`/`FeedDetailPage`
entfernt, `ArticleDetailViewModel.cs:297–301`) — ist **sicherheitstechnisch
korrekt und planimmanent begründet, aber eine bewusste Produktabweichung mit
sichtbarem Regressionpreis**:

- **Begründung trägt:** Native Plattform-Image-Loader laden außerhalb der
  gemeinsamen `HttpClient`-Pipeline — keine Redirect-Matrix, keine
  Downgrade-Ablehnung, kein Hop-Limit. Schon HTTPS-Quellen hätten plattformabhängig
  stumm auf HTTP downgraden können (Residualrisiko aus Iteration 2). Da der
  Kontrollpunkt technisch nicht in den nativen LadePfad gelegt werden kann, ist
  „gar nicht nativ laden" die einzige vollständig sichere Option ohne
  Bild-Byte-Caching — und sie schließt nebenbei die Tracking-/Privacy-Lücke
  durch Remote-Pixel in Listen.
- **Artikelbilder: vertretbar** — `ItemImageService` lädt Erstbilder ohnehin
  durch die Pipeline lokal; sichtbare Thumbnails aus `LocalImageLoader` bleiben
  erhalten. Der Verlust betrifft nur den bisherigen Remote-Platzhalter für noch
  nicht/falsch geladene Bilder.
- **Favicons: reale Funktionsregression** — `FeedIconService` ermittelt weiterhin
  Favicon-URLs (durch die Pipeline), aber es existiert **kein lokaler
  Favicon-Byte-Cache**; damit wird kein Favicon mehr irgendwo angezeigt, überall
  erscheint der Initialen-Fallback. Die weniger regressive Alternative (Favicon-Bytes
  durch die Pipeline zwischenspeichern, analog `ItemImageService`) wäre möglich
  gewesen. Die Entscheidung ist als konservativer Interimsschritt vertretbar,
  in RELEASE_NOTES/Nutzerdoku transparent gemacht und von der Anforderung
  gedeckt (Subressourcen-Behandlung war ausdrücklich offene Produktentscheidung,
  Option „blockieren") — sie sollte aber als **bewusste Produktentscheidung vom
  Anwender bestätigt** und ein Folgeissue für lokale Favicon-Anzeige erwogen werden.
- **Nebenbefund (unkritisch):** Die Iteration-2-Hilfsproperties
  `FeedListItem.DisplayFaviconUrl`, `ItemListItem.DisplayImageUrl`/`DisplayFeedFaviconUrl`
  werden nach dem Entfernen der XAML-Bildzweige von keinem produktiven Binding
  mehr referenziert — toter Code samt Tests; Entfernen oder für den künftigen
  lokalen Favicon-/Bildcache vormerken.

## Bewertung: E2E-Testinfrastruktur-Fixes

- **`Group`/`Pane`-Duakzeptanz in `E2EPageHelpers`/`UiRetry` ist legitim und kein
  Kaschieren eines Produktfehlers:** MAUI meldet denselben `Border`-Kartenbaum je
  nach realisiertem Teilbaum als UIA-`Group` oder -`Pane` (die Kollapsierung der
  entfernten Remote-Bildzweige hat den Control-Typ tatsächlich gewechselt). Der
  Fix klickt weiterhin bevorzugt das klickbare Karten-Container-Element statt des
  nicht navigierenden `ListItem`-Wrappers; die Selektor-Logik ist enger als vorher
  (Name **und** Control-Typ), nicht weiter.
- **Diagnose-Verbesserung:** Der kompakte UIA-Snapshot im Timeout
  (`DescribeWindow`) unterscheidet „App steht noch auf Feed-Liste" von „Detail
  ohne Anker gerendert" — reine Testobservabilität, kein Produktiveingriff.
- **`FeedDbAssertions.FeedMessageKindIsAsync`** folgt exakt dem bestehenden
  Polling-Muster (`FeedExistsAsync`), keine neue Fehlerverdeckung.
- **Nachweisqualität:** Die vier FlaUI-Tests sind 2026-12-06 interaktiv 4/4
  gelaufen; der Redirect-Loop-Test belegt serverseitig exakt 6 Zugriffe
  (1 initial + 5 Hops) — damit ist der eigene Loop (nicht ein Plattform-Auto-Redirect)
  in der realen App nachgewiesen. Ein vollständiger E2E-Gesamtlauf der Suite ist
  nicht dokumentiert (nur die gezielten 4 Tests) — siehe Hinweise.

## Offene Aufgaben

Keine im Sinne fehlender oder teilweise umgesetzter Planelemente. Die folgenden
Punkte sind **kritische Restlücken vor Abschluss-Commit/Merge** (siehe Hinweise).

## Hinweise

1. **Lifecycle-Blocker `IOS-HTTPS-MANUAL-VERIFY` weiterhin offen** — manuelle
   iOS-Simulator-Nachweise (Klartext-Happy-Path mit Chip-Screenshots Light/Dark,
   Redirect-Loop-Zählernachweis gegen `TestFeedServer.py`, bedingte
   HTTPS-Zusatzbeobachtung) sind in dieser Windows-Umgebung nicht durchführbar und
   werden korrekt nicht behauptet (`test-results.md` inkl. Auflösungsweg). Nach den
   Projektregeln ist die reale End-to-End-Abnahme Merge-Bedingung: Nachholen am
   macOS-Host oder ausdrückliche Anwenderentscheidung (`Bestanden (manuell)`/`Verzichtet`).
2. **`Run-StaticChecks.ps1` endet nicht mit Exit-Code 0** — vorbestehender,
   upstream unlösbarer `npm audit`-Befund (`tar` bundled in `npm` via
   `semantic-release`; kein Fix-Release, Overrides wirkungslos, `package-lock.json`
   in diesem Change unverändert). AGENTS.md verlangt Exit 0 — erfordert eine
   dokumentierte Anwenderentscheidung (akzeptieren als vorbestehend vs. breaking
   Downgrade der Toolchain). Format/Lizenz/Static-Analysis sind einzeln grün.
3. **Plan-interner Widerspruch zum Edit-Reprobe, zugunsten der Implementierung
   entschieden aber nicht bereinigt:** `plan.md` Zeile 37 (Designentscheidung,
   verbindlich) und das implementierte/usability-geprüfte Verhalten sagen „unveränderte
   Adresse probt nicht erneut" (`SaveEdit_UnchangedHttpUrl_DoesNotProbe`);
   Zeilen 84, 168, 356 (`SaveEdit_UnchangedHttpUrl_ProbesAgain`) und Akzeptanzszenario 4
   verlangen das Gegenteil. Die Implementierung folgt der usability-begründeten
   Designentscheidung; die Anforderung ließ den Probe-Zeitpunkt ausdrücklich offen.
   Kein Code-Rest, aber die Widerspruchszeilen sind veraltete Planreste — bei der
   Abschlussdokumentation bzw. vor dem Löschen des Feature-Verzeichnisses als
   entschieden festhalten.
4. **Dokumentationsinkonsistenz `synchronisation.md`:** Dort heißt es „verschlüsselte
   (`https://`) Bilder laden weiterhin" — für native Listen/Karten falsch (auch HTTPS
   wird nicht mehr nativ geladen; nur im Artikel-WebView erlaubt die CSP weiterhin
   `https:`). Steht im Widerspruch zu `artikeldetailansicht.md`, `mobile-ui-design.md`
   und `RELEASE_NOTES.md`, die das Verhalten korrekt beschreiben. Vor dem Commit zu
   korrigieren (Nachimplementierung, keine Review-Korrektur an dieser Stelle).
5. **Kein vollständiger E2E-Suite-Lauf dokumentiert** — nur die vier gezielten
   FlaUI-Tests; ein Gesamtlauf via `scripts/Run-E2ETests.ps1` (inkl. Bestandsregressionen,
   z. B. entfernte Remote-Bildzweige in `ArticleImageTests`) ist für den Abschluss
   ratsam. Der Mobile-UI-Nachweis gilt gemäß `mobile-ui-design.md` durch den
   automatisierten Chip-Test als erbracht (AGENTS.md-konform, da automatisierter
   UI-Test existiert).
6. **Favicon-Anzeige faktisch entfernt** — bewusste Produktentscheidung bestätigen
   lassen; Folgeissue „lokaler Favicon-Cache durch die Transport-Pipeline" empfohlen
   (siehe Bewertung oben). `FeedIconService` ermittelt weiterhin URLs, die nie
   angezeigt werden — funktionaler Datenstrom ohne Konsumenten.
7. **Toter Code:** `DisplayFaviconUrl`/`DisplayImageUrl`/`DisplayFeedFaviconUrl`
   (`FeedListItem.cs:70`, `ItemListItem.cs:70,96`) ohne produktive Referenz — beim
   Abschluss entfernen oder begründet vormerken.
8. **Nicht blockerisch, positiv vermerkt:** `HttpsUpgradeUrlResolver` verwirft den
   Dialog bei geschlossenem Sheet (`cancellationToken.ThrowIfCancellationRequested`
   vor dem Confirm, Z. 75); externe Cancellation wird in Probe und Resolver korrekt
   von negativem Probebefund unterschieden. Die Cancellation-Härtung der ViewModels
   geht über den Plan hinaus, ohne dessen Verhalten zu verletzen.
