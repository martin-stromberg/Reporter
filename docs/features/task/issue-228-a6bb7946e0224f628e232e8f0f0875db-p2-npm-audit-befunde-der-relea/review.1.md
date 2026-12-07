<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

## Umgesetzte Planelemente

- [x] `stubs/semantic-release-npm/package.json` (npm-Manifest) — angelegt: Name `@semantic-release/npm`, Version `14.0.0-beta.2`, Lizenz `PolyForm-Noncommercial-1.0.0`, `private: true`, eindeutige Shim-Beschreibung, ESM-Modulaufbau
- [x] `stubs/semantic-release-npm/index.js` (Node-Modul) — angelegt mit PolyForm-Slash-Lizenzheader; alle vier Fail-fast-Exporte `verifyConditions`, `prepare`, `publish`, `addChannel` werfen beschreibende Fehler mit Hinweis auf die Repository-Ersetzung und die Release-Management-Doku
- [x] `scripts/release-toolchain.test.mjs` (Node-Testdatei) — angelegt mit Lizenzheader; alle vier geplanten Testgruppen vorhanden:
  - Pluginlisten-Test für `release.config.js` unter `RESOLVE_DRY_RUN=false` und `=true` (kein `@semantic-release/npm`)
  - Konsistenztest `file:`-devDependency + `$`-Override in `package.json`
  - Lockfile-Test: kein `node_modules/npm`, keine npm-`inBundle`-`tar`/`glob`/`minimatch`-Einträge, Shim-Link auf `stubs/semantic-release-npm` mit Version `14.0.0-beta.2`
  - Shim-Fail-fast-Test für alle vier Exporte
- [x] `scripts/verify-release-toolchain-install.mjs` (Verifikationsskript) — angelegt mit Lizenzheader; prüft installiertes Shim (private/PolyForm, realpath auf `stubs/semantic-release-npm`), Abwesenheit von `node_modules/npm` und der gebündelten `tar`/`glob`/`minimatch`-Pfade sowie `npm ls --all` mit Exit 0 ohne `ELSPROBLEMS`/`invalid`/npm-Bundle-Kette; endet mit Exit ungleich 0 und klarer Fehlerliste bei Verletzungen
- [x] devDependency `"@semantic-release/npm": "file:stubs/semantic-release-npm"` in `package.json` — vorhanden
- [x] `overrides`-Eintrag `"@semantic-release/npm": "$@semantic-release/npm"` in `package.json` — vorhanden
- [x] `scripts.test` in `package.json` unverändert (`node --test "scripts/*.test.mjs"`) — neue Testdatei wird automatisch erfasst
- [x] `package-lock.json` neu aufgelöst — kein Eintrag `node_modules/npm`, keine npm-`inBundle`-Einträge; `node_modules/@semantic-release/npm` ist `link: true` mit `resolved: stubs/semantic-release-npm` (`package-lock.json`, Zeilen 571–574)
- [x] Job `release-toolchain` in `.github/workflows/pr-staging-ci.yml` (Zeilen 96–119) — `ubuntu-latest`, `needs: detect-backmerge`, Backmerge-Skip-`if`, gepinnter `actions/setup-node` mit `'>=26.13 <27'`, Schritte `npm ci` → `npm test` → `node scripts/verify-release-toolchain-install.mjs`
- [x] Job `release-toolchain` in `.github/workflows/staging-ci.yml` (Zeilen 93–116) — identisch zum PR-Job
- [x] `version.needs` in `staging-ci.yml` um `release-toolchain` erweitert (Zeile 263: `needs: [detect-backmerge, static-checks, build-and-test, release-toolchain]`)
- [x] Lokaler Frischinstallationsnachweis — dokumentiert in `verification/local-fresh-install.txt`: `npm ci` Exit 0, Verifikationsskript Exit 0 mit allen `ok:`-Zeilen, `npm ls --all` ohne ELSPROBLEMS/invalid, `npm audit --package-lock-only --audit-level=high` mit `found 0 vulnerabilities`, `npm test` 42/42 grün
- [x] Dokumentation `docs/help/release-management/ablauf-technisch.md` — Abschnitt „npm-Toolchain-Shim (@semantic-release/npm)“ mit präziser Einordnung als Paketidentitäts-Substitution, `release-toolchain`-Jobbeschreibung im Quality-Gates-Abschnitt, erweiterte `needs`-Kette dokumentiert; keine veralteten `25.x`/`25.0.9`-Angaben mehr in `docs/help/release-management/`
- [x] Dokumentation `docs/help/release-management/troubleshooting.md` — Fallback-Ausnahmespezifikation (`.github/security-scan-exceptions.json`-Format mit `advisory`/`package`/`owner`/`expires`/`justification`/`exposure`, Owner `@martin-stromberg`, `expires` spätestens `2027-01-01`), Troubleshooting-Eintrag „semantic-release meldet fail-fast shim“, Post-Merge-Diagnoseweg
- [x] Dokumentation `docs/help/release-management/business-rules.md` — Shim-Regel mit Paketidentitäts-Substitution, Konsistenzanforderung Override/`file:`-devDependency, Pluginlisten-Verbot, Publikationsverbot, Entfernungsprüfung bei semantic-release-Updates
- [x] Dokumentation `docs/help/release-management/wiederkehrende-reviews.md` — Dependabot-Verifikation mit Datum (07.12.2026, Alerts/Security-Fixes deaktiviert, Scope-Grenze), begründete Nicht-Aktivierung (target-branch-/`verify-pr-source.yml`-Einschränkung), wiederkehrender Prüfpunkt „npm-Toolchain-Shim bei semantic-release-Updates“ mit drei Prüffragen
- [x] Unverändert gelassen wie geplant: `release.config.js`, `.github/actions/security-scan/action.yml`, `security-scan.yml`, `release.yml`, `scripts/Run-StaticChecks.ps1`; kein `.github/security-scan-exceptions.json` erzeugt (Fallback nicht nötig, da 0 Befunde)

