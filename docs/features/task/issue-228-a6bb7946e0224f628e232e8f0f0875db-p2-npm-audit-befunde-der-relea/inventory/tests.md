<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Test- und Prüf-Ausgangszustand

Dieses Detaildokument protokolliert die vor der Umsetzung ausgeführten lokalen Tests und Prüfungen. Es bewertet die Ergebnisse nicht als Freigabe, sondern als Baseline für Issue #228.

## Umgebung

Nachweis: [test-results/environment.txt](test-results/environment.txt).

- Commit/HEAD: `41201433d39bdef468e1418b6465ef4013c86b25`
- Branch: `task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea`
- OS: Windows, interaktive Desktop-Session (`UserInteractive=True`)
- .NET SDK: `11.0.100`
- Node.js: `v24.15.0`
- npm: `11.10.0`
- Git: `2.53.0.windows.2`
- PowerShell: `5.1.26100.9818`

Die Node-Version ist für die vorhandenen `node --test`-Skripttests ausreichend, aber nicht für einen echten `semantic-release@26`-Lauf (`node >=26.13` erforderlich).

## Testbestand im Repository

Statische Zählung der Testartefakte: [test-results/test-suite-counts.txt](test-results/test-suite-counts.txt), [test-results/e2e-test-counts.txt](test-results/e2e-test-counts.txt).

- Node-Testdateien:
  - `scripts/create-update-manifest.test.mjs`
  - `scripts/release-assets.test.mjs`
  - `scripts/resolve-release-version.test.mjs`
- `src/Reporter.Tests`: 778 `[Fact]`/`[Theory]`-Attribute; davon 4 `[OsInterface]`-Attribute. Theorien erzeugen mehrere Testfälle, daher ist die Laufzeitzählung höher als die Attributzahl.
- `src/Reporter.E2ETests`: 40 `[Fact]`-Attribute, davon 32 mit `Trait("Category", "E2E")` und alle 40 mit `[OsInterface]`. Die 8 nicht-E2E-getaggten Tests sind `E2EProcessGuardTests`.

## Ausgeführte Befehle und Ergebnisse

