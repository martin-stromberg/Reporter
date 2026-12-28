<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FeedListItem.cs / ItemListItem.cs (FeedListItem, ItemListItem)

- **Toter Code / Speculative Generality** — Die drei neuen Properties `FeedListItem.DisplayFaviconUrl` (Zeile 70), `ItemListItem.DisplayImageUrl` (Zeile 70) und `ItemListItem.DisplayFeedFaviconUrl` (Zeile 96) werden produktiv nirgends konsumiert: Nach dem Entfernen sämtlicher Remote-Bild-Bindings aus `ArticleCardView.xaml`, `ArticleRowView.xaml`, `ArticleHeroCardView.xaml`, `FeedsPage.xaml` und `FeedDetailPage.xaml` referenziert keine XAML-Datei und kein ViewModel diese Properties — einzige Verwender sind die eigenen Unit-Tests (`SecureRemoteImageUrlTests`). `SecureRemoteImageUrl.ForDisplay` selbst hat mit `ArticleDetailViewModel.FeedIconUrl` genau einen produktiven Aufrufer; die drei Model-Properties sind vorausgreifende Abstraktion für eine noch nicht existierende lokale Favicon-/Bild-Ablage.

  Empfehlung: Entweder die Properties an den verbleibenden Bindings tatsächlich verdrahten oder bis zur Einführung der lokalen Bild-/Favicon-Ablage entfernen (die Sicherheitsinvariante verbleibt bei `SecureRemoteImageUrl.ForDisplay` und dessen Tests).

### FeedsPage.xaml.cs / FeedDetailPage.xaml.cs (FeedsPage, FeedDetailPage)

- **Ablaufverantwortung / Cancellation-Lücke bei Navigation** — `OnDisappearing` meldet zwar die PropertyChanged-Subscription ab, bricht aber weder den Add-Flow (`_addFlowCancellation` in `FeedsViewModel`) noch den Edit-Flow (`_editProbeCancellation` in `FeedDetailViewModel`) ab. Verlässt der Anwender die Seite (Tabwechsel, Navigation ins Feed-Detail, Shell-Back), während die HTTPS-Upgrade-Probe läuft, bleibt der Token unkündbar: `cancellationToken.ThrowIfCancellationRequested()` in `HttpsUpgradeUrlResolver.ResolveConfirmedUrlAsync` greift nicht, der Bestätigungsdialog (`HttpsUpgradeDialog.ConfirmAsync`) wird auf einer nicht mehr sichtbaren Page aufgerufen, und bei erfolgreichem Dialog oder bei im Resolver verschlucktem Dialogfehler persistiert `TryPersistNewFeedAsync` anschließend einen Feed für einen optisch längst verlassenen Flow. Die Abbruchabdeckung ist nur für Sheet-Schließen und Eingabe-Editierung implementiert, nicht für den Seitenaustritt.

  Empfehlung: In `OnDisappearing` beider Pages den jeweiligen Flow abbrechen (z. B. über eine öffentliche `CancelPendingOperations()`-Methode des ViewModels, die `CancelAddFlowProbe`/`CancelEditProbe` aufruft), damit Dialog und Persistenz nur für sichtbare Flows stattfinden.

### FeedsViewModel.Search.cs (FeedsViewModel)

- **Toter/redundanter Code** — In `TryPersistNewFeedAsync` stehen zwei aufeinanderfolgende `if (cancellation.IsCancellationRequested) return null;`-Prüfungen ohne dazwischenliegendes `await` (einmal direkt nach dem Duplikat-Block, dann erneut nach dem synchronen Zurücksetzen von `ErrorMessage`/`SearchErrorMessage`, ca. Zeilen 358–368). Da zwischen den Prüfungen kein Yield stattfindet und Cancellation auf demselben UI-Thread ausgelöst wird, kann die zweite Prüfung niemals einen anderen Wert sehen als die erste — sie ist tot. Dasselbe Muster wiederholt sich abgeschwächt in `FeedDetailViewModel.SaveEditAsync` mit mehrfachem `IsEditSaveAbandoned` um rein synchrone Strecken.

  Empfehlung: Pro Await-Punkt genau eine Abbruchprüfung belassen und die doppelten Prüfungen ohne Zwischen-Await entfernen.