## Offene Aufgaben

- [ ] Task 18 — `scripts\Run-StaticChecks.ps1` mit Exit 0 ausführen und dokumentieren: keine Nachweisdokumentation im Feature-Verzeichnis vorhanden; die vorhandenen `inventory/test-results/static-check-*.txt` stammen aus der Bestandsaufnahme vor der Implementierung und belegen nicht den Lauf gegen den implementierten Stand
- [ ] Task 23 — PR-Checks (`release-toolchain`, `static-checks` in `pr-staging-ci`) fail-fast überwachen und grün verifizieren: per Plan erst nach Commit/Push/PR möglich
- [ ] Task 24 — `security-scan.yml` per `workflow_dispatch` auslösen und grün verifizieren: per Plan erst nach Push möglich
- [ ] Task 25 — Post-Merge-`staging-ci`-Überwachung mit grünem `release-toolchain`- und `version`-Job inkl. dokumentiertem Dry-Run-Logauszug: per Plan erst nach Merge möglich
- [ ] Task 26 — Post-Merge-Absicherung (keine Promotion/kein Issue-Abschluss vor grünem `version`-Lauf, Fehlerbehandlung bei Bedarf): prozessuale Aufgabe, erst nach Merge relevant
- [ ] Task 27 — Issue-#228-Abschlussdokumentation und finaler Commit mit `Closes #228`: per Plan erst nach erfolgreicher Release-Verifikation

## Hinweise

- Die Aufgaben 23–27 sind keine Implementierungslücken, sondern plangemäß Push-/Merge-abhängige Prozessschritte. Die einzige echte Lücke vor dem Commit ist Task 18: der planmäßig in der Implementierungsphase vorgesehene vollständige `Run-StaticChecks.ps1`-Lauf ist nicht dokumentiert. Da die Implementierung noch uncommittet ist, kann dieser Lauf vor dem Commit nachgeholt werden (die neuen `.mjs`/`index.js`-Dateien tragen bereits den PolyForm-Lizenzheader; `package-lock.json`-/Workflow-Änderungen betreffen den License-Header-Check erfahrungsgemäß nicht).
- Der lokale Nachweis in `verification/local-fresh-install.txt` wurde unter Node 24.15.0 erstellt (EBADENGINE erwartbar, Exit 0) — plangemäß akzeptabel, der verbindliche Node-26-Nachweis erfolgt im CI-Job.
- `docs/help/release-management/architektur.md` und `installation.md` wurden ebenfalls geändert (über die im Plan genannten vier Dateien hinaus) — keine Planabweichung im negativen Sinn, da der Plan die Versionsbereinigung in `docs/help/release-management/*` allgemein formuliert.
- Die npm-Testanzahl stieg wie erwartet von 36 auf 42 (6 neue Tests in `release-toolchain.test.mjs` über die `describe`-Blöcke verteilt).
