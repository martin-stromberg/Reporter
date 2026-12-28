<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme: Dependabot-Wartung nach PR #236

Untersucht wurden auf Basis von `origin/staging` (`ef430f4612838ce332788f6a7fc0eb35f7125d44`) die Paketmanifeste, Release- und GitHub-Actions-Konfiguration, die drei betroffenen .NET-Projekte sowie die zugehörigen Prüfpfade der zwölf in `requirement.md` genannten PRs. Die Arbeitskopie steht auf `maintenance/dependabot-2026-12-28`; ihre Feature-Dokumentation ist untracked und gehört nicht zum untersuchten Basiscommit.

## Zusammenfassung

- `package.json` und `package-lock.json` pinnen die Release-Toolchain derzeit auf `semantic-release` 26.0.1, `commit-analyzer` 13.0.1, `release-notes-generator` 14.1.1, `github` 12.0.9 und `conventionalcommits` 9.3.1. Der Lockfile-Graph enthält zudem `@semantic-release/core` 1.0.0-beta.13 und das repositoryinterne `@semantic-release/npm`-Shim als `file:`-Abhängigkeit.
- `release.config.js` lädt Analyzer und Notes-Generator mit `preset: "conventionalcommits"`; für Dry Runs wird nur der Analyzer geladen. `semantic-release` 26 benötigt Node `>=26.13`; die Release-, Staging- und PR-Workflows pinnen bereits `>=26.13 <27`.
- Die betroffenen GitHub-Actions sind aktuell `actions/setup-node` v7 und `actions/upload-pages-artifact` v3. Die genannten PR-Zielversionen sind in `requirement.md` festgehalten.
- `Reporter.Data`, `Reporter.Tests` und `Reporter.E2ETests` verwenden EF-Core/SQLite 11.0.0; die beiden Testprojekte verwenden xUnit v3 4.0.3 und den Visual-Studio-Runner 4.0.1. `Microsoft.Data.Sqlite` ist im E2E-Projekt 11.0.0.
- Bei `conventionalcommits` 9.x → 10.x liegt ein Major-Upgrade vor; die bestehende Konfiguration nutzt den Preset-Namen direkt. Das aktualisierte Major-Verhalten muss daher mit der vorhandenen Release-Konfiguration betrachtet werden. Die neuen Semantic-Release-Pakete gehören zur Node-26.13+-Toolchain; Peer-Abhängigkeiten um `@semantic-release/core` sind im Lockfile relevant für die gemeinsam aktualisierten Plugins.
- Test-Ausgangszustand wurde in diesem Schritt nicht ausgeführt. Vorhandene Prüfbefehle und Regressionstest-Suiten sind unten aufgeführt; es gibt keine gemessenen Pass-/Fail-Zahlen.

## Manifeste und Release-Toolchain

`package.json` definiert `npm test` als `node --test "scripts/*.test.mjs"` und `npm run release` als `semantic-release`. `package-lock.json` ist Lockfile-Version 3 und bildet den konkreten Installationsgraphen ab. Die Konfiguration in `release.config.js` bindet die Conventional-Commits-Presets ein und konfiguriert GitHub-Assets aus Umgebungsvariablen.

Die Release-Toolchain enthält bereits gezielte Absicherung: `scripts/verify-release-toolchain-install.mjs` prüft nach `npm ci` die Installation des internen `@semantic-release/npm`-Shims, dessen Versionsrange/Linkziel und das Fehlen der unerwünschten npm-Abhängigkeitskette. `scripts/release-toolchain.test.mjs` prüft Manifest- und Lockfile-Invarianten. Beide Staging-Workflows führen `npm test` und den Installationsverifier im Job `release toolchain` aus.

