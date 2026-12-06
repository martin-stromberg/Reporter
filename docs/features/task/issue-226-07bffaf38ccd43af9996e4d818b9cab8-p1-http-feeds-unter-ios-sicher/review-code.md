<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Code-Review

## Ergebnis

**Status:** Vollständig umgesetzt

## Befunde

Keine. Alle vier Befunde der Voriteration (review-code.1.md) sind behoben; die Nachprüfung fand keine neuen Regressions- oder Qualitätsbefunde.

### Verifikation der Voriterations-Befunde

1. **Tote Display*-Properties** — Behoben: `DisplayFaviconUrl`/`DisplayImageUrl`/`DisplayFeedFaviconUrl` und die zugehörigen Tests sind vollständig entfernt; kein verbliebener Verweis im gesamten Arbeitsbaum (`grep` über `src` ohne bin/obj: keine Treffer). `SecureRemoteImageUrlTests` prüft jetzt nur noch die produktiv genutzte `SecureRemoteImageUrl.ForDisplay`-Invariante.
2. **Cancellation-Lücke bei Navigation** — Behoben: `FeedsViewModel.CancelPendingAddFlowProbe()` (Zeile 231) und `FeedDetailViewModel.CancelPendingEditProbe()` (Zeile 852) sind öffentlich dokumentiert und werden in `FeedsPage.OnDisappearing` (Zeile 49) bzw. `FeedDetailPage.OnDisappearing` (Zeile 65) aufgerufen. Die neuen Tests `DirectAdd_PageDisappearingDuringProbe_DoesNotPersistOrConfirm` und `SaveEdit_PageDisappearingDuringProbe_DoesNotPersistOrConfirm` belegen, dass weder Dialog noch Persistenz nach Seitenaustritt stattfinden.
3. **Redundante Cancellation-Checks** — Behoben in `TryPersistNewFeedAsync`: das doppelte aufeinanderfolgende Prüfpaar ohne Zwischen-Await ist entfernt; verblieben ist genau eine Prüfung pro Schritt. Die konsistente Defensivprüfung in `SaveEditAsync` (je eine Prüfung pro Await-/Schreibschritt) ist als einheitliches Muster akzeptabel.
4. **Subsumierte catch-Klausel** — Behoben: `FeedHttpsUpgradeService` enthält nur noch die allgemeine Klausel `catch (Exception) when (!cancellationToken.IsCancellationRequested)` (Zeile 55); externe Cancellation propagiert korrekt, der 5-s-Probe-Timeout wird weiterhin als negative Probe gewertet.

### Regressionsprüfung der Fokusbereiche

- **Cancellation-Token-Disposal:** `Cancel()` läuft in beiden `Cancel*Probe`-Methoden vor `Dispose()`; Tokens werden vor einem möglichen Dispose als Struct erfasst, `CancellationTokenSource.IsCancellationRequested` ist nach Dispose in .NET lesbar, und da alle Abbruchauslöser auf demselben UI-Thread laufen, kann die synchron ablaufende Zuweisungssequenz (`CancelAddFlowProbe` → Feldzuweisung) nicht zerrissen werden. Kein Fehler gefunden.
- **Page-Navigation:** `DisplayAlertAsync` löst kein `OnDisappearing` aus — der Upgrade-Dialog kann sich also nicht selbst abbrechen; Tabwechsel/Navigation brechen den Flow dagegen wie intendiert ab. `OnDisappearing` eines erfolgreich abgeschlossenen Flows cancelt lediglich die bereits verbrauchte, abgeschlossene Quelle — folgenlos.
- **UI-Threading:** Die Dialoge werden nach wie vor auf dem erfassten UI-SynchronizationContext aufgerufen; die neuen Cancel-Aufrufe erfolgen aus `OnDisappearing` auf dem UI-Thread ohne Warten auf die Probe — kein Deadlock-Pfad.
- **Testbare Korrektheit:** Gezielte Testläufe (bestehender Build) bestanden: 43/43 `*HttpsUpgrade*`-Tests und 56/56 `FeedTransportHandler`/`FeedHttpsUpgradeService`/`SecureRemoteImageUrl`-Tests, darunter die beiden neuen Page-Disappearing-Tests. Build von `Reporter.Core` und `Reporter.Tests` aktuell und fehlerfrei (0 Warnungen/0 Fehler).
- **Synchronisation.md:** Dokumentationskorrektur zu nativen Remote-Bildern ist konsistent mit dem umgesetzten Verhalten (keine nativen Remote-Bilder, CSP `img-src https: data: blob:`).

Die übrigen positiven Feststellungen der Voriteration (vollständiger Ausschluss nativer Remote-Bilder, Redirect-Matrix des `FeedTransportHandler`, deduplizierter `HttpsUpgradeDialog`, E2E-Group/Pane-Fix, keine Root-Artefakte) wurden erneut stichprobenartig verifiziert und bleiben gültig.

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
- `docs/help/anwendung/synchronisation.md`
