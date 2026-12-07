<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Bestandsaufnahme — Issue #228 „npm-Audit-Befunde der Release-Toolchain"

Anforderung: [requirement.md](requirement.md) — die npm-basierte Release-Toolchain um `semantic-release@26.0.1` erzeugt im Security-Gate High-/moderate-Audit-Befunde. Vor einer Behebung ist insbesondere zu klären, ob die transitive Kette `@semantic-release/npm` → `npm` → `tar`/`glob`/`minimatch` im konkreten Release-Lauf geladen oder ausgeführt wird.

Dieses Dokument beschreibt ausschließlich den **Ist-Zustand**. Es enthält keine Planung, keine Remediationsentscheidung und keine Implementierung.

## Stand der Untersuchung

- Untersuchungszeitraum: 07.12.2026, ca. 05:37–06:22 Uhr lokaler Zeit (UTC+1)
- Branch: `task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea`
- HEAD: `41201433d39bdef468e1418b6465ef4013c86b25` — identisch mit der Review-Baseline aus `requirement.md` und zum Untersuchungsbeginn identisch mit `origin/staging`
- Working Tree: keine Änderungen an getrackten Repository-Dateien; nur untracked Feature-/Inventory-Artefakte unter `docs/features/task/issue-228-…/`
- Lokale Werkzeuge: .NET SDK `11.0.100`, Node.js `v24.15.0`, npm `11.10.0`, Git `2.53.0.windows.2`, PowerShell `5.1.26100.9818`, interaktive Windows-Desktop-Session (`UserInteractive=True`); vollständiger Nachweis: [inventory/test-results/environment.txt](inventory/test-results/environment.txt)
- Wichtige lokale Einschränkung: `semantic-release@26` verlangt Node `>=26.13`; ein echter lokaler semantic-release-Dry-Run ist mit Node 24 nicht möglich. CI-Protokolle und upstream Quellen wurden stattdessen verwendet.

## Kernergebnisse

1. **Der Audit-Befund ist lokal und in CI reproduziert.** `npm audit --package-lock-only --audit-level=high` endet mit Exit-Code 1 und `16 vulnerabilities (14 moderate, 2 high)`. High sind `npm@12.2.3` und `tar@7.5.22`; moderate Kernbefunde betreffen u. a. `glob@13.0.6` und `minimatch@10.2.5`. Derselbe Befund scheitert im aktuellen Staging-Lauf `47749360945` im `static checks`-Job.
   Details: [inventory/npm-dependency-chain.md](inventory/npm-dependency-chain.md), [inventory/ci-security-scan.md](inventory/ci-security-scan.md).

2. **Die verwundbare Kette ist transitiv, aber fest im Lockfile — und sie bestand bereits vor semantic-release 26.** `semantic-release@26.0.1` deklariert `@semantic-release/npm@14.0.0-beta.2`; dieses deklariert `npm@12.2.3`; npm bündelt `tar@7.5.22`, `glob@13.0.6` und `minimatch@10.2.5` (`inBundle`). `npm ci` installiert diese Kette in den relevanten Jobs unabhängig davon, ob sie später zur Laufzeit geladen wird. Historische Lockfile-Sonden zeigen dieselbe vulnerable Bundle-Struktur bereits bei `semantic-release@25.0.9` → `@semantic-release/npm@13.2.0` → `npm@11.21.2`; das letzte semantic-release-Update hat die Kette daher nicht erstmals eingeführt, sondern ihre konkreten Versionen gewechselt. Die Advisory-Sichtbarkeit zum jeweiligen historischen Scan-Zeitpunkt ist dabei nicht retrospektiv beweisbar, weil `npm audit` die aktuelle Advisory-Datenbank verwendet.
   Details: [inventory/npm-dependency-chain.md](inventory/npm-dependency-chain.md).

