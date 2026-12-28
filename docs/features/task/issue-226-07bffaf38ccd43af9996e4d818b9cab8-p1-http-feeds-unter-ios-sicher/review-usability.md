<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Usability-Review

## Ergebnis

**Status:** Keine Befunde

## Befunde

Keine.

## Prüfnotizen zu den fachlichen Schwerpunkten

- **HTTP-Kennzeichnung:** Auf den Feed-Karten (`FeedsPage`) und in der Feed-Detailansicht erscheint bei Feeds mit `http://`-Adresse eine dezent, passiv wirkende Pille „Unverschlüsselt (HTTP)" mit Warnfarben per `AppThemeBinding` (Light/Dark). Die Kennzeichnung ist nicht-blockierend, benötigt keine Interaktion und erzeugt keine Warnmüdigkeit. Die Ableitung aus der gespeicherten URL ist nachvollziehbar: Da ein bestätigtes HTTPS-Upgrade die URL dauerhaft ersetzt, ist eine verbleibende `http://`-Adresse tatsächlich der aktiv verwendete Transport.
- **HTTPS-Upgrade-Dialog nur bei URL-Eingabe/-Änderung:** Die Probe läuft ausschließlich in den Add-/Edit-Flows (`HttpsUpgradeUrlResolver`), nur für explizit eingegebene `http://`-Adressen, nur online und im Edit-Fall nur bei tatsächlich geänderter Adresse (`string.Equals(url, feed.Url)`-Vergleich in `FeedDetailViewModel.SaveEditAsync`). Beim Sync, bei der Suche nach Stichworten und beim bloßen erneuten Speichern unveränderter Daten erscheint kein Dialog. Wird die Adresse während der Probe weiterbearbeitet oder das Blatt geschlossen, wird die Probe verworfen und nichts persistiert — kein verspäteter Dialog, keine wirkungslose Aktion. Ein abgelehntes Upgrade wird nicht erneut abgefragt, solange die Adresse unverändert bleibt; die Entscheidung ist durch erneutes Bearbeiten der Adresse reversibel.
- **Dialogtext ohne interne Details:** „Dieselbe Feed-Adresse ist verschlüsselt unter {Host} erreichbar. Soll die sichere Adresse verwendet werden?" — es wird nur Host (plus nicht-standardmäßiger Port) genannt, niemals Pfad, Query, Credentials oder technische Schlüssel (`HttpsUpgradeDialog.FormatHostPort`). Die Frage ist mit Ja/Nein eindeutig beantwortbar.
- **Verständliche Fehlertexte:** `FeedErrorKindHttpsDowngradeBlocked` erklärt in Alltagssprache, dass der Server von verschlüsselt auf unverschlüsselt zurückverwiesen hat, dass die App die unsichere Umleitung blockiert hat, und nennt konkrete Handlungsoptionen (Adresse in den Feed-Einstellungen auf „https://" prüfen, sonst Anbieter kontaktieren). Keine internen Bezeichner, keine Exception-Texte, keine URLs mit sensiblen Bestandteilen. Derselbe verständliche Text wird sowohl im Feed-Status als auch in der Feed-Suche angezeigt.
- **Fallbacks statt Remote-Favicons/Bildern:** Native Bild-Controls laden keine Remote-Bilder mehr (`SecureRemoteImageUrl.ForDisplay` lässt nur lokale/inline Quellen durch); stattdessen erscheint durchgehend die bekannte Initialen-Kachel des Feeds — ein konsistenter, bereits etablierter Fallback ohne leere oder kaputte Bildflächen. Artikelbilder erscheinen nur, wenn sie lokal durch die Pipeline gespeichert wurden. Im Artikel-WebView beschränkt die CSP `img-src` auf `https: data: blob:`; HTTP-Bilder werden still blockiert. Das ist eine zulässige, in der Anforderung ausdrücklich offen gelassene Produktentscheidung (Option „blockieren") und für den Anwender nicht irritierend, da keine Fehlermeldungen oder Platzhalter mit technischem Inhalt erscheinen.
- **Keine internen Details / keine technischen Kennungen:** An keiner Stelle muss der Anwender IDs, Schemasyntax oder technische Schlüssel kennen; alle neuen Interaktionen laufen über die bestehenden, verständlich beschrifteten Einstiege (Feed hinzufügen, Feed bearbeiten) mit den etablierten Dialogmustern (`DisplayAlertAsync`).
- **Aktionswirksamkeit:** Die Bestätigungs-Callbacks sind in beiden Seiten verdrahtet (`FeedsPage.xaml.cs`, `FeedDetailPage.xaml.cs` → `HttpsUpgradeDialog.ConfirmAsync`); die HTTP-Kennzeichnung ist bewusst `InputTransparent="True"` und rein informativ, wirkt daher nicht als wirkungslose Aktion.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Feed mit HTTP-Adresse hinzufügen (Probe, Upgrade-Dialog, Bestätigung/Ablehnung) → unauffällig
- Feed-Adresse bearbeiten/ändern (Probe nur bei tatsächlicher Adressänderung, Abbruch bei weiterer Eingabe oder Blatt-Schließen) → unauffällig
- Unverändertes Speichern anderer Feed-Einstellungen ohne erneute Upgrade-Abfrage → unauffällig
- HTTP-Kennzeichnung in Feed-Liste und Feed-Detail ablesen → unauffällig
- Downgrade-Fehler nach Sync oder Suche verstehen und korrigieren → unauffällig
- Artikel- und Feed-Listen ohne Remote-Bilder/Favicons mit Initialen-Fallback nutzen → unauffällig
- Artikeldarstellung im WebView mit blockierten HTTP-Bildern → unauffällig

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `src/Reporter/Views/FeedsPage.xaml`
- `src/Reporter/Views/FeedsPage.xaml.cs`
- `src/Reporter/Views/FeedDetailPage.xaml`
- `src/Reporter/Views/FeedDetailPage.xaml.cs`
- `src/Reporter/Views/HttpsUpgradeDialog.cs`
- `src/Reporter/Views/ArticleCardView.xaml`
- `src/Reporter/Views/ArticleHeroCardView.xaml`
- `src/Reporter/Views/ArticleRowView.xaml`
- `src/Reporter.Core/ViewModels/FeedsViewModel.cs`
- `src/Reporter.Core/ViewModels/FeedsViewModel.Search.cs`
- `src/Reporter.Core/ViewModels/FeedDetailViewModel.cs`
- `src/Reporter.Core/Services/HttpsUpgradeUrlResolver.cs`
- `src/Reporter.Core/Models/FeedListItem.cs`
- `src/Reporter.Core/Models/ItemListItem.cs`
- `src/Reporter.Core/Models/SecureRemoteImageUrl.cs`
- `src/Reporter.Core/Services/ArticleHtmlBuilder.cs`
- `src/Reporter.Core/Resources/Strings/AppResources.resx`
- `src/Reporter.Core/Resources/Strings/AppResources.de.resx`