### FeedHttpsUpgradeService.cs (FeedHttpsUpgradeService)

- **Toter Code** — Die catch-Klausel `catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)` (Zeile ~55) wird vollständig von der direkt folgenden Klausel `catch (Exception) when (!cancellationToken.IsCancellationRequested)` subsumiert: `OperationCanceledException` ist eine `Exception`, der Filter ist identisch. Die erste Klausel ist unerreichbarer doppelter Code.

  Empfehlung: Die erste catch-Klausel streichen; die verbleibende allgemeine Klausel deckt den Timeout-Fall der Probe bereits ab.

## Positiv festgestellt (Fokuspunkte der Iteration)

- Native Remote-Bildanzeige ist vollständig ausgeschlossen: sämtliche Remote-`Image`-Bindings wurden aus den Listen- und Detail-Views entfernt, `ArticleDetailViewModel` filtert über `SecureRemoteImageUrl.ForDisplay`, und die CSP in `ArticleHtmlBuilder` wurde auf `img-src https: data: blob:` gehärtet (E2E-Nachweis über Server-Hit-Counter).
- `OperationCanceledException` wird in `HttpsUpgradeUrlResolver` und beiden ViewModels korrekt propagiert statt als negative Probe/Fehlschlag interpretiert; externe Cancellation und Probe-Timeout sind sauber getrennt.
- `HttpsUpgradeDialog` ist dedupliziert: beide Pages teilen den statischen Presenter inklusive redaktierter Host/Port-Formatierung.
- `FeedTransportHandler` implementiert die Redirect-Matrix korrekt: HTTPS→HTTP-Downgrade auch nach Upgrade in der Kette blockiert, Hop-Limit exakt 5 Follows (initial + 5 = 6 Requests, durch E2E-Test und Hit-Counter belegt), sensitive Header (`Authorization`, `Cookie`, `Proxy-Authorization`) werden cross-origin gestripped, Methoden-/Content-Erhalt bei 301/302/303/307/308 korrekt, Fehlermeldungen credentials-/pfadfrei redacted.
- UI-Threading: Die Bestätigungsdialoge laufen über die ViewModel-Awaits auf dem erfassten UI-SynchronizationContext; `ConfigureAwait(false)` ist auf Service-Ebene beschränkt.
- E2E-Fix Group/Pane: Karten werden in `E2EPageHelpers`/`UiRetry` kontrolliert über `Group`-oder-`Pane`-Bedingung aufgelöst, mit aussagekräftigem Tree-Snapshot im Timeout-Fall.
- Keine Root-Artefakte: keine `nul`-Datei, keine Streu-Dateien im Repo-Root; `scripts/devtools/TestFeedServer.py` ist im Plan verankert und `__pycache__` git-ignored.
- Build der geänderten Core-Projekte fehlerfrei (0 Warnungen/0 Fehler, inkrementell).

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `src/Reporter.Core/Models/FeedListItem.cs`
- `src/Reporter.Core/Models/ItemListItem.cs`
- `src/Reporter.Core/Models/SecureRemoteImageUrl.cs` (neu)
- `src/Reporter.Core/Interfaces/IFeedHttpsUpgradeService.cs` (neu)
- `src/Reporter.Core/Resources/Strings/AppResources.Designer.cs`
- `src/Reporter.Core/Resources/Strings/AppResources.de.resx`
- `src/Reporter.Core/Resources/Strings/AppResources.resx`
- `src/Reporter.Core/Services/ArticleHtmlBuilder.cs`
- `src/Reporter.Core/Services/ArticleHtmlSanitizer.cs`
- `src/Reporter.Core/Services/Atom03NormalizingXmlReader.cs`
- `src/Reporter.Core/Services/FeedHttpsUpgradeService.cs` (neu)
- `src/Reporter.Core/Services/FeedSearchService.cs`
- `src/Reporter.Core/Services/FeedSyncErrorKind.cs`
- `src/Reporter.Core/Services/FeedSyncService.cs`
- `src/Reporter.Core/Services/FeedTransportHandler.cs` (neu)
- `src/Reporter.Core/Services/HttpsUpgradeUrlResolver.cs` (neu)
- `src/Reporter.Core/Services/SecureTransportException.cs` (neu)
- `src/Reporter.Core/Services/SecureTransportReason.cs` (neu)
- `src/Reporter.Core/ViewModels/FeedDetailViewModel.cs`
- `src/Reporter.Core/ViewModels/FeedsViewModel.cs`
- `src/Reporter.Core/ViewModels/FeedsViewModel.Search.cs`
- `src/Reporter/MauiProgram.cs`
- `src/Reporter/ViewModels/ArticleDetailViewModel.cs`
- `src/Reporter/Views/ArticleCardView.xaml`
- `src/Reporter/Views/ArticleHeroCardView.xaml`
- `src/Reporter/Views/ArticleRowView.xaml`
- `src/Reporter/Views/FeedDetailPage.xaml`
- `src/Reporter/Views/FeedDetailPage.xaml.cs`
- `src/Reporter/Views/FeedsPage.xaml`
- `src/Reporter/Views/FeedsPage.xaml.cs`
- `src/Reporter/Views/HttpsUpgradeDialog.cs` (neu)
- `src/Reporter.Tests/FakeFeedHttpsUpgradeService.cs` (neu)
- `src/Reporter.Tests/FakeFeedIconService.cs`
- `src/Reporter.Tests/FeedDetailViewModelTests.cs`
- `src/Reporter.Tests/FeedDetailViewModelTests_HttpsUpgrade.cs` (neu)
- `src/Reporter.Tests/FeedHttpsUpgradeServiceTests_ProbeResults.cs` (neu)
- `src/Reporter.Tests/FeedHttpsUpgradeServiceTests_UrlFormation.cs` (neu)
- `src/Reporter.Tests/FeedListItemTests_Transport.cs` (neu)
- `src/Reporter.Tests/FeedSearchServiceTests_SecureTransport.cs` (neu)
- `src/Reporter.Tests/FeedSyncErrorKindTests.cs`
- `src/Reporter.Tests/FeedSyncServiceTests_SecureTransport.cs` (neu)
- `src/Reporter.Tests/FeedTransportHandlerTests_Redaction.cs` (neu)
- `src/Reporter.Tests/FeedTransportHandlerTests_Redirects.cs` (neu)
- `src/Reporter.Tests/FeedTransportHandlerTests_RequestCloning.cs` (neu)
- `src/Reporter.Tests/FeedsViewModelTests.cs`
- `src/Reporter.Tests/FeedsViewModelTests_HttpsUpgrade.cs` (neu)
- `src/Reporter.Tests/FeedsViewModelTests_SecureTransportSearch.cs` (neu)
- `src/Reporter.Tests/HttpsUpgradeUrlResolverTests.cs` (neu)
- `src/Reporter.Tests/SecureRemoteImageUrlTests.cs` (neu)
- `src/Reporter.Tests/ArticleHtmlBuilderTests.cs`
- `src/Reporter.Tests/ArticleHtmlSanitizerTests.cs`
- `src/Reporter.Tests/ServiceCollectionTests.cs`
- `src/Reporter.E2ETests/ArticleImageTests.cs`
- `src/Reporter.E2ETests/E2EPageHelpers.cs`
- `src/Reporter.E2ETests/FeedDbAssertions.cs`
- `src/Reporter.E2ETests/FeedTransportTests.cs` (neu)
- `src/Reporter.E2ETests/Fixtures/image-followup-feed.xml` (neu)
- `src/Reporter.E2ETests/StubFeedServer.cs`
- `src/Reporter.E2ETests/UiRetry.cs`
- `scripts/devtools/TestFeedServer.py` (neu)
