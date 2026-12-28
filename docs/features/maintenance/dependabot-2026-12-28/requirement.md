<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Übersetzte Anforderung: Dependabot-Wartung nach PR #236 (2026-12-28)

**Ablage:** `docs/features/maintenance/dependabot-2026-12-28/requirement.md` (gemäß dem vorhandenen Wartungsverzeichnis und dem Muster unter `docs/features/task/issue-226-07bffaf38ccd43af9996e4d818b9cab8-p1-http-feeds-unter-ios-sicher/`).

## Anforderungstyp

Feature-Wunsch — technische Wartung bestehender Abhängigkeiten und zugehöriger CI-/Release-Abläufe.

## Fachliche Zusammenfassung

Nach dem erfolgreichen Merge von PR #236 (`ef430f4612838ce332788f6a7fc0eb35f7125d44`) sollen die zwölf noch offenen Dependabot-PRs #237, #238, #239, #241, #242, #243, #246, #247, #248, #250, #251 und #252 in einem gemeinsamen Wartungszweig auf Basis des jeweils neuesten `origin/staging` konsolidiert werden. Die Aktualisierungen werden in drei fachlichen Bereichen zusammengeführt: Node-/GitHub-Automatisierung, xUnit-Testabhängigkeiten und EF-Core-/SQLite-Abhängigkeiten. Nach Behebung etwaiger Integrationskonflikte müssen die relevanten Checks erfolgreich sein; anschließend wird der gemeinsame Wartungs-PR gemergt und werden die ursprünglichen Dependabot-PRs abgeschlossen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Die zwölf nach PR #236 offenen Dependabot-Änderungen samt ihren Abhängigkeitsmanifesten, betroffenen CI-/Release-Konfigurationen und Integrationskonflikten.
- **Auslösende Ereignisse:** PR #236 ist erfolgreich gemergt; der gemeinsame Wartungszweig wird auf den neuesten Stand von `origin/staging` gebracht und die verbleibenden PR-Änderungen werden integriert.
- **Erwartete Wirkung:** Ein gemeinsamer Wartungs-PR enthält die konsolidierten Aktualisierungen. Konflikte sind behoben, die einschlägigen Checks sind erfolgreich, und nach Merge des Wartungs-PRs sind die zugehörigen ursprünglichen Dependabot-PRs abgeschlossen.
- **Umgang mit fehlenden Objekten:** Der Wartungszweig `maintenance/dependabot-2026-12-28` wird auf Basis von `origin/staging` verwendet. PR #236 gilt als bereits gemergt. Die zwölf genannten Dependabot-PRs sind die zu bearbeitenden Eingaben; zusätzliche PRs werden nicht vorausgesetzt.
- **Scope-Ausschlüsse:** Keine zusätzlichen Abhängigkeitsupdates außerhalb der zwölf genannten PRs; keine Produkt- oder UI-Funktionserweiterung; keine Änderungen an Infrastruktur oder Umgebungsbeschreibung.

## Betroffene Klassen und Komponenten

- **Abhängigkeiten und Manifeste:** `setup-node` 7.2.0 (#237); `xunit.runner.visualstudio` 4.0.2 (#238); `xunit.v3` 4.0.4 (#239); `Microsoft.Data.Sqlite` 11.0.1 (#241); `Microsoft.EntityFrameworkCore.Design` 11.0.1 (#242); `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1 (#243).
- **GitHub-Automatisierung:** `upload-pages-artifact` 5.0.1 (#246), `release-notes-generator` 15.0.1 (#247), `commit-analyzer` 14.0.0 (#248), `conventionalcommits` 10.4.3 (#250), `semantic-release` 26.0.3 (#251) und `semantic-release/github` 13.0.2 (#252), jeweils in den von den Original-PRs betroffenen Workflows oder Konfigurationen.
- **Tests und CI:** Die durch xUnit-, EF-Core-/SQLite- und GitHub-Aktionsupdates betroffenen Builds, Tests und Checks.
- **UI und Datenmodell:** Keine Änderungen verlangt.

## Implementierungsansatz

Die Änderungen der zwölf offenen PRs werden nach den drei genannten Bereichen in `maintenance/dependabot-2026-12-28` konsolidiert. Der Zweig wird auf den neuesten `origin/staging` gebracht; dabei entstehende Konflikte werden aufgelöst. Nach erfolgreichen relevanten Checks wird der gemeinsame Wartungs-PR gemergt und die ursprünglichen PRs werden abgeschlossen. Die fachliche Aufteilung begründet keine zusätzlichen Änderungen über die angegebenen PR-Inhalte hinaus.

## Konfiguration

Keine neue Konfiguration verlangt. Bestehende Paket- und Workflow-Konfigurationen werden nur im Umfang der genannten Dependabot-Updates angepasst.

## Offene Fragen

Keine aus der Anforderung ersichtlich.
