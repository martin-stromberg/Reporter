<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. Die tatsächliche Laufzeit-Anwendbarkeit der `@semantic-release/npm`-Kette ist verifiziert und belastbar dokumentiert. | Der Plan nutzt den belegten Inventory-Nachweis (explizite Pluginliste ersetzt Defaults; keine `@semantic-release/npm`-Pluginzeile in Dry-Run- und Publish-CI-Logs) und sichert ihn dauerhaft ab: Node-Regressionstest gegen beide Pluginlisten unter den relevanten `RESOLVE_DRY_RUN`-Werten, Fail-fast-Shim für den versehentlichen Aktivierungsfall und erneute Logauswertung im Post-Merge-`version`-Lauf (Designentscheidungen Zeilen 33–35, Programmablauf „Release-Verifikation", Tests-Tabelle). | `scripts/release-toolchain.test.mjs` (Pluginlisten-Test), Post-Merge-Logprüfung in Akzeptanzszenario 3 mit ausdrücklicher Bedingung „keine `@semantic-release/npm`-Pluginzeile". | Abgedeckt |
| 2. Eine Behebung ist umgesetzt und begründet (Entfernen/Vermeiden, Upstream-Fix oder alternativer Aufbau). | Gewählter Weg: Vermeidung der Kette durch repositoryeigenes Fail-fast-Shim mit Root-`file:`-devDependency und `overrides`-`$`-Referenz. Die Entscheidung ist ausführlich begründet; verworfene Alternativen (Upstream nicht verfügbar, Overrides wirkungslos auf `inBundle`, direkter `file:`-Override invalid, Force-Fix untersagt, Fork/Rewrite zu invasiv) sind benannt. Die Einordnung als Paketidentitäts-Substitution ist ehrlich und sichtbar (Designentscheidungen Zeilen 32–33). | Sonde aus dem Inventory (`npm-stub-root-override-probe.txt`: `npm ls` Exit 0, kein `node_modules/npm`, Audit 0 Befunde) plus geplante Lockfile-Tests, Frischinstallationsnachweis per `verify-release-toolchain-install.mjs` lokal und CI-erzwungen im neuen `release-toolchain`-Job, Audit Exit 0 in Szenarien 1/2/4. | Abgedeckt |
| 3. Versionskonflikte und verworfene Updatepfade sind dokumentiert; kein ungeprüftes Force-Fix/Breaking-Downgrade. | Programmablauf „Dependabot- und Dokumentationsabgleich" Punkt 5 und Umsetzungsschritt 8/12: verworfene Pfade werden in `docs/help/release-management/*` und im Issue dokumentiert; Force-Fix und Downgrade sind explizit ausgeschlossen. | Dokumentationsdiff im PR; Issue-Zusammenfassung in Schritt 12. | Abgedeckt |
| 4. Falls eine temporäre Ausnahme nötig ist, ist sie befristet, sichtbar und vollständig begründet. | Hauptpfad kommt nachweislich ohne Ausnahme aus (Sonde: 0 Befunde). Der Fallback ist vollständig spezifiziert: `.github/security-scan-exceptions.json` mit `advisory`, `package`, `owner` (`@martin-stromberg`), `expires` (spätestens `2027-01-01`), `justification`, `exposure` plus Auswerteskript auf `npm audit --json`-Basis (Designentscheidung Zeile 38). Da keine Ausnahme implementiert werden soll, ist kein Implementierungstest erforderlich. | Bedingter Implementierungspfad in Programmablauf „Shim-Einbindung" Schritt 6: Bei unerwarteten Restbefunden greift der spezifizierte Fallback statt stiller Unterdrückung. | Abgedeckt |
| 5. Der npm-Audit-Scan ist wieder grün oder wertet die sichtbare Ausnahme nachvollziehbar aus. | Lokale Audit-Verifikation in Schritt 6/7, `Run-StaticChecks.ps1` mit Security-Check Exit 0, PR-Gate `static-checks`, manuell ausgelöster `security-scan.yml` per `workflow_dispatch` ohne Warten auf den Montags-Schedule (Programmablauf „Security-Gate-Verifikation", Schritt 9). | Akzeptanzszenarien 1, 2 und 4: Audit Exit 0 lokal, grünes PR-Gate mit `npm-audit.txt`-Artefakt, grüner manueller Wochenscan. | Abgedeckt |
| 6. Dependabot Security Alerts/Updates sind administrativ verifiziert und dokumentiert. | Der administrative Inventory-Befund (404/403, Scope-Einschränkung) wird datiert in `wiederkehrende-reviews.md` festgehalten; die Nicht-Aktivierung wird sachlich begründet (Security-PRs zielen plattformbedingt auf `main` und scheitern an `verify-pr-source.yml`; wöchentlicher Scan plus reguläre Versions-Updates gegen `staging` bleiben der Erkennungsweg). Damit ist auch die offene Frage 7 der Anforderung adressiert. | Dokumentationsdiff im PR; Issue-Zusammenfassung. | Abgedeckt |
| 7. Der Release-Prozess ist nach der Änderung per dokumentiertem Dry-Run oder erfolgreichem Pipeline-Lauf verifiziert. | Begründete Entscheidung für den CI-Dry-Run im ersten Post-Merge-`version`-Job (Node 26.13.x, identisches OS-/Node-Profil wie der `release-toolchain`-PR-Job); die Anforderung lässt diese Form ausdrücklich zu. Zusätzlich wird der nächste reguläre Publish-Lauf im Issue verlinkt, was das Restrisiko des Publish-Pfads transparent macht. Das Post-Merge-Erstrisiko ist ausdrücklich benannt und durch `release-toolchain` in `version.needs`, aktive Fail-fast-Überwachung, Nicht-Promotion nach `main`, Fix-forward und kontrollierten Revert-Weg abgesichert. | Akzeptanzszenario 3: Logauswertung auf Node-Version, `Running semantic-release version 26.x`, erwartete Pluginliste, erfolgreiche Versionsermittlung; Logauszug wird im PR/Issue dokumentiert; Issue-Abschluss erst nach diesem Nachweis. | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine — Status ist `Plan vollständig`.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Produkt-UI-/Nutzerfluss in der Anwendung | Keiner geplant | Nicht erforderlich mit Begründung: Die Anforderung betrifft ausschließlich die CI/CD-Release-Toolchain; es gibt keinen über die Produkt-UI erreichbaren Ablauf. Die Begründung im Plan (Abschnitt „E2E-Tests") ist nachvollziehbar; FlaUI wäre kein passender primärer Funktionsnachweis. |
| Technischer End-to-End-Nachweis des betroffenen Systemablaufs (Dependency-Auflösung → Installation → Audit-Gate → Release-Versionsermittlung) | Akzeptanzszenarien 1–4: frischer `npm ci`-Lauf plus reale Installationsverifikation im CI-`release-toolchain`-Job (PR und Staging), grünes Security-Gate inklusive `npm-audit.txt`-Artefakt, manuell ausgelöster Wochenscan, echter `staging-ci`-`version`-Dry-Run nach dem Merge mit dokumentiertem Logauszug | Abgedeckt — der vollständige Happy Path vom Push/PR bis zur sichtbaren Wirkung (grünes Gate, erfolgreiche Versionsermittlung) ist in Szenario 1 und 3 durchgängig beschrieben, inklusive Ausgangszustand (roter Staging-Lauf `47749360945`, kein `node_modules` auf dem Runner, noch nicht existierender erfolgreicher `version`-Lauf). |

## Fehlende oder unvollständige Planbestandteile

Keine — Status ist `Plan vollständig`.

Die drei Lücken des vorherigen Plan-Checks (`plan-check.1.md`) sind im aktuellen Plan geschlossen:

1. **CI-Ausführung der Node-Regressionstests:** Der frühere Widerspruch („CI-erzwungen" bei ausdrücklich unveränderten Workflows) ist aufgelöst — der Plan führt jetzt einen neuen `release-toolchain`-Job in `pr-staging-ci.yml` und `staging-ci.yml` ein (`npm ci`, `npm test`, `verify-release-toolchain-install.mjs` auf Ubuntu mit Node `>=26.13 <27`), nimmt ihn in `version.needs` auf und begründet zugleich sauber, warum `Run-StaticChecks.ps1` nicht erweitert wird.
2. **Sauberer Installationsnachweis:** Sowohl lokal (Frischinstallation nach Entfernen von `node_modules`) als auch CI-erzwungen aus frischem Checkout geplant; das Verifikationsskript prüft reale Dateisystempfade (`node_modules/npm`, gebündelte `tar`/`glob`/`minimatch`) und `npm ls --all` ohne `ELSPROBLEMS`/`invalid`.
3. **Post-Merge-Erstrisiko:** Ausdrücklich benannt und mit konkretem Wiederaufnahme-/Rollbackweg abgesichert (Logdiagnose, Promotion-Blockade, Draft-PR-Behandlung, Fix-forward, kontrollierter Revert ohne Force-Push, Issue bleibt offen).

Weitere Prüfpunkte ohne Befund:

- **Scope-Klärung:** vollständig gefüllt (Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung, Umgang mit fehlenden Objekten inklusive aller vier Fälle aus der Anforderung).
- **Scope-Ausschlüsse:** Der Abschnitt deklariert keine neuen Ausschlüsse und begründet nachvollziehbar, warum die beiden potenziellen Einschränkungen (Dependabot-Nicht-Aktivierung, CI-basierte statt lokaler Release-Verifikation) keine bestätigungspflichtigen Ausschlüsse sind — die Anforderung verlangt jeweils genau das Geplante. Es gibt keine Einschränkung gegenüber einer naheliegenden Nutzererwartung, die undeklariert bliebe; auch die moderaten Befunde werden ausdrücklich mitbehandelt statt ausgeschlossen.
- **Querschnitt:** Kein `inventory/querschnitt.md` vorhanden; der Plan benennt dies korrekt.
- **Betroffene bestehende Tests:** Vollständig benannt (keine inhaltlich betroffen; automatische Erfassung der neuen Testdatei über `scripts/*.test.mjs` begründet).
- **Negative/Edge-Tests:** Regressionsschutz-Szenario 5 (versehentliche Reaktivierung der Kette bzw. Plugin-Aktivierung) deckt den wesentlichen Negativfall auf zwei Ebenen ab (Konfigurationstest + Fail-fast-Shim).
- **Validierungen:** Keine externen Fachschnittstellen betroffen; die technischen Prüfregeln sind als Test-/Verifikationsmatrix vollständig beschrieben.

## Hinweise

- **Nachweisdisziplin bei Schritt 9/10:** Die Qualität des Plans hängt an der tatsächlich aktiven, fail-fasten Überwachung der Post-Merge-Läufe. Bei der Umsetzung ist darauf zu achten, dass der Logauszug des `version`-Jobs wirklich im Issue/PR dokumentiert wird, bevor irgendeine Promotion nach `main` gemergt wird — der Plan macht das zur harten Bedingung, die Umsetzung muss sie einhalten.
- **Workflow-dispatch-Ziel des Wochenscans:** Akzeptanzszenario 4 lässt offen, ob der manuelle `security-scan.yml`-Lauf auf dem Task-Branch oder nach dem Merge auf `staging` ausgelöst wird. Beides ist vertretbar; bei der Umsetzung sollte die Wahl kurz dokumentiert werden, damit der Nachweis eindeutig zuzuordnen ist.
- **`npm ci` im `version`-Job:** Der erste Post-Merge-`version`-Lauf installiert selbst per `npm ci` — das Shim muss also auch dort korrekt auflösen. Das ist implizit durch den vorherigen `release-toolchain`-Job mit identischem OS-/Node-Profil abgesichert, aber kein eigener Assertionspunkt; bei einem shim-spezifischen Fehlerbild im `version`-Job (statt im `release-toolchain`-Job) wäre das ein frühes Diagnosesignal.
- **Lizenzheader:** Der Plan verlangt den PolyForm-Slash-Header für die neuen `.js`/`.mjs`-Dateien korrekt; bei der Umsetzung zusätzlich prüfen, ob die Stub-`package.json` wegen des Lizenzheader-Checks ausgenommen bleibt (der Plan geht zutreffend davon aus, dass `.json` außerhalb des Checks liegt).
- **Kleine terminologische Präzision:** An einer Stelle (Programmablauf „Release-Verifikation" Punkt 2) wird der Dry-Run mit `--branches staging` beschrieben; bei der Umsetzung sollte geprüft werden, ob das der tatsächliche bestehende Kommandoaufruf im `version`-Job ist oder ob der Aufruf aus der Workflow-Datei übernommen werden muss — relevant nur für die korrekte Logerwartung, nicht für die Planvollständigkeit.
