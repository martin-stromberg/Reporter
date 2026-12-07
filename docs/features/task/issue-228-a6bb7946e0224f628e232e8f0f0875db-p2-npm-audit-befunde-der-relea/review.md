<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

## Umgesetzte Planelemente

- [x] `stubs/semantic-release-npm/package.json` (npm-Manifest) — angelegt: Name `@semantic-release/npm`, Version `14.0.0-beta.2`, Lizenz `PolyForm-Noncommercial-1.0.0`, `private: true`, eindeutige Shim-Beschreibung, ESM-Modulaufbau
- [x] `stubs/semantic-release-npm/index.js` (Node-Modul) — angelegt mit PolyForm-Slash-Lizenzheader; alle vier Fail-fast-Exporte `verifyConditions`, `prepare`, `publish`, `addChannel` vorhanden
- [x] `scripts/release-toolchain.test.mjs` (Node-Testdatei) — angelegt mit Lizenzheader; alle geplanten Testgruppen vorhanden und nach den Code-Review-Fixes verschärft:
  - Pluginlisten-Test für `release.config.js` unter beiden `RESOLVE_DRY_RUN`-Werten
  - Konsistenztest `file:`-devDependency + `$`-Override
  - Lockfile-Test jetzt layoutunabhängig an beliebiger Verschachtelungstiefe (`(^|\/)node_modules\/npm`, `inBundle`-Kette `tar`/`glob`/`minimatch` überall, Shim-Link-Prüfung an jeder Tiefe)
  - Versionsinvariante: echtes Shim-Manifest gegen Lockfile und gegen die von semantic-release deklarierte `@semantic-release/npm`-Range
  - Shim-Fail-fast-Test für alle vier Exporte
  - zusätzlich `scripts/release-toolchain-semver.mjs` als Semver-Helper mit 12 eigenen Tests (Prerelease-/Caret-Semantik)
- [x] `scripts/verify-release-toolchain-install.mjs` (Verifikationsskript) — angelegt mit Lizenzheader; prüft installiertes Shim (private/PolyForm, Versionsabgleich gegen Quellmanifest und installierte semantic-release-Range), rekursiv den gesamten `node_modules`-Baum auf npm-Kopien und nicht-geshimte `@semantic-release/npm`-Kopien sowie `npm ls --all` ohne `ELSPROBLEMS`/`invalid`
- [x] devDependency `"@semantic-release/npm": "file:stubs/semantic-release-npm"` in `package.json` (Zeile 11) — vorhanden
- [x] `overrides`-Eintrag `"@semantic-release/npm": "$@semantic-release/npm"` in `package.json` (Zeile 18) — vorhanden
- [x] `scripts.test` in `package.json` unverändert (`node --test "scripts/*.test.mjs"`) — neue Testdatei wird automatisch erfasst
- [x] `package-lock.json` neu aufgelöst — kein Eintrag `node_modules/npm` (grep-Zählung 0), keine npm-`inBundle`-Einträge; `node_modules/@semantic-release/npm` ist `link: true` mit `resolved: stubs/semantic-release-npm` (Zeilen 571–574, Eintrag Zeile 3622)
- [x] Job `release-toolchain` in `.github/workflows/pr-staging-ci.yml` (Zeilen 96–119) — `ubuntu-latest`, `needs: detect-backmerge`, Backmerge-Skip, Node `>=26.13 <27`, Schritte `npm ci` → `npm test` → `node scripts/verify-release-toolchain-install.mjs`
- [x] Job `release-toolchain` in `.github/workflows/staging-ci.yml` (Zeilen 93–116) — identisch zum PR-Job
- [x] `version.needs` in `staging-ci.yml` um `release-toolchain` erweitert (Zeile 263)
- [x] Lokaler Frischinstallationsnachweis — `verification/local-fresh-install.txt`: `npm ci` Exit 0, Verifikation Exit 0, `npm ls` sauber, Audit `found 0 vulnerabilities`
- [x] Nachweis nach Code-Review-Fixes — `verification/post-review-fixes.txt`: frischer `npm ci` Exit 0, `npm test` 55/55 grün, Verifikation Exit 0, Audit 0 Befunde, Lizenzheader-Check 0 fehlende Header; zusätzlich drei dokumentierte Negative-Proben (Shim-Versionsbruch, verschachtelte npm-Kopien, Lockfile-Manipulation) mit jeweils erwartetem Test-/Verifikationsfehlschlag und byte-identischem Restore
- [x] Task-18-Lücke aus Review 1 geschlossen — `verification/static-checks.txt`: vollständiger `Run-StaticChecks.ps1`-Lauf auf dem finalen Stand mit Exit 0 (Format-Check bestanden, Lizenzheader-Check bestanden, keine verwundbaren NuGet-/npm-Pakete inkl. npm-Audit `found 0 vulnerabilities`, statische Analyse/Release-Build mit 0 Warnungen/0 Fehlern)
- [x] Dokumentation `docs/help/release-management/ablauf-technisch.md` — Shim-Abschnitt mit präziser Einordnung als Paketidentitäts-Substitution (Zeile 117), Schutzmaßnahmen (Zeile 125), Mermaid-Diagramm um `release-toolchain`-Kante vor `version` ergänzt; keine veralteten `25.x`/`25.0.9`-Reste in `docs/help/release-management/`
- [x] Dokumentation `docs/help/release-management/troubleshooting.md` — Fallback-Ausnahmespezifikation mit `.github/security-scan-exceptions.json`-Format, Owner `@martin-stromberg`, `expires` spätestens `2027-01-01` (Zeile 176), Troubleshooting-Eintrag „fail-fast shim“
- [x] Dokumentation `docs/help/release-management/business-rules.md` — Regel „Paketidentitäts-Substitution der verwundbaren npm-Kette“ (Zeile 126 ff.) inkl. Override/`file:`-Konsistenz, Pluginlisten-Verbot, Entfernungsprüfung bei Updates
- [x] Dokumentation `docs/help/release-management/wiederkehrende-reviews.md` — Dependabot-Verifikation mit Datum (07.12.2026), begründete Nicht-Aktivierung, Prüfpunkt „npm-Toolchain-Shim bei semantic-release-Updates“ (Zeile 46 ff.) mit Prüffragen
- [x] Unverändert gelassen wie geplant: `release.config.js`, `.github/actions/security-scan/action.yml`, `security-scan.yml`, `release.yml`, `scripts/Run-StaticChecks.ps1`; kein `.github/security-scan-exceptions.json` erzeugt (Fallback nicht nötig, da 0 Befunde)

