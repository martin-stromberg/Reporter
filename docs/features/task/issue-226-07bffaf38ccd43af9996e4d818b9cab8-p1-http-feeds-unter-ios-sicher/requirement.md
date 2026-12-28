<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Übersetzte Anforderung: HTTP-Feeds unter iOS sicher, transparent und HTTPS-bevorzugt (Issue #226)

## Fachliche Zusammenfassung

Die iOS-App erlaubt über `NSAllowsArbitraryLoads` weiterhin beliebige HTTP-Feeds (verbindliche Produktentscheidung aus #224), nutzt aber bislang einen gemeinsamen `HttpClient` ohne explizites Redirect-/Schema-Verhalten und ohne sichtbare Kennzeichnung unverschlüsselter Übertragung. Das Feature macht den HTTP-Transport transparent, bevorzugt erkennbar HTTPS, lehnt HTTPS→HTTP-Downgrades ab und sichert Feed-bezogene Netzwerkzugriffe (Feed-XML, Autodiscovery, Favicons, Artikelbilder) sowie remote geladene Subressourcen in der Artikeldarstellung durch kompensierende Schutzmaßnahmen ab — ohne HTTP-only-Feeds unbrauchbar zu machen und ohne TLS-Validierung oder die Behandlung von Feed-Inhalten als untrusted abzuschwächen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein Feed-Netzwerkzugriff (Feed-XML-Sync, Feed-Suche/Autodiscovery, Favicon-Abruf, Artikelbild-Abruf) samt zugehöriger Redirect-Kette und Transportzustand des betroffenen Feeds; ergänzend die Behandlung remote eingebetteter Subressourcen in der Artikeldarstellung eines einzelnen Artikels.
- **Auslösende Ereignisse:** Nutzeraktionen (Feed hinzufügen, bearbeiten, suchen), automatischer bzw. manuell ausgelöster Sync (`FeedSyncService`), Icon-/Bildabrufe (`FeedIconService`, `ItemImageService`), Darstellung eines Artikels im WebView.
- **Erwartete Wirkung:**
  - HTTPS wird erkennbar bevorzugt, wenn derselbe Feed per HTTPS erreichbar ist; HTTP-only-Feeds bleiben unverändert nutzbar.
  - HTTPS→HTTP-Downgrades werden nicht gefolgt; der Fehler ist für den Anwender verständlich erklärt.
  - Ein aktiv verwendeter unverschlüsselter HTTP-Transport ist auch bei erfolgreichem Sync in der UI bzw. im Feed-Status nachvollziehbar gekennzeichnet.
  - `docs/app-store-review.md` beschreibt Implementierung, kompensierende Maßnahmen und Restrisiken synchron zum tatsächlichen Verhalten.
- **Umgang mit fehlenden Objekten:**
  - Persistenter Transportzustand pro Feed: erzeugen (ggf. per EF-Migration) oder aus URL/letztem Sync ableiten — Entscheidung offen, zu dokumentieren.
  - HTTPS-Probe-Entscheidung pro Feed: wiederverwenden (einmalig geprüft und gespeichert) statt bei jedem Sync erneut zu proben; Details offen.
- **Scope-Ausschlüsse:**
  - Keine parserbasierte HTML-Sanitization (Eigentümer: #225; Abhängigkeiten werden benannt, nicht umgesetzt).
  - Keine einheitlichen Byte-/Content-Type-/Timeout-/allgemeinen Ressourcenlimits (Eigentümer: #227); nur sicherheitsrelevante Schema-Semantik (HTTPS-Präferenz, Downgrade-Schutz) liegt hier.
  - Keine Reduktion sensibler URL-Bestandteile in Debugberichten (Eigentümer: #231); dieses Issue vermeidet nur neue sensitive Transportdetails in Logs/UI.
  - Keine Domain-Whitelist, keine implizite HTTP-Blockade, keine Abschwächung der TLS-Zertifikatsvalidierung, keine nutzerseitige Vertrauensausnahme, kein zentrales Backend/Proxy.
  - Keine Titeländerung des Features gegenüber der Kundenanforderung.

## Betroffene Klassen und Komponenten

- **Datenmodell:**
  - `src/Reporter.Core/Models/Feed.cs` / `FeedListItem.cs` — voraussichtlich neue Eigenschaft(en) für den Transportzustand (z. B. letzter verwendeter Transport/Upgrade-Entscheidung); ggf. EF-Migration (Entscheidung offen).
- **Logikklassen / Services:**
  - `src/Reporter.Core/Services/FeedSyncService.cs` — HTTPS-Präferenz/Probe, Downgrade-Ablehnung, Transportzustand beim Sync.
  - `src/Reporter.Core/Services/FeedSearchService.cs` — Verhalten bei Suche/Autodiscovery.
  - `src/Reporter.Core/Services/FeedIconService.cs`, `src/Reporter.Core/Services/ItemImageService.cs` — Schema-Semantik für Subressourcen.
  - `src/Reporter.Core/Services/FeedUrlValidator.cs` — ggf. Erweiterung um Schema-/Upgrade-Logik.
  - `src/Reporter.Core/Services/ArticleHtmlBuilder.cs` / CSP-Erzeugung — Behandlung remote geladener Subressourcen (`img-src`).
  - `src/Reporter.Core/Services/FeedSyncErrorKind.cs` / `FeedSyncWarningKind.cs` — ggf. neue Werte für Downgrade-Ablehnung bzw. unsicheren erfolgreichen Transport.
  - `src/Reporter.Core/Services/FeedHealth.cs` / `FeedHealthUpdate.cs` — voraussichtlich Anzeige-/Statusgrundlage für die HTTP-Kennzeichnung.
- **Interfaces:** ggf. neuer Redirect-/Schema-Handler bzw. `HttpMessageHandler`-Erweiterungspunkt (Annahme — abhängig von der gewählten Implementierungsform).
- **Enums:** `FeedSyncErrorKind` (bestehendes `InsecureHttpBlocked`), `FeedSyncWarningKind` — Erweiterung möglich.
- **Infrastruktur:**
  - `src/Reporter/MauiProgram.cs` — Registrierung des gemeinsamen `HttpClient` (Z. 93); Einführung eines expliziten Redirect-/Schema-Verhaltens statt .NET-/Plattform-Defaults.
  - `src/Reporter/Platforms/iOS/Info.plist` und `src/Reporter/Platforms/MacCatalyst/Info.plist` — `NSAllowsArbitraryLoads` bleibt gesetzt; ggf. Dokumentation/Kommentar-Abgleich.
- **UI-Komponenten:**
  - `FeedsPage`, `FeedDetailPage` (src/Reporter/Views) — Kennzeichnung des unsicheren Transports gemäß Mobile-UI-Regeln (kartenbasiert, `AppThemeBinding`, Touch-Targets ≥ 44 × 44 pt); Ort der Kennzeichnung (Feed-Karte, Detail, Statusmeldung, Sync-Protokoll) offen.
  - Lokalisierung über `AppResources` (`src/Reporter.Core/Resources/Strings`).
- **Dokumentation:** `docs/app-store-review.md` (ATS-Begründung synchron halten), Redirect-Matrix, ggf. `docs/help/anwendung/mobile-ui-design.md` bzw. `test-results.md` für den UI-Nachweis.
- **Tests:** Unit-/Integrationstests für Transportentscheidungen (Redirect-Matrix, HTTPS-Probe, Downgrade-Ablehnung); manuelle/reale iOS-Nachweise mit Screenshots/Protokollauszug im PR.

## Implementierungsansatz

- Erweiterungspunkt ist die zentrale `HttpClient`-Registrierung in `MauiProgram`: Redirect- und Schema-Verhalten explizit implementieren (statt Plattform-Defaults), sodass alle vier Services (`FeedSyncService`, `FeedSearchService`, `FeedIconService`, `ItemImageService`) einheitlich profitieren. HTTP→HTTPS-Upgrades folgen, HTTPS→HTTP-Downgrades werden abgelehnt; Verhalten bei Hostwechseln und Redirect-Ketten definieren und mit #227 abstimmen.
- HTTPS-Präferenz: Probe/Vorschlag/Nutzerbestätigung beim Hinzufügen/Bearbeiten, bei der Suche, beim ersten oder bei jedem Sync — Form und Zeitpunkt sind offene Entscheidungen; Begrenzung von Zusatzaufrufen, Latenz und Datenverbrauch ist Teil der Entscheidung. HTTP-only-Feeds werden weder still umgeschrieben noch entfernt.
- Erfolgreicher, aber unverschlüsselter Sync wird als persistenter/ableitbarer Transportzustand in UI oder Feed-Status sichtbar (ggf. über `FeedHealth`/`FeedListItem` und lokalisierte Strings).
- Subressourcen: einheitliche Festlegung für Favicons, lokal geladene Artikelbilder und WebView-Remote-Bilder (Upgrade bevorzugen / lokal zwischenspeichern / blockieren / nur markieren) — Entscheidung offen; CSP `img-src * data: blob:` im Artikel-WebView ist Teil der Entscheidung.
- Abhängigkeiten: gemeinsame `HttpClient`-Nutzung aller Feed-Services; `FeedSyncErrorKind.InsecureHttpBlocked` als bestehender Fehlerfall-Mechanismus; Koordination mit #225 (Sanitizer), #227 (Ressourcenlimits), #231 (Debugberichte) dokumentieren.

## Konfiguration

Keine explizite Konfigurierbarkeit in der Anforderung verlangt. Die Form der HTTPS-Präferenz (Probe, Vorschlag, Nutzerbestätigung) und die Behandlung der Subressourcen sind Produktentscheidungen, die im Umsetzungsplan/PR dokumentiert werden; falls eine Nutzerbestätigung gewählt wird, wäre die Entscheidung pro Feed reversible/transparent zu speichern (Annahme, aus den offenen Punkten ableitbar).

## Offene Fragen

- Wann und wie wird die HTTPS-Präferenz geprüft (Hinzufügen/Bearbeiten, Suchergebnisse, erster Sync, jeder Sync; HEAD oder GET; Begrenzung von Latenz/Datenverbrauch)?
- Ändert ein erfolgreicher HTTPS-Upgrade nur die Verbindung oder dauerhaft die gespeicherte Feed-URL? Ist eine Nutzerzustimmung nötig, und wie bleibt die Entscheidung reversible/transparent?
- Umgang mit HTTPS-Endpunkten, die erreichbar sind, aber abweichende Inhalte, ungültige Zertifikate oder fehlerhafte Redirects liefern?
- Welche Subressourcen werden einheitlich behandelt und wie (Upgrade, lokaler Cache, Blockade, Markierung)?
- Wo erscheint die HTTP-Kennzeichnung in der mobilen UI, wie wird sie lokalisiert und wie wird Warnmüdigkeit vermieden?
- Muss der Transportzustand persistiert werden (EF-Migration) oder kann er aus URL/letztem Sync abgeleitet werden?
- Erhält Mac Catalyst denselben Verhaltensumfang oder vorerst nur Dokumentation?
- Welche reale iOS-Nachweisumgebung ist verbindlich (Simulator/Gerät, iOS-Version, lokaler HTTP-only-Testserver und/oder öffentlicher HTTP-only-Feed)?
- Wie werden Redirect-Hostwechsel und -Ketten zwischen diesem Issue und #227 zugeordnet?