3. **Alle npm-Befunde liegen in devDependencies — aber das Gate prüft sie absichtlich.** Ein Audit mit `--omit=dev` findet 0 Befunde, wäre hier jedoch fachlich wirkungslos, weil sämtliche npm-Abhängigkeiten des Repositories Release-Toolchain-`devDependencies` sind. Diese Regel ist bereits in den Release-Management-Geschäftsregeln dokumentiert.
   Details: [inventory/npm-dependency-chain.md](inventory/npm-dependency-chain.md), [inventory/ci-security-scan.md](inventory/ci-security-scan.md).

4. **Plugin-Laufzeitnachweis: `@semantic-release/npm` wird in den verwendeten Pfaden nicht geladen.** Die explizite `plugins`-Liste in `release.config.js` ersetzt die semantic-release-Defaults. Im Staging-Dry-Run lädt semantic-release nachweislich nur den Commit-Analyzer; im echten automatischen Publish-Lauf `v0.9.0` nur Commit-Analyzer, Release-Notes-Generator und `@semantic-release/github`. In beiden CI-Logs gibt es keine `@semantic-release/npm`-Pluginzeile. Wenn das npm-Plugin geladen würde, würde es npm-Kommandos mit `preferLocal: true` ausführen; dieser Pfad ist im Bestand aber nicht erreicht.
   Details: [inventory/semantic-release-plugin-loading.md](inventory/semantic-release-plugin-loading.md).

5. **Kein einfacher Upstream-Updatepfad ist zum Untersuchungszeitpunkt erkennbar.** `semantic-release@26.0.1` ist bereits `latest`. `npm@12.2.3` ist ebenfalls aktuell und deklariert weiterhin verwundbare tar-/glob-/minimatch-Majorlinien. Einzelne upstream Fixes existieren (`tar@8.1.4`, `glob@15.0.2`, `minimatch@11.0.10`), werden aber nicht automatisch in der gebündelten npm-Kette verwendet. Eine temporäre Override-Sonde zeigt zusätzlich, dass npm-`overrides` auf diese Einzelpakete die `inBundle`-Abhängigkeiten des npm-Pakets nicht ersetzen. `npm audit fix --force` würde laut Report auf `semantic-release@21.1.2` downgraden — ein ausdrücklich untersagter Breaking-Pfad.
   Details: [inventory/npm-dependency-chain.md](inventory/npm-dependency-chain.md).

6. **Das Security-Gate blockiert aktuell die Staging-Vorstufe.** Die Composite Action wird in `staging-ci.yml`, `pr-staging-ci.yml` und `security-scan.yml` verwendet. Auf `staging` hängt der `version`-Job von `static-checks` ab; der Fehlschlag verhindert daher RC-Versionierung und nachgelagerte Package-Jobs. Der letzte grüne Wochenscan auf `main` stammt vom 30.11.2026 und ist kein Gegenbeweis: `main`, `staging` und HEAD verwenden denselben Lockfile-Blob; der Wochenscan lief vor dem aktuellen Advisory-/Fehlerstand.
   Details: [inventory/ci-security-scan.md](inventory/ci-security-scan.md), [inventory/release-pipeline.md](inventory/release-pipeline.md).

7. **Es gibt kein vorhandenes Ausnahmeformat.** Die Suche nach GHSA-/Audit-Allowlists, Suppression- oder Security-Exception-Mechanismen lieferte keine Treffer. Der Scan wertet derzeit nur den Exit-Code von `npm audit` aus; Advisory-spezifische Befristung, Owner und Exposure-Begründung sind technisch nicht vorhanden.
   Details: [inventory/ci-security-scan.md](inventory/ci-security-scan.md).

8. **Dependabot: reguläre Updates konfiguriert, Security-Alerts/Updates offenbar deaktiviert.** `.github/dependabot.yml` konfiguriert wöchentliche NuGet-/npm-/GitHub-Actions-Updates gegen `staging`. Administrative API-Prüfungen ergaben 404 für vulnerability alerts und automated security fixes sowie eine 403-Meldung „Dependabot alerts are disabled for this repository.“ Wegen Scope-Hinweisen ist das als starker, aber nicht absolut admin-garantierter Befund dokumentiert. Regulärer Dependabot-PR #209 brachte semantic-release 25.0.9 → 26.0.1 und wurde gemergt; aktuell sind keine Dependabot-PRs offen.
   Details: [inventory/dependabot-admin.md](inventory/dependabot-admin.md).

