<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Test-Ergebnisse

## unbewiesen

- Zeilenabdeckung ist nicht messbar: Microsoft.Testing.Platform akzeptiert weder `--collect:"XPlat Code Coverage"` noch `--logger`; die angebotene `--coverage`-Erweiterung ist im Testprojekt nicht installiert. Ein vollständiger Dateinamen-Abgleich für nicht abgedeckte Produktdateien wurde daher nicht erstellt.
- Die abschließenden Remote-CI- und Mergezustände sind nicht Bestandteil dieses lokal ausgeführten Testnachweises.

## kaputt

- Keine bestätigten Fehler in den erfolgreich abgeschlossenen lokalen Prüfungen.

## unbekannt

- Vollständige Zeilenabdeckung und eine daraus abgeleitete Liste nicht getesteter Produktdateien.
- Remote-CI-/Mergezustand zum Zeitpunkt dieses lokalen Snapshots.

## Ergebnis

**Status:** Keine Fehler

## Fehlgeschlagene Tests

Keine. Der erste Coverage-Aufruf endete mit Exit 5, weil MTP die VSTest-Optionen `--collect` und `--logger` nicht unterstützt; der vorgesehene reguläre Testlauf danach bestand. Der `dotnet test`-Wrapper reichte die xUnit-`-method`-Filter als unbekanntes `--method` weiter; der gezielte E2E-Lauf wurde direkt über die xUnit-Testanwendung ausgeführt.

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Lockfile-/Peer-Konflikt | `npm ci`; `scripts/verify-release-toolchain-install.mjs`; `npm audit` | Bestanden |
| Daten-/Runner-Regressionsschutz | `Reporter.Tests` (reguläre und `OsInterface`-Tests); gezielte `SmokeTests` mit echter App und SQLite | Bestanden |
| Mobile Benutzerflüsse/Layout | Keine UI-Änderung in diesem Wartungsschritt | Nicht erforderlich |

## Reale End-to-End-Abnahme

| Szenario | Durchgeführt über | Ergebnis |
|----------|------------------|----------|
| Windows-Appstart, Feedlistenanzeige und SQLite-Persistenz | Direkter xUnit-v3/MTP-Aufruf mit realer `Reporter.exe`, `SmokeTests.AppStarts_FeedListRenders` und `SmokeTests.DirectAdd_FeedAppearsInListAndDatabase`; Fixture-Datenbank isoliert im Temp-Verzeichnis | Bestanden (2/2, Exit 0) |

Die übrige GUI-Suite wurde nicht gestartet. Für die reine Paketwartung waren Appstart und ein Persistenz-Smoke vorgesehen; der Testcode legt die App, den Stub-Feedserver und getrennte SQLite-Testdatenbanken tatsächlich an.

## Sichtprüfung der Abnahme-Screenshots

**Status:** Nicht erforderlich — keine UI-/Layoutänderung; der gezielte Windows-Smoke prüfte Appstart und Datenpersistenz, nicht eine neue UI-Darstellung.

## Ausführungsnachweise

| Behauptung / Nachweis | Selbst ausgeführter Befehl oder geprüftes Artefakt | Ergebnis / Beleg |
|------------------------|----------------------------------------------------|------------------|
| Vollständige lokale statische Prüfungen | `.\scripts\Run-StaticChecks.ps1` | Exit 0. Format bestanden (Workspace-Ladehinweis), 0 fehlende Lizenzheader, NuGet- und npm-Securitychecks ohne Findings, Static-Analysis-Release-Build 0 Warnungen / 0 Fehler. |
| Solution-Build vor Tests | `dotnet build Reporter.sln --configuration Release` | Exit 0, 0 Fehler; 4 Warnungen in iOS-Zielcode/Tooling (2 CS0169, 1 CA1422, 1 `UseInterpreter` ohne Wirkung). |
| .NET-Tests | Coverage-Versuch: `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --logger "console;verbosity=normal"`; danach `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release --no-build --output normal` | Coverage-Versuch Exit 5 (nicht unterstützte VSTest-Optionen; Coverage-Erweiterung fehlt). Regulärer Lauf Exit 0: gesamt 918, erfolgreich 918, fehlgeschlagen 0, übersprungen 0. Enthält die Windows-`OsInterface`-Lane und SQLite-/Migrationsregressionen. |
| Windows-App-/SQLite-Smoke | `dotnet src/Reporter.E2ETests/bin/Release/net11.0-windows10.0.19041.0/Reporter.E2ETests.dll -method Reporter.E2ETests.SmokeTests.AppStarts_FeedListRenders -method Reporter.E2ETests.SmokeTests.DirectAdd_FeedAppearsInListAndDatabase` mit `REPORTER_APP_PATH` auf den Release-Windows-Build gesetzt | Exit 0; gesamt 2, Fehler 0, fehlgeschlagen 0, übersprungen 0. `Reporter.exe` wurde gestartet; der Direkt-Hinzufügen-Smoke las den Feed aus der isolierten Datenbank zurück. |
| npm-/Release-Toolchain | Node `v26.15.1` vor PATH gestellt; explizite CLI `C:/Program Files/nodejs/node_modules/npm/bin/npm-cli.js`: `npm ci`, `npm test`; `node scripts/verify-release-toolchain-install.mjs`; `npm audit` | Alle Befehle Exit 0. `npm ci`: 249 Pakete hinzugefügt, 251 geprüft, 0 Schwachstellen. Tests: 59/59 bestanden, 0 fehlgeschlagen, 0 übersprungen. Verifier: Repository-Shim, Lockauflösung und `npm ls` gültig. Audit: 0 Schwachstellen. npm `11.12.1`. |

## Umgebungssnapshot

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|----------|---------------------------------|-----------------------------|--------------------------|-----------------|-----------------|------------------------|------------------|------------------------------------------|
| `TEST-2026-12-28-d244ffa` | HEAD `d244ffa385eb0c85f51663835ffb560b2db43564`; Basis `origin/staging` `ef430f4612838ce332788f6a7fc0eb35f7125d44` | Windows 10.0.26300, PowerShell 7.6.11, .NET SDK 11.0.101 / MSBuild 18.12.4, .NET-Runtimes 10.0.16 und 11.0.1, Node 26.15.1, npm 11.12.1 | Release-Build und Release-Tests; Windows x64; npm-Prüfungen mit Node 26 vor PATH | NuGet.org und npm-Registry beim Restore/`npm ci`/Audit; E2E-Stubs lokal im Testprozess | npm-Lockgraph; synthetische E2E-Feedinhalte und isolierte temporäre SQLite-Datenbanken; keine Produktionsdaten | Lokales Entwicklerkonto; keine gesonderten Testrollen oder Veröffentlichung | Windows-Runner statt iOS-Simulator/Produktionsumgebung; E2E-Netzwerkstub statt externer Feedquelle | Laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r1, am 2026-12-28 vollständig geprüft (Root28.12.2026) |

## Zusammenfassung

- Gesamt: 918 .NET-Tests plus 59 npm-Tests und 2 gezielte E2E-Smokes
- Bestanden: 979
- Fehlgeschlagen: 0
- Übersprungen: 0

## Testabdeckung

**Abdeckung:** Nicht messbar — MTP-Coverage-Erweiterung fehlt; Details stehen unter `unbewiesen`.

## Fehlende Tests

Nicht ausgewertet: Ohne Coverage-Daten wurde kein vollständiger Dateinamen-Abgleich aller Produktquelldateien erstellt.
