<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Test-Ergebnisse

## Ergebnis

**Status:** Keine Fehler

Hinweis zur Einordnung: Die Anforderung ist eine reine DevOps-/CI-/npm-Toolchain-Änderung ohne UI-Fluss. Alle vor dem Push/PR lokal durchführbaren Prüfungen sind bestanden. Die CI-/Merge-abhängigen Akzeptanzszenarien (1, 3, 4) sind ausdrücklich als **ausstehend** geführt und gelten nicht als bestanden.

## E2E-Abdeckung

Produktseitige E2E-Tests sind laut Plan (`plan.md`, Abschnitt „E2E-Tests") nicht erforderlich, weil es keinen über die Produkt-UI erreichbaren Ablauf gibt; die sichtbare Wirkung entsteht in CI-Läufen, Installationszuständen und Audit-Reports. Als technischer End-to-End-Nachweis dienen die Akzeptanzszenarien 1–5:

| Szenario | Test / Nachweis | Ergebnis |
|----------|-----------------|----------|
| 1 — Happy Path: PR-Gate mit frischer Toolchain-Installation wird grün (`release-toolchain`-Job in `pr-staging-ci.yml`, `static-checks` grün, `npm-audit.txt` mit 0 high/critical) | CI-Job in `.github/workflows/pr-staging-ci.yml` (Zeilen 96–119) | **Ausstehend (CI-abhängig)** — erfordert Push/PR; lokal nicht vorwegnehmbar. Lokale Spiegel der Job-Schritte (`npm ci`, `npm test`, `verify-release-toolchain-install.mjs`) sind einzeln bestanden (siehe reale Abnahme). |
| 2 — Lokaler sauberer Installationsnachweis | Frisches `npm ci` + `node scripts/verify-release-toolchain-install.mjs` + `npm audit --package-lock-only --audit-level=high` | **Bestanden** (siehe Abschnitt „Reale End-to-End-Abnahme") |
| 3 — Release-Verifikation per erstem Post-Merge-CI-Dry-Run (`staging-ci`-`version`-Job, Logauswertung, keine `@semantic-release/npm`-Pluginzeile) | CI-Job `version` in `.github/workflows/staging-ci.yml` | **Ausstehend (Merge-abhängig)** — kann per Plan ausdrücklich erst nach dem Merge nach `staging` erbracht werden; kein lokaler Ersatz möglich (lokales Node 24, fehlender Branch-/Tag-Kontext). |
| 4 — Wöchentlicher Scan per manuellem `workflow_dispatch` von `security-scan.yml` | GitHub-Actions-Lauf | **Ausstehend (CI-abhängig)** — erfordert Push/PR; der im Scan enthaltene Audit-Kernbefehl (`npm audit --package-lock-only --audit-level=high`) ist lokal mit Exit 0 / 0 Befunden verifiziert. |
| 5 — Regressionsschutz bei versehentlicher Reaktivierung der Kette bzw. Plugin-Aktivierung | `scripts/release-toolchain.test.mjs` + Fail-fast-Shim | **Bestanden (lokaler Testanteil)**: Negative Proben in `verification/post-review-fixes.txt` belegen, dass manipulierte Shim-Version und verschachtelte npm-/Plugin-Kopien zu Test- bzw. Verifikations-Fehlschlag (Exit 1) mit klaren Meldungen führen; der CI-erzwungene Anteil (roter `release-toolchain`-Job in einem künftigen PR) ist zwangsläufig CI-abhängig und ausstehend. |

## Reale End-to-End-Abnahme

Erforderlich, weil die Änderung CLI-/Toolchain-Abläufe und externe Dienste (npm-Registry-Auflösung, Audit-Gate) betrifft. Durchgeführt am 2026-12-07 lokal auf Windows, Node v24.15.0 / npm 11.10.0 (EBADENGINE-Warnungen unter Node 24 sind laut Plan bekannt und akzeptabel; der verbindliche Node-26-Nachweis ist CI-Bestandteil und ausstehend).

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| Frische Installation aus geleertem `node_modules` (`npm ci` Exit 0) | realer CLI-Aufruf `npm ci` nach vollständigem Entfernen von `node_modules` | Bestanden — dokumentiert in `verification/local-fresh-install.txt` (`npm-ci-exit=0`) und `verification/post-review-fixes.txt` (erneuter Frischlauf nach Review-Fixes) |
| Reale Installationsverifikation | realer CLI-Aufruf `node scripts/verify-release-toolchain-install.mjs` in dieser Session erneut ausgeführt | Bestanden — Exit 0, alle `ok:`-Zeilen: Shim installiert und auf `stubs/semantic-release-npm` auflösend, Shim-Version `14.0.0-beta.2` konsistent zu Quellmanifest und deklarierter Range `^14.0.0-beta.2`, keine npm-Kopie in keiner Verschachtelungstiefe, `npm ls --all` Exit 0 ohne `ELSPROBLEMS`/`invalid` |
| Audit-Gate | realer CLI-Aufruf `npm audit --package-lock-only --audit-level=high` in dieser Session erneut ausgeführt | Bestanden — `found 0 vulnerabilities`, Exit 0 |
| Ausgangszustand „Objekte existieren noch nicht" (kein `node_modules` auf frischem Runner) | wird durch den Frischinstallationsnachweis (geleertes `node_modules`) real abgedeckt; CI-Frischcheckout ist ausstehender CI-Anteil | Bestanden (lokaler Anteil) / CI-Anteil ausstehend |
| Regressionsschutz-Negativpfade (Wiederaufnahme-/Fehlerwege) | Negative Proben A/B laut `verification/post-review-fixes.txt`: manipulierte Shim-Version → Test- und Verifikations-Fehlschlag; verschachtelte `node_modules/semantic-release/node_modules/npm`- und `@semantic-release/npm`-Kopien → Verifikations-Exit 1 mit klaren FAIL-Meldungen; Zustand jeweils byte-identisch zurückgesetzt | Bestanden |

Zusätzlich in dieser Session ausgeführte Prüfungen:

- `npm test` (real, Node-Testrunner `node --test scripts/*.test.mjs`): **55 Tests, 17 Suites, 55 pass, 0 fail, 0 skipped** — darunter `scripts/release-toolchain.test.mjs` (Pluginlisten-, Override-/Lockfile-, Shim-Fail-fast- und Semver-Invarianten).
- Workflow-Validierung: `.github/workflows/pr-staging-ci.yml` und `.github/workflows/staging-ci.yml` per `js-yaml` geparst — beide YAML-valide; Job `release-toolchain` in beiden vorhanden (Node-Range `>=26.13 <27`, Schritte `npm ci`, `npm test`, `verify-release-toolchain-install.mjs`, Backmerge-Skip); `staging-ci.yml` Zeile 263: `version.needs` enthält `release-toolchain`.
- Lizenzheader: `node scripts/add-license-headers.mjs --check` — Exit 0, 0 fehlende Header.

## Sichtprüfung der Abnahme-Screenshots

**Status:** Nicht erforderlich

Begründung: **Nicht anwendbar** — die Änderung enthält keinen UI-Fluss und keine Änderung an .NET-MAUI-Seiten, -Controls oder -Flows; es existieren daher keine Abnahme-Screenshots. Die Sichtprüfung ist damit nicht „nicht durchführbar", sondern entfällt gegenstandslos.

## Zusammenfassung

- Gesamt: 55 (Node-Tests; davon die release-toolchain-Regressionstests als Kern dieser Änderung)
- Bestanden: 55
- Fehlgeschlagen: 0
- Übersprungen: 0

## Testabdeckung

**Abdeckung:** Nicht messbar

`node --test` wurde ohne Coverage-Lauf ausgeführt; eine prozentuale Zeilenabdeckung liegt nicht vor. Fallback-Bewertung nach Dateinamen-Konvention siehe unten.

## Fehlende Tests

Quelle: `Dateinamen-Konvention`

- Keine ungetesteten Quelldateien mit Befund. Konkret:
  - `scripts/release-toolchain-semver.mjs` ist durch die 12 `satisfiesRange`-Tests in `scripts/release-toolchain.test.mjs` abgedeckt (laut `verification/post-review-fixes.txt`).
  - `scripts/verify-release-toolchain-install.mjs` besitzt keine eigene Testdatei, ist jedoch selbst das Verifikationswerkzeug und wird real ausgeführt (Exit 0); seine Fehlererkennung ist durch die dokumentierten Negativ-Proben A/B nachgewiesen.
  - `scripts/add-license-headers.mjs` (bestehendes Hilfsskript, nicht Teil dieser Änderung) besitzt keine Testdatei; Bestandslast außerhalb dieses Scopes.

## Abdeckung durch Run-StaticChecks

`verification/static-checks.txt` liegt vor und zeigt: Format, NuGet-/npm-Security-Scan (`found 0 vulnerabilities`) und Static-Analysis-Release-Build (0 Warnungen, 0 Fehler) erfolgreich. Die Aktualität wurde geprüft und ist **ausreichend**:

- Seit dem Static-Checks-Lauf wurden ausschließlich npm-/Workflow-/Dokumentationsdateien geändert (`package.json`, `package-lock.json`, `stubs/`, `scripts/*.mjs`, `.github/workflows/*.yml`, `docs/**`) — **keine `.cs`- oder `.xaml`-Dateien** (`git diff` gegen `staging` und im Arbeitsstand: 0 Treffer). Die .NET-bezogenen Prüfungen (Format, Static Analysis, NuGet-Security) sind daher weiterhin repräsentativ.
- Der npm-relevante Teil des Security-Checks (`npm audit` gegen `package-lock.json`) wurde in dieser Session am aktuellen Stand wiederholt: Exit 0, 0 Befunde.
- Der Lizenzheader-Check wurde in dieser Session am aktuellen Stand wiederholt: Exit 0.
- Bewusst nicht Teil von `Run-StaticChecks.ps1` (plangemäß, vgl. `plan.md` Designentscheidung „Lokale Spiegelung"): `npm test` und `verify-release-toolchain-install.mjs` — beide in dieser Session separat ausgeführt und bestanden.

## Ausstehende CI-/Merge-abhängige Nachweise (nicht bestanden, nicht fehlgeschlagen)

Diese Akzeptanzszenarien können ihrer Natur nach erst nach Push/PR bzw. Merge erbracht werden und sind **nicht** als bestanden zu behandeln:

1. Akzeptanzszenario 1: grüner `release-toolchain`- und `static-checks`-Job in `pr-staging-ci.yml` inklusive `npm-audit.txt`-Artefakt.
2. Akzeptanzszenario 4: manuell ausgelöster `security-scan.yml`-Lauf (`workflow_dispatch`) grün.
3. Akzeptanzszenario 3: erster Post-Merge-`staging-ci`-`version`-Dry-Run mit Logauswertung (Node 26.13.x, `Running semantic-release version 26.x`, keine `@semantic-release/npm`-Pluginzeile, erfolgreiche Versionsermittlung) — harte Bedingung vor Promotion nach `main` und vor Issue-Abschluss.