Die Zielstände laut Anforderung sind: `conventional-changelog-conventionalcommits` 10.4.3 (#250), `@semantic-release/commit-analyzer` 14.0.0 (#248), `@semantic-release/release-notes-generator` 15.0.1 (#247), `semantic-release` 26.0.3 (#251) und `@semantic-release/github` 13.0.2 (#252). Das Shim ist eine lokale `file:`-Abhängigkeit und wird durch diese PR-Liste nicht als eigenes Update ausgewiesen.

## Workflows und GitHub Actions

- `.github/workflows/pr-staging-ci.yml` und `.github/workflows/staging-ci.yml` haben jeweils einen `release toolchain`-Job mit `setup-node` v7, Node `>=26.13 <27`, `npm ci`, `npm test` und `node scripts/verify-release-toolchain-install.mjs`.
- `.github/workflows/release.yml` setzt dieselbe Node-Range in Release-/Versionsjobs und installiert per `npm ci`; das Release-Gate führt die regulären .NET-Tests aus.
- `.github/workflows/deploy-pages.yml` verwendet `actions/upload-pages-artifact` v3 (SHA-Pin `56afc609…`).
- Laut Anforderung betreffen #237 `setup-node` 7.2.0 und #246 `upload-pages-artifact` 5.0.1. Die Actions sind SHA-gepinnt; die jeweiligen Verwendungen in Workflows müssen mit dem Zielstand zusammen betrachtet werden.

## .NET-Projekte

| Projekt | Aktueller einschlägiger Stand | Ziel laut Anforderung |
|---|---|---|
| `src/Reporter.Data/Reporter.Data.csproj` | `net11.0`; EFCore Design 11.0.0 und EFCore Sqlite 11.0.0 | EFCore Design/Sqlite 11.0.1 (#242, #243) |
| `src/Reporter.Tests/Reporter.Tests.csproj` | `net11.0`; EFCore Sqlite 11.0.0, xUnit v3 4.0.3, Runner 4.0.1 | EFCore Sqlite 11.0.1 (#243), xUnit v3 4.0.4 (#239), Runner 4.0.2 (#238) |
| `src/Reporter.E2ETests/Reporter.E2ETests.csproj` | `net11.0-windows10.0.19041.0`; Microsoft.Data.Sqlite 11.0.0, xUnit v3 4.0.3, Runner 4.0.1 | SQLite 11.0.1 (#241), xUnit v3 4.0.4 (#239), Runner 4.0.2 (#238) |

## Verfügbare Regressionstests und Prüfbefehle

Die Node-Tests liegen unter `scripts/*.test.mjs`; darunter sind Tests für Release-Toolchain-Invarianten, Versionsauflösung, Release-Artefakte und Update-Manifest. Die CI-Workflows zeigen getrennte reguläre und `OsInterface`-Lanes für `Reporter.Tests`. `Reporter.E2ETests` ist über `scripts/Run-E2ETests.ps1` ausführbar und benötigt Windows/GUI-Testumgebung. Die Projektregeln nennen `Run-StaticChecks.ps1` als lokalen Format-, Security- und Static-Analysis-Check.

| Prüfumfang | Vorhandener Befehl | Fundstelle / Umfang |
|---|---|---|
| Node-Regressionstests | `npm test` | `package.json`; alle `scripts/*.test.mjs` |
| Release-Toolchain-Installation | `npm ci` gefolgt von `node scripts/verify-release-toolchain-install.mjs` | `pr-staging-ci.yml`, `staging-ci.yml` |
| .NET Unit-/Integrationstests | `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release` | Release-Gate; Staging teilt in reguläre (`--filter-not-trait "Category=OsInterface"`) und OsInterface-Lane (`--filter-trait "Category=OsInterface"`) |
| .NET E2E | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Run-E2ETests.ps1` | `scripts/Run-E2ETests.ps1`; Windows-E2E-Projekt |
| Lokale statische Prüfungen | `./scripts/Run-StaticChecks.ps1` | `AGENTS.md`; Format, Security, Static Analysis build |

Diese Inventaraufnahme hat keinen der Befehle ausgeführt; folglich sind Exit-Codes, Testzahlen, Testfehler und lokale Runtime-/SDK-Versionen für diesen Stand unbekannt. Es wurden keine Test-Reports erzeugt. Die Infrastruktur- und Umgebungsbeschreibung r1, am 2026-12-28 geprüft, wird als externe Bestandsreferenz geführt und hier nicht wiederholt.

## Ablageentscheidung

Gemäß `AGENTS.md` und dem vorhandenen Muster unter `docs/features/task/issue-226-07bffaf38ccd43af9996e4d818b9cab8-p1-http-feeds-unter-ios-sicher/` liegt diese kompakte Bestandsaufnahme direkt in `docs/features/maintenance/dependabot-2026-12-28/inventory.md`. Es werden keine Detaildateien oder Testnachweise angelegt, weil die Anforderung hier ein Infrastruktur-/Abhängigkeitsinventar betrifft und keine Testausführung beauftragt ist.