9. **Dependabot-Security-PRs hätten zusätzlich ein Branch-Gate-Problem.** Die Dokumentation benennt bereits die Plattformeinschränkung, dass Security-Update-PRs `target-branch` ignorieren und auf `main` zielen; `verify-pr-source.yml` akzeptiert aber nur PRs aus `staging`. Solche PRs würden daher am Source-Gate scheitern.
   Details: [inventory/dependabot-admin.md](inventory/dependabot-admin.md).

10. **Test-Ausgangszustand ist dokumentiert.** Node-Tests, reguläre .NET-Tests, Format-, Lizenzheader- und Static-Analysis-Build-Checks sind grün; der Security-Check ist wie erwartet rot. Die FlaUI-E2E-Basis zeigt vorhandene, von dieser DevOps-Anforderung unabhängige Fehlschläge/Timeouts; der serielle Gesamtlauf wurde nach ca. 22 Minuten kontrolliert abgebrochen und ist inklusive Abbruchnachweis in [inventory/tests.md](inventory/tests.md) dokumentiert.

## Betroffene Artefakte im Bestand

| Artefakt | Rolle | Relevanter Ist-Zustand |
|----------|-------|------------------------|
| `package.json` | npm-Manifest | Nur fünf direkte devDependencies der Release-Toolchain; `semantic-release` `26.0.1`; keine direkte `@semantic-release/npm`-/`npm`-/`tar`-Deklaration |
| `package-lock.json` | Lockfile | Enthält vollständige transitive vulnerable Kette; npm-Bundle-Abhängigkeiten mit `inBundle: true` |
| `release.config.js` | semantic-release-Konfiguration | Explizite Pluginlisten für Dry-Run und Publish; kein `@semantic-release/npm` in beiden Listen |
| `.github/actions/security-scan/action.yml` | Security-Gate | NuGet-Scan plus `npm audit --package-lock-only --audit-level=high`; kein Ausnahmeformat |
| `.github/workflows/staging-ci.yml` | Staging-/RC-Pipeline | `static-checks` blockiert `version`; `version` nutzt Node >=26.13 und `npx semantic-release --dry-run` mit `RESOLVE_DRY_RUN=true` |
| `.github/workflows/pr-staging-ci.yml` | PR-Gate | Nutzt denselben Security-Scan; Dependabot-PRs gegen `staging` sind betroffen |
| `.github/workflows/security-scan.yml` | Wöchentlicher Scan | Montags 06:00 UTC plus manuell; letzter grüner Lauf vor aktuellem Fehlerstand |
| `.github/workflows/release.yml` | Release-Pipeline | `resolve` nutzt semantic-release-Dry-Run; `publish` nutzt `npm run release` mit GitHub-Pluginpfad |
| `scripts/resolve-release-version.mjs` | Release-Auflösung | Startet `npx semantic-release --dry-run --no-ci` mit `RESOLVE_DRY_RUN=true`; durch Node-Tests abgedeckt |
| `.github/dependabot.yml` | Dependabot-Version-Updates | Wöchentlich gegen `staging`; keine Security-spezifische Repository-Einstellung in dieser Datei |
| `.github/workflows/verify-pr-source.yml` | Main-PR-Schutz | Lässt nur `staging → main` zu; relevant für Security-PRs, die plattformbedingt auf `main` zielen |
| `scripts/Run-StaticChecks.ps1` | Lokale Gate-Spiegelung | `Invoke-SecurityScan` reproduziert denselben npm-Audit-Fehler lokal |
| `docs/help/release-management/*` | Betriebsdoku | Gate-Regeln und Dependabot-Einschränkung sind grundsätzlich dokumentiert; konkrete semantic-release-Versionsangaben `25.x`/`25.0.9` sind veraltet |

## Offene Fragen der Anforderung — belegte Bestandsantworten