## Offene Aufgaben

- [ ] Task 23 — PR-Checks (`release-toolchain`, `static-checks` in `pr-staging-ci`) fail-fast überwachen und grün verifizieren: plangemäß Push-/PR-abhängig, keine Implementierungslücke
- [ ] Task 24 — `security-scan.yml` per `workflow_dispatch` auslösen und grün verifizieren: plangemäß Push-abhängig
- [ ] Task 25 — Post-Merge-`staging-ci`-Überwachung mit grünem `release-toolchain`- und `version`-Job inkl. dokumentiertem Dry-Run-Logauszug: plangemäß Merge-abhängig
- [ ] Task 26 — Post-Merge-Absicherung (keine Promotion/kein Issue-Abschluss vor grünem `version`-Lauf, Fehlerbehandlung bei Bedarf): prozessuale Aufgabe, erst nach Merge relevant
- [ ] Task 27 — Issue-#228-Abschlussdokumentation und finaler Commit mit `Closes #228`: plangemäß erst nach erfolgreicher Release-Verifikation

## Hinweise

- Die einzige echte Implementierungslücke aus Review 1 (Task 18, fehlender dokumentierter `Run-StaticChecks.ps1`-Lauf) ist geschlossen: `verification/static-checks.txt` belegt den vollständigen Lauf auf dem finalen Arbeitsstand mit Exit 0. Alle Implementierungsaufgaben (Tasks 1–22) sind damit vollständig umgesetzt und nachgewiesen.
- Die verbleibenden offenen Aufgaben 23–27 sind ausschließlich Push-/Merge-abhängige Prozessschritte gemäß Plan (Umsetzungsreihenfolge Schritte 9–12) und stellen keine Implementierungslücken dar. Vor dem Push liegen keine weiteren lokal ausführbaren Planelemente offen.
- Die Tasks-Datei ist auf dem aktuellen Stand (Tasks 1–22 `Erledigt` mit Testnachweis, Tasks 23–27 `Offen`); keine Aktualisierung erforderlich.
- Gegenüber Review 1 wurde der Regressionsschutz durch die Code-Review-Fixes verstärkt (verschachtelungstiefeunabhängige Scans, rekursive Installationsprüfung, Versionsinvariante, Negative-Proben-Nachweise) — über den Plan hinausgehende, aber plausibel verträgliche Härtung ohne Planabweichung.
- Der lokale Nachweis wurde unter Node 24.15.0 erstellt — plangemäß akzeptabel; der verbindliche Node-26-Nachweis erfolgt im CI-Job `release-toolchain` (Task 23).
