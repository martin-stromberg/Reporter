<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Security-Scan, CI-Gates und aktueller Laufstatus

Dieses Detaildokument beschreibt die technische Einbettung des npm-Audit-Befunds in die vorhandenen CI-/lokalen Prüfungen.

## Composite Action

`.github/actions/security-scan/action.yml` führt zwei Prüfungen aus:

1. NuGet: `dotnet list <solution> package --vulnerable --include-transitive` (Zeilen 14-22). Der Schritt schlägt fehl, wenn die Ausgabe vulnerable-package-Marker enthält.
2. npm: `npm audit --package-lock-only --audit-level=high` (Zeilen 24-31). Bei Exit-Code ungleich 0 wird `::error::Vulnerable npm dependencies detected...` ausgegeben und der Schritt mit 1 beendet.
3. Reports: `vulnerable-packages.txt` und `npm-audit.txt` werden mit `if: always()` als Artefakt hochgeladen (Zeilen 33-41).

Die Schwelle `high` bedeutet im npm-Kontext: moderate Befunde werden im Report ausgewiesen, lassen den Schritt aber nicht scheitern; high/critical erzeugen Exit-Code 1. Diese bewusste Geschäftsregel ist in `docs/help/release-management/business-rules.md:117-118` dokumentiert.

## Workflow-Consumer

Dieselbe Composite Action wird mindestens an drei Stellen verwendet:

| Workflow | Job/Schritt | Nachweis |
|----------|-------------|----------|
| `.github/workflows/staging-ci.yml` | `static-checks` / `Security scan` | Zeilen 54-92, insbesondere 84-89 |
| `.github/workflows/pr-staging-ci.yml` | `static-checks` / `Security scan` | Zeilen 57-94, insbesondere 87-91 |
| `.github/workflows/security-scan.yml` | `security-scan` / `Security scan` | Zeilen 14-38, Schedule `0 6 * * 1` plus `workflow_dispatch` |

Die lokale Spiegelung liegt in `scripts/Run-StaticChecks.ps1`: `Invoke-SecurityScan` ruft in Zeile 81 ebenfalls `npm audit --package-lock-only --audit-level=high` auf. Daher ist der CI-Befund lokal reproduzierbar.

## Aktueller blockierender CI-Status

Der Staging-Lauf `47749360945` vom 07.12.2026 ist mit `failure` abgeschlossen. Die Run-Metadaten liegen in [test-results/staging-run-47749360945.json.txt](test-results/staging-run-47749360945.json.txt); das vollständige Static-Checks-Log in [test-results/staging-run-47749360945-static-checks.log](test-results/staging-run-47749360945-static-checks.log).

Relevante Logzeilen:

- Zeile 374: vorbereitende Fehlerausgabe `Vulnerable npm dependencies detected`.
- Zeile 383: Beginn `# npm audit report`.
- Zeile 452: `tar <=8.0.1`.
- Zeile 479: `16 vulnerabilities (14 moderate, 2 high)`.
- Zeile 486: GitHub-Actions-Fehler `##[error]Vulnerable npm dependencies detected - see the uploaded report.`

Die gleiche Bedingung wurde lokal mit `scripts/Run-StaticChecks.ps1 -Check Security` reproduziert: Exit-Code 1, gleiche npm-Audit-Zusammenfassung ([test-results/static-check-security.txt](test-results/static-check-security.txt)).

## Wöchentlicher Scan auf main — wichtige Zeitkorrektur

Die zuletzt sichtbaren wöchentlichen `security-scan.yml`-Läufe auf `main` sind grün, z. B. Run `46480646471` vom 30.11.2026 ([test-results/github-workflow-runs.txt](test-results/github-workflow-runs.txt), Zeilen 126-128). Das ist **kein** Nachweis dafür, dass `main` einen anderen oder nicht verwundbaren Lockfile-Stand hätte:

- `HEAD`, `origin/staging` und `origin/main` referenzieren für `package-lock.json` denselben Git-Blob `0f98c355829484a69a388e4e94eebed138fe4192` (lokal geprüft mit `git rev-parse`).
- Der letzte grüne Wochenlauf stammt vom 30.11.2026; der blockierende Staging-Lauf lief erst am 07.12.2026 ca. 04:32 UTC.
- Der nächste planmäßige Wochenlauf war zum Untersuchungszeitpunkt noch nicht erfolgt (Schedule montags 06:00 UTC).

Der grüne Wochenlauf spiegelt daher den damaligen Advisory-/Zeitstand wider, nicht einen abweichenden Dependency-Bestand.

## Dependabot-PR-Gates im selben Scan

Dependabot-Version-Update-PRs zielen gemäß `.github/dependabot.yml` auf `staging`. Beim Öffnen/Aktualisieren eines solchen PRs läuft `pr-staging-ci.yml`; der npm-Audit-Schritt ist dort Teil des blockierenden `static-checks`-Jobs. Solange die vorhandenen High-Befunde bestehen, ist daher zu erwarten, dass auch npm-Update-PRs am selben Gate scheitern — einschließlich PRs, die möglicherweise Teile der Ursache beheben könnten. Das ist eine wichtige Bestandswechselwirkung, aber noch keine Umsetzungsentscheidung.

## Release-Pipeline-Bezug

Der Security-Scan ist nicht Teil des `release.yml`-Jobs selbst. Indirekt ist er dennoch release-relevant, weil `staging-ci.yml` den `version`-Job über `needs: [detect-backmerge, static-checks, build-and-test]` von erfolgreichen Static Checks abhängig macht (`staging-ci.yml:236-240`). Ein fehlschlagender Scan blockiert damit die Staging-Versionierung und alle nachgelagerten RC-Package-Jobs, bevor eine Promotion nach `main` überhaupt fachlich sinnvoll werden kann.

## Ausnahme-/Allowlist-Mechanismus

Eine Suche in `.github`, `scripts`, `docs/help/release-management` und `package.json` nach vorhandenen Audit-/Security-Ausnahmen, Allowlists, GHSA-Filtern oder Suppression-Mechanismen lieferte keine Treffer. Im Bestand ist daher **kein** maschinenlesbares oder reportbasiertes Ausnahmeformat vorhanden. Der Scan wertet aktuell ausschließlich den Exit-Code von `npm audit` aus; er kennt keine Advisory-spezifische Befristung, Owner-Zuordnung oder Exposure-Begründung.

## Dokumentationsstand

Die vorhandene Dokumentation beschreibt das Gate grundsätzlich korrekt:

- `docs/help/release-management/ablauf-technisch.md:26` beschreibt beide Prüfungen und die moderate/high-Regel.
- `docs/help/release-management/ablauf-technisch.md:110` beschreibt den wöchentlichen Workflow.
- `docs/help/release-management/business-rules.md:117-118` dokumentiert die bewusste vollständige Prüfung des Lockfiles trotz reiner `devDependencies`.
- `docs/help/release-management/troubleshooting.md:167` benennt npm-Audit-High-Befunde in der semantic-release-Toolchain als typische Ursache.

Veraltet ist dagegen die konkrete Versionsangabe der npm-Toolchain:

- `docs/help/release-management/installation.md:11` nennt weiterhin `semantic-release 25.0.9`.
- `docs/help/release-management/architektur.md:29` nennt die Toolchain pauschal `25.x`.

Der tatsächliche Bestand ist `semantic-release 26.0.1` (`package.json`).
