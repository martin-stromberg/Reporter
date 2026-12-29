<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Plan-Review

## unbewiesen

Die vollständige Laufzeitabnahme, lokale statische Prüfung mit Exit 0 ohne Findings, Lizenzprüfung, unabhängiges Code-Review und der Remote-Abschluss sind in diesem Plan-Review nicht nachgewiesen. Der Implementierer meldet erfolgreiches `npm ci`, 59/59 Node-Tests, erfolgreichen Installationsverifier und Audit ohne Findings; das sind übergebene Ergebnisse, keine hier ausgeführten Tests. Die zugehörigen Laufzeit-/Commit-Snapshots sind im Abnahmeschritt zu dokumentieren.

## kaputt

Keine bestätigte Lücke der geplanten Codeumsetzung im Integrationsdiff und den unten benannten Fundstellen. Das ist keine Aussage über noch nicht ausgeführte Regressionstests.

## unbekannt

Aktueller Remote-PR-/CI-/Mergezustand und finaler .NET-/Windows-E2E-Prüfstand wurden hier nicht abgefragt. Der Orchestrator meldet inzwischen Draft-PR #253 und CI-Run `52365434828`; deren Abschluss ist hier nicht geprüft. Insbesondere belegt die lokale Integration der zwölf Heads noch keinen Abschluss der Original-PRs auf GitHub.

## Ergebnis

Vollständig umgesetzt

Alle geplanten Codeänderungen sind vorhanden. Die Umsetzung ist damit bereit für die nachgelagerten Reviews und Abnahmen; der Gesamtauftrag einschließlich Checks, PR, CI und Merge bleibt offen.

## Prüfbasis und Snapshot

| Snapshot | Stand und Umgebung | Konfiguration / Dienste / Daten / Rolle | Reichweite und Referenz |
|---|---|---|---|
| PLAN-REVIEW-20261228 | HEAD `d244ffa385eb0c85f51663835ffb560b2db43564`, Basis `origin/staging` = `ef430f4612838ce332788f6a7fc0eb35f7125d44`; Windows, PowerShell 7.6.11 | Lokale Datei-/Git-Leseprüfung; kein Dienstkontakt, keine App-Ausführung oder Testdatenänderung; Reviewerrolle. Node/npm/.NET-Versionen für diesen statischen Nachweis nicht erhoben. | Alle folgenden Befunde beziehen sich auf diesen Snapshot. Laut Umgebungsbeschreibung der Entwicklungsmaschine r1, am 2026-12-28 vom Orchestrator geprüft; keine eigenständige Umgebungsabnahme. |

Vollständig gelesen: `AGENTS.md`, `CONTRIBUTING.md`, `README.md`, die drei Eingaben `requirement.md`, `inventory.md`, `plan.md`, die vorhandene lokale `todo.md`, der Lifecycle-Prüfablauf samt Betriebsvertrag sowie das bestehende Featuremuster `docs/features/task/issue-226-07bffaf38ccd43af9996e4d818b9cab8-p1-http-feeds-unter-ios-sicher/review.md`. Dieses Muster begründet die Trennung von Codeumsetzung und noch offenen Nachweisen. Die Ablage bleibt im bestehenden Featureverzeichnis. Eine separate `dependabot-2026-12-28-tasks.md` wurde mit `rg --files docs/features` und diesem Dateinamensmuster nicht gefunden; das vorhandene `todo.md` bleibt das vom Orchestrator zu pflegende Sichtbarkeitsdokument.

## Umgesetzte Planelemente

