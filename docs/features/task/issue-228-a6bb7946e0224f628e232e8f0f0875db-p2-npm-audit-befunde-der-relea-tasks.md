<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Tasks: npm-Audit-Befunde der Release-Toolchain (Issue #228)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Shim-Paket | `stubs/semantic-release-npm/package.json` anlegen: Name `@semantic-release/npm`, Version `14.0.0-beta.2`, Lizenz `PolyForm-Noncommercial-1.0.0`, `private: true`, eindeutige Beschreibung als repositoryeigenes Shim | Offen | — |
| 2 | Shim-Paket | `stubs/semantic-release-npm/index.js` anlegen: Fail-fast-Exporte `verifyConditions`, `prepare`, `publish`, `addChannel` mit beschreibender Fehlermeldung und PolyForm-Lizenzheader | Offen | — |
| 3 | npm-Konfiguration | `package.json`: devDependency `"@semantic-release/npm": "file:stubs/semantic-release-npm"` hinzufügen | Offen | — |
| 4 | npm-Konfiguration | `package.json`: `overrides`-Eintrag `"@semantic-release/npm": "$@semantic-release/npm"` hinzufügen | Offen | — |
| 5 | npm-Konfiguration | `package-lock.json` per `npm install --package-lock-only` neu auflösen; erste Prüfung: Shim-Link vorhanden, kein `node_modules/npm`-Eintrag | Offen | — |
| 6 | Tests | `scripts/release-toolchain.test.mjs` mit PolyForm-Lizenzheader anlegen; Test „release.config.js enthält kein @semantic-release/npm“ für beide Pluginlisten schreiben | Offen | — |
| 7 | Tests | `scripts/release-toolchain.test.mjs`: Test „package.json und overrides sind konsistent“ schreiben | Offen | — |
| 8 | Tests | `scripts/release-toolchain.test.mjs`: Test „package-lock.json enthält keine npm-Bundle-Kette“ schreiben | Offen | — |
| 9 | Tests | `scripts/release-toolchain.test.mjs`: Test „Shim schlägt fail-fast“ für alle vier Exporte schreiben | Offen | — |
| 10 | Installationsverifikation | `scripts/verify-release-toolchain-install.mjs` mit PolyForm-Lizenzheader anlegen: reale Installation prüft Shim, fehlende `node_modules/npm`- und Bundle-Pfade sowie sauberes `npm ls --all` | Offen | — |
| 11 | CI | `.github/workflows/pr-staging-ci.yml`: Job `release-toolchain` mit Ubuntu, gepinntem `actions/setup-node`, Node `>=26.13 <27`, `npm ci`, `npm test` und Installationsverifikation ergänzen | Offen | — |
| 12 | CI | `.github/workflows/staging-ci.yml`: identischen Job `release-toolchain` ergänzen | Offen | — |
| 13 | CI | `.github/workflows/staging-ci.yml`: `version.needs` um `release-toolchain` erweitern | Offen | — |
| 14 | Lokaler Nachweis | `node_modules` vollständig entfernen und `npm ci` aus frischem Zustand mit Exit 0 ausführen | Offen | — |
| 15 | Lokaler Nachweis | Nach frischem `npm ci` `node scripts/verify-release-toolchain-install.mjs` erfolgreich ausführen und fehlende npm-/Bundle-Pfade sowie sauberes `npm ls` dokumentieren | Offen | — |
| 16 | Scan-Verifikation | Lokalen Audit verifizieren: `npm audit --package-lock-only --audit-level=high` Exit 0; bei Restbefunden Ursachenanalyse bzw. spezifiziertes Fallback-Ausnahmeformat gemäß plan.md | Offen | — |
| 17 | Tests | `npm test` vollständig grün (bestehende 36 Tests plus neue Regressionstests) | Offen | — |
| 18 | Statische Prüfungen | `scripts\Run-StaticChecks.ps1` vollständig mit Exit 0 (Format, Security, Build, LicenseHeaders); Ergebnis dokumentieren | Offen | — |
| 19 | Dokumentation | `docs/help/release-management/ablauf-technisch.md`: veraltete Versionsangaben aktualisieren, Shim-Verfahren und neue CI-Prüfung im Security-Gate-Abschnitt beschreiben | Offen | — |
| 20 | Dokumentation | `docs/help/release-management/troubleshooting.md`: Shim-Hintergrund als Paketidentitäts-Substitution, Exposure-Begründung, Post-Merge-Diagnoseweg und Fallback-Ausnahmespezifikation ergänzen | Offen | — |
| 21 | Dokumentation | `docs/help/release-management/business-rules.md`: Regel zum Shim und wiederkehrende Prüfung/Entfernung bei semantic-release-Updates ergänzen | Offen | — |
| 22 | Dokumentation | `docs/help/release-management/wiederkehrende-reviews.md`: Dependabot-Verifikationsergebnis mit Datum, Nicht-Aktivierungsentscheidung und target-branch-Einschränkung dokumentieren | Offen | — |
| 23 | Release-Verifikation | PR-Checks mit Fail-fast-Überwachung verfolgen; `release-toolchain` und `static-checks` in `pr-staging-ci` grün verifizieren; bei Fehlschlag sofort Joblog diagnostizieren | Offen | — |
| 24 | Release-Verifikation | `security-scan.yml` per `workflow_dispatch` manuell auslösen und grün verifizieren | Offen | — |
| 25 | Release-Verifikation | Nach Merge `staging-ci` aktiv fail-fast überwachen; `release-toolchain` und `version` grün verifizieren; semantic-release-Dry-Run-Logauszug (Node-/semantic-release-Version, geladene Plugins, kein `@semantic-release/npm`) im PR/Issue dokumentieren | Offen | — |
| 26 | Post-Merge-Absicherung | Vor grünem `version`-Lauf keine Promotion nach `main` und kein Issue-Abschluss; bei Fehlschlag Promotion blockieren (Draft-PR ungemergt lassen), Logdiagnose durchführen, Retry oder Fix-forward gegen `staging` einleiten; nur bei nicht zeitnah behebbarem Shim-Blocker normalen Revert-PR vorbereiten | Offen | — |
| 27 | Abschluss | Issue #228: verworfene Updatepfade, Shim-Begründung samt Paketidentitäts-Substitution, Dependabot-Ergebnis, Frischinstallations-/CI-Nachweise und Release-Verifikation zusammenfassen; finaler Commit mit `Closes #228` gemäß Staging-Workflow | Offen | — |
