<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Offene Aufgaben

Erstellt am: 2026-12-06
Abbruchgrund: Externe Nachweisumgebung nicht verfügbar (kein erreichbarer macOS-/iOS-Buildhost; vorbestehender upstream npm-Audit-Befund)

Die Implementierung, Reviews und alle in dieser Windows-Umgebung ausführbaren
Tests sind abgeschlossen. Die folgenden Punkte konnten hier nicht erbracht
werden und bleiben als dokumentierte Nacharbeiten bzw. Anwender-Entscheidungen
offen.

## Offene Planelemente

Keine — `review.md` trägt den Status `Vollständig umgesetzt`.

## Code-Review-Befunde

Keine — `review-code.md` trägt den Status `Vollständig umgesetzt` ohne Befunde.

## Usability-Befunde

Keine — `review-usability.md` trägt den Status `Keine Befunde`.

## Lizenz-Unstimmigkeiten

Keine — `license-check.md` trägt den Status `Keine Unstimmigkeiten`; es wurden keine neuen Drittanbieter-Abhängigkeiten eingeführt.

## Fehlgeschlagene Tests

Keine in den ausführbaren Lanes — Unit-/Integrationstests und die FlaUI-E2E-Suite sind grün; Format-, Lizenzheader-, NuGet-Security- und Static-Analysis-Checks laufen einzeln grün.

## Verbleibende externe Nachweise und Blocker

- [ ] `IOS-HTTPS-MANUAL-VERIFY` — manuelle iOS-Simulator-/Geräte-Nachweise gemäß `test-results.md`: HTTP-only-Happy-Path mit Chip-Screenshots Light/Dark, Redirect-Loop-Zählernachweis gegen `scripts/devtools/TestFeedServer.py` und HTTPS-Zusatzbeobachtung. Der konfigurierte Mac-SSH-Buildhost war in dieser Umgebung nicht erreichbar (`BatchMode`-Verbindung: Timeout), daher wurde kein iOS-Nachweis behauptet.
- [ ] Vorbestehender npm-Audit-Befund der Release-Toolchain — `semantic-release` zieht transitiv ein gebündeltes `npm` mit verwundbarem `tar`/`minimatch`; `package-lock.json` ist in diesem Change unverändert, ein fixed npm-Release ist nicht verfügbar und das einzige automatische „fix" wäre ein Breaking-Downgrade von `semantic-release`. Der Gesamtlauf `Run-StaticChecks.ps1` scheitert deshalb weiterhin am Security-Gate, obwohl Format, Lizenzheader, NuGet-Security und Static Analysis einzeln grün sind. Der Toolchain-Befund ist separat als Issue #228 erfasst und gehört nicht zu diesem Feature-Change.

## Anmerkung

Der PR muss beide Blocker ausdrücklich nennen. Ein Merge durch den Anwender
gilt zugleich als Entscheidung, die iOS-Abnahme entweder selbst nachzuholen
oder bewusst zu einem späteren Zeitpunkt nachzuziehen; sie wird hier nicht
als erbracht behauptet.