| Bereich | Befehl | Ergebnis | Nachweis |
|---------|--------|----------|----------|
| Node-Skripttests | `npm test` | Exit 0; **36/36** Tests bestanden, 12 Suites, 0 fehlgeschlagen | [test-results/npm-test.txt](test-results/npm-test.txt) |
| Reguläre .NET-Tests | `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release -- --filter-not-trait "Category=OsInterface"` | Exit 0; **824/824** bestanden | [test-results/dotnet-test-regular.txt](test-results/dotnet-test-regular.txt) |
| OsInterface-.NET-Tests | `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release --no-build -- --filter-trait "Category=OsInterface"` | Exit 0; **4/4** bestanden | [test-results/dotnet-test-os-interface.txt](test-results/dotnet-test-os-interface.txt) |
| Solution ohne E2E, mobile Targets aus | `IncludeIosTarget=false IncludeAndroidTarget=false dotnet test Reporter.sln --filter "Category!=E2E"` | Exit 0; **836/836** bestanden (`Reporter.Tests` 828, `Reporter.E2ETests` 8 ProcessGuard-Tests) | [test-results/dotnet-test-solution-no-e2e-no-mobile.txt](test-results/dotnet-test-solution-no-e2e-no-mobile.txt) |
| Solution ohne E2E, Default-Targets | `dotnet test Reporter.sln --filter "Category!=E2E"` | Exit 1 vor einer verwertbaren Testzusammenfassung; Build-/Runinfrastruktur meldet u. a. keine verfügbaren Geräte bzw. Geräteauswahl für mobile Targets | [test-results/dotnet-test-solution-no-e2e.txt](test-results/dotnet-test-solution-no-e2e.txt) |
| Lokaler Security-Check | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-StaticChecks.ps1 -Check Security` | Exit 1; reproduziert den npm-Audit-Befund (`16 vulnerabilities (14 moderate, 2 high)`) | [test-results/static-check-security.txt](test-results/static-check-security.txt) |
| Lokaler Format-Check | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-StaticChecks.ps1 -Check Format` | Exit 0; Format-Check bestanden (inklusive vorherigem Restore) | [test-results/static-check-format.txt](test-results/static-check-format.txt) |
| Lizenzheader-Check | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-StaticChecks.ps1 -Check LicenseHeaders -SkipRestore` | Exit 0; 0 Dateien ohne Lizenzheader | [test-results/static-check-license-headers.txt](test-results/static-check-license-headers.txt) |
| Statische Analyse/Build | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-StaticChecks.ps1 -Check Build -SkipRestore` | Exit 0; Release-Build mit Warnungen als Fehler erfolgreich, 0 Warnungen/0 Fehler | [test-results/static-check-build.txt](test-results/static-check-build.txt) |
| npm-Audit Gate | `npm audit --package-lock-only --audit-level=high` | Exit 1; 16 Befunde, davon 2 high | [test-results/npm-audit-high.txt](test-results/npm-audit-high.txt), [test-results/npm-audit.json](test-results/npm-audit.json) |
| npm-Audit ohne dev | `npm audit --package-lock-only --omit=dev --audit-level=high` | Exit 0; 0 Befunde — bestätigt devDependency-Charakter, ist aber nicht das geforderte Gate | [test-results/npm-audit-omit-dev.txt](test-results/npm-audit-omit-dev.txt) |
| FlaUI-E2E | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-E2ETests.ps1` | **abgebrochen**, Exit 1 durch den Abbruch; 19 Fehlschläge bereits protokolliert, keine vollständige Gesamtzusammenfassung | [test-results/dotnet-e2e.txt](test-results/dotnet-e2e.txt), [test-results/dotnet-e2e-abort-note.txt](test-results/dotnet-e2e-abort-note.txt) |

## Interpretation der Zählungen

- Die 824 regulären Tests entsprechen dem CI-Filter ohne `OsInterface`.
- Die 836 Solution-Tests ergeben sich aus 824 regulären Tests + 4 OsInterface-Tests in `Reporter.Tests` + 8 nicht-E2E-getaggten `E2EProcessGuardTests` in der E2E-Assembly.
- Der erfolgreiche Solution-Lauf wurde mit `IncludeIosTarget=false` und `IncludeAndroidTarget=false` ausgeführt. Ohne diese Umgebungsvariablen endet der lokale Lauf nicht in einem Testergebnis, sondern in der bekannten lokalen Mobile-Target-/Gerätebeschränkung. Das ist keine Produktcode-Änderung und wurde nur als Baseline-Einschränkung festgehalten.

## E2E-Teillauf und dokumentierter Abbruch

`scripts/Run-E2ETests.ps1` baut die Windows-App erfolgreich und startet die E2E-Assembly. Der Lauf begann ca. 05:47 Uhr. Weil die serielle FlaUI-Suite nach ca. 22 Minuten bereits 19 Fehlschläge mit wiederholten 20-Sekunden-UIA-Timeouts zeigte und keine Gesamtzusammenfassung absehbar war, wurde der Windows-Testprozessbaum (`dotnet.exe`, Windows-PID 32928) kontrolliert beendet. Der `finally`-Block des Skripts lief danach noch, beendete den verbliebenen `Reporter.exe`-Prozess und das Skript endete mit Exit-Code 1. Eine anschließende Prozessprüfung fand keine relevanten Restprozesse. Nachweis: [test-results/dotnet-e2e-abort-note.txt](test-results/dotnet-e2e-abort-note.txt).

Der E2E-Bericht ist daher **kein vollständiger Testlauf**. Er ist dennoch als Baseline verwertbar, weil bereits konkrete, reproduzierbare Fehlerbilder vorliegen.

### Bereits protokollierte E2E-Fehlschläge

1. `ArticleLinkTests.ExternalLinkInArticle_OpensSystemBrowser` — der Stub-Feed wurde nicht synchronisiert; erwarteter Artikel `link-feed article` fehlt in der temporären Datenbank.
2. Alle 17 E2E-getaggten `FeedDetailTests` schlugen fehl, überwiegend mit `System.TimeoutException: Element not found within 00:00:20: name 'Aktionen'` in `E2EPageHelpers.OpenFeedDetail`; einzelne Varianten warten auf einen benannten Feed wie `Stub Feed stale-feed`.
3. `SmokeTests.Search_SubscribesResult_PersistsFeed` — Timeout beim Warten auf das Element `Ja` in einem Dialog/Scope.

Die vollständigen Stacktraces stehen in [test-results/dotnet-e2e.txt](test-results/dotnet-e2e.txt). Da passende Tests nicht einzeln ausgegeben werden und der Lauf abgebrochen wurde, ist keine verlässliche Anzahl bestandener E2E-Tests ableitbar.

## Relevanz für Issue #228

- Die für die Release-Skripte direkt relevanten Node-Tests sind vollständig grün.
- Die regulären .NET-Tests und die lokal ausführbaren OsInterface-/ProcessGuard-Tests sind grün.
- Der einzige für diese Anforderung zentrale rote Pflichtcheck ist der npm-Security-Scan; Format, Lizenzheader und statische Analyse/Build sind als übrige Static-Check-Baseline grün. Ein unverändertes `Run-StaticChecks.ps1 -Check All` kann im Bestand nicht vollständig grün werden, weil der enthaltene Security-Check reproduzierbar am npm-Audit scheitert.
- Die E2E-Fehlschläge sind UI-/FlaUI-Baseline-Probleme und stehen in keinem erkennbaren Zusammenhang mit der npm-Release-Toolchain. Sie wurden nicht verändert und sind nicht Teil des fachlichen Scopes von Issue #228.