- [x] Zwölf Originalheads erhalten: `git log --merges --format='%h %p %s' origin/staging..HEAD` zeigt jeweils einen Merge mit dem Originalhead als zweitem Elterncommit: #237 `96a9a1b`, #238 `17f2f86`, #239 `0d9291a`, #241 `335b569`, #242 `0315372`, #243 `14ef32a`, #246 `67f8ee6`, #247 `9ae09ad`, #248 `a23040b`, #250 `fc3de74`, #251 `60f8346`, #252 `eecd1a5`. Die Basis enthält den angegebenen Merge von #236.
- [x] Node-Zielstände in `package.json`, Symbol `devDependencies`: Analyzer 14.0.0, GitHub 13.0.2, Notes 15.0.1, Conventional Commits 10.4.3 und semantic-release 26.0.3. `package-lock.json`, gleichnamige Einträge unter `packages`, enthält dieselben Versionen.
- [x] Peer-/Shim-Anpassung im Lockgraphen: `package-lock.json`, `packages["node_modules/@semantic-release/core"]` = 1.0.0 erfüllt die dort erfassten Plugin-Peers `>=1.0.0`; semantic-release verlangt `^1.0.0`. Das lokale npm-Shim steht in `stubs/semantic-release-npm/package.json` und im Lockfile auf 14.0.0, passend zur neuen Range `^14.0.0`. Root-`file:`-Abhängigkeit, Override und Lockfile-Link bleiben erhalten. Dies ist die geplante notwendige Kompatibilitätskorrektur.
- [x] Action-Pins entsprechen den Originalcommits: fünf `setup-node`-Verwendungen auf `8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce` mit Kommentar v7.2.0 in `.github/workflows/pr-staging-ci.yml:107`, `staging-ci.yml:104,280` und `release.yml:39,204`; jeweils Node `>=26.13 <27`. `deploy-pages.yml:37` enthält `upload-pages-artifact` auf `184611a949513b20f61dfa428290541c8711cfdf` mit v5.0.1. Suchraum `.github/workflows`, Muster `actions/setup-node|actions/upload-pages-artifact|node-version:` erfasst sämtliche betreffenden Verwendungen.
- [x] xUnit v3 4.0.4 und Runner 4.0.2 in `src/Reporter.Tests/Reporter.Tests.csproj:21–22` und `src/Reporter.E2ETests/Reporter.E2ETests.csproj:19–20` vorhanden.
- [x] EF Design/SQLite 11.0.1 in `src/Reporter.Data/Reporter.Data.csproj:18,22`, EF SQLite 11.0.1 in `src/Reporter.Tests/Reporter.Tests.csproj:17`, Microsoft.Data.Sqlite 11.0.1 in `src/Reporter.E2ETests/Reporter.E2ETests.csproj:17` vorhanden. Suchraum `src/**/*.csproj`, Muster der fünf betroffenen Paketnamen, zeigt die geplanten Fundstellen vollständig.
- [x] Vier reale API-Smokes in `scripts/release-toolchain.test.mjs`, Suite `installed release plugins with repository configuration`: importieren installierte `analyzeCommits`/`generateNotes`, übernehmen Pluginoptionen aus `release.config.js` und prüfen `fix` → patch, `feat` → minor, Breaking Change → major sowie `chore` → keine Freigabe. Notes enthalten die erwarteten Inhalte beziehungsweise lassen den Wartungscommit aus; Breaking-Change-Text wird geprüft. Der synthetische Kontext löst keine Veröffentlichung aus.
- [x] Bestehende Release-/Shim-Verträge erhalten: `release.config.js`, `releasePlugins`/`dryRunPlugins`, nutzt weiter `conventionalcommits` ohne npm-Plugin. `scripts/release-toolchain.test.mjs` prüft weiterhin Konfiguration, Lockfile, Shim-Range und Fail-fast-Verhalten; `scripts/verify-release-toolchain-install.mjs` prüft installiertes Linkziel, Range, unerwünschte npm-Kopien und `npm ls --all`. Beide Staging-Workflows behalten im Job `release-toolchain` Installation, Tests und Verifier bei.

## Offene Aufgaben

Keine fehlenden oder teilweise umgesetzten Codeelemente. Folgende geplante Prozessschritte bleiben beim Orchestrator noch auszuführen beziehungsweise nachzuweisen:

- [ ] .NET-Suite einschließlich regulärer/OS-Lane, SQLite-/Migrationsregressionen und bestehender Windows-E2E-Smoke; konkrete Resultate und Umgebungssnapshots in `test-results.md` erfassen.
- [ ] `scripts/Run-StaticChecks.ps1` mit Exit 0 ohne Findings sowie Lizenzprüfung und unabhängiges Code-Review abschließen.
- [ ] Gemeldeten Integrations-PR #253 zurücklesen beziehungsweise aktualisieren, finalen Head und erforderliche CI-Gates prüfen; vor Merge Basis, Head, Reviews und Mergefähigkeit frisch abfragen.
- [ ] Integrationsmerge und enthaltene Updates zurücklesen, danach die zwölf Original-PR-Endzustände prüfen beziehungsweise abschließen und rücklesen. `todo.md` entsprechend den tatsächlich erreichten Schritten aktualisieren.

## Hinweise und Stabilitätsbilanz

Der geprüfte Diff verändert Manifeste, Action-Pins, Toolchain-Tests, das Shim-Versionsfeld und Featuredokumentation. Er enthält keine Produktklassen, UI-Flows oder Datenbankschemaänderungen (`git diff --name-only origin/staging HEAD` als vollständiger Suchraum). Die Einstufung als technische Wartung, Stufe 3, bleibt deshalb passend; zusätzliche Dienst- oder mobile UI-Gates sind nicht erforderlich.

Für die berührten Release-, Testdiscovery- und Datenzugriffspfade sind die geplanten Regressionseinstiege vorhanden. Der statische Fortbestand der Konfiguration ist geprüft; tatsächliche Runner-/SQLite-Kompatibilität, installierter Gesamtgraph, Releaseverhalten und Remote-Abschluss bleiben bis zur jeweiligen Ausführung unbewiesen. Dieser Review hat keine Builds oder Tests gestartet und ausschließlich dieses Dokument erstellt.