| Frage aus `requirement.md` | Belegter Ist-Befund |
|----------------------------|---------------------|
| 1. Lädt/initialisiert semantic-release `@semantic-release/npm` trotz expliziter Pluginliste? | Nein — in den zwei relevanten Pfaden wird das Plugin nachweislich nicht geladen. Quell- und reale CI-Logs belegen das; siehe [inventory/semantic-release-plugin-loading.md](inventory/semantic-release-plugin-loading.md). |
| 2. Welche kompatiblen Upstream-Versionen schließen die Befunde? | Kein einfacher vorhandener Updatepfad erkennbar: `semantic-release` und `npm` sind bereits latest; npm latest bündelt weiterhin betroffene tar-/glob-/minimatch-Linien. Einzelne fixed/upstream-neue Pakete existieren, aber nicht in der npm-Bundle-Kette. |
| 3. Kann die ungenutzte Abhängigkeit entfernt/vermieden werden? | Bestandsfeststellung: Sie ist keine direkte Repository-Abhängigkeit, sondern harte dependency von `semantic-release@26.0.1`; sie wird installiert, aber nicht als Plugin geladen. Temporäre Sonden zeigen: normale Overrides auf `tar`/`glob`/`minimatch` erreichen das npm-Bundle nicht; ein repositoryeigener Plugin-Ersatz kann den Graph mechanisch entfernen, war als leerer Stub aber nicht äquivalent und ist keine Remediationsentscheidung. Ob dieser oder ein alternativer Release-Aufbau geeignet ist, ist Planungsgegenstand. |
| 4. Sind auch alle 14 moderaten Befunde im Scope? | Der Report enthält alle 16; das Gate blockiert nur high/critical. Ob moderate zusätzlich behoben werden müssen, ist fachlich noch zu entscheiden; die bestehende Geschäftsregel erlaubt moderate sichtbare Befunde. |
| 5. Falls Ausnahme nötig: Owner, Datum, Format? | Kein Format und keine Owner-/Datumsstruktur im Bestand vorhanden. Diese müsste neu geschaffen werden; die Anforderung lässt sie nur als letzte Option zu. |
| 6. Sind Dependabot Security Alerts aktiv? | API-Befund spricht für deaktiviert: zweimal 404 auf den repo-Scope-Endpunkten, einmal explizite 403-Meldung „disabled“. Scope-Einschränkung dokumentiert. |
| 7. Umgang mit target-branch-Einschränkung? | Bereits dokumentierte Plattformeinschränkung: Security-PRs zielen auf `main` und scheitern an `verify-pr-source.yml`; keine Bestandslösung vorhanden. |
| 8. Reicht ein Dry-Run zur Release-Verifikation? | Noch nicht entschieden. Bestandspfade wurden identifiziert: CI-naher Dry-Run in `staging-ci`/`resolve`, echter Publish-Pfad in `release.yml`; lokaler echter Dry-Run ist wegen Node 24 vs. >=26.13 nicht möglich. |

## Detail-Dokumente und Nachweise

- [inventory/npm-dependency-chain.md](inventory/npm-dependency-chain.md) — Audit-Befunde, Dependency-Kette, Advisory-Zuordnung, Registry-/Versionsbefunde
- [inventory/semantic-release-plugin-loading.md](inventory/semantic-release-plugin-loading.md) — Plugin-Laufzeitnachweis per upstream Quelle und realen CI-Logs
- [inventory/ci-security-scan.md](inventory/ci-security-scan.md) — Security-Scan-Action, Gates, aktueller Fehlschlag, fehlendes Ausnahmeformat, Dokumentationsstand
- [inventory/release-pipeline.md](inventory/release-pipeline.md) — Staging-/Release-Pfade, Node-Pinning, Installations- und Ausführungskontext
- [inventory/dependabot-admin.md](inventory/dependabot-admin.md) — Dependabot-Konfiguration, administrative API-Ergebnisse, PR-Historie, Security-PR-Einschränkung
- [inventory/tests.md](inventory/tests.md) — Test- und Prüf-Ausgangszustand mit exakten Befehlen, Exit-Codes und E2E-Befunden
- Rohnachweise: [inventory/test-results/](inventory/test-results/)
