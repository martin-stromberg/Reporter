<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Umsetzungsplan: npm-Audit-Befunde der Release-Toolchain (Issue #228)

## Übersicht

Die transitive verwundbare Kette `semantic-release@26.0.1` → `@semantic-release/npm@14.0.0-beta.2` → `npm@12.2.3` → gebündeltes `tar`/`glob`/`minimatch` wird dadurch aus dem installierten npm-Graph entfernt, dass die ungenutzte `@semantic-release/npm`-Dependency über npm-`overrides` auf ein repositoryeigenes Fail-fast-Shim umgeleitet wird. Das ist bewusst **keine** upstream-seitige Entfernung und kein funktionskompatibler Ersatz, sondern eine sichtbar dokumentierte Paketidentitäts-Substitution; ihre Zulässigkeit ergibt sich ausschließlich aus dem belegten Nichtladen des Plugins in beiden bestehenden Release-Pfaden plus dauerhaftem CI-Regressionsschutz.

Die neuen Node-Regressionstests und ein echter Installationsnachweis werden nicht nur lokal, sondern in einem neuen `release-toolchain`-Job in `pr-staging-ci.yml` und `staging-ci.yml` ausgeführt. Der Job startet auf einem frischen GitHub-Runner ohne `node_modules`, führt `npm ci` mit derselben Node-26-Range wie die Release-Jobs aus und prüft anschließend die reale Installation. Die erste echte `semantic-release`-Ausführung im Staging-Kontext bleibt der `version`-Job nach dem Merge nach `staging`; dieses Post-Merge-Risiko wird ausdrücklich akzeptiert und durch Überwachung, Nicht-Promotion nach `main`, Fix-forward bzw. kontrolliertem Revert abgesichert.

Betroffene Bereiche: npm-Manifest/Lockfile, neues Shim-Paket, Node-Tests und Installationsverifikation, PR-/Staging-Workflows, Release-Management-Dokumentation. Keine Änderung an Produktcode, keine Datenbankmigration, kein UI.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Das npm-Dependency-/Audit-Befundbündel in `package-lock.json` (Kette `@semantic-release/npm`/`npm`/`tar`/`glob`/`minimatch`); Beobachtungseinheit ist ein Lauf von `npm audit --package-lock-only --audit-level=high` in `.github/actions/security-scan` |
| Auslösende Ereignisse | Fachlich: Zuweisung von Issue #228; technisch: PR-/Staging-CI, wöchentlicher `security-scan.yml`, Release-Dry-Runs und Publish-Pfad in `release.yml` |
| Erwartete Wirkung | `npm audit --package-lock-only --audit-level=high` endet ohne blockierenden Befund (Exit 0); `npm ci` erzeugt nachweislich eine saubere Installation ohne die npm-Bundle-Kette; die Node-Regressionstests laufen CI-erzwungen in PR- und Staging-CI; der Release-Prozess ist nach dem Merge durch den `staging-ci`-`version`-Dry-Run verifiziert; der Dependabot-Befund ist dokumentiert |
| Umgang mit fehlenden Objekten | Kompatible Upstream-Versionen: ermittelt und als **nicht geeignet** befunden (Inventory, Kernergebnis 5) — Entscheidung und Begründung werden dokumentiert statt weiter gesucht. Ausnahmeformat: wird **nicht** erzeugt, weil die Behebung nach der korrigierten Sonde ohne Ausnahme 0 Befunde erreicht; ein konkretes Fallback-Format ist dennoch verbindlich spezifiziert. Dependabot-Adminzugang: geprüft, Ergebnis „deaktiviert“ wird dokumentiert. Plugin-Initialisierungsnachweis: liegt vor und wird durch CI-Regressionstests dauerhaft abgesichert. Erfolgreicher `staging-ci`-`version`-Lauf: existiert seit dem Audit-Fehlschlag nicht mehr und wird nach dem Merge neu erzeugt; bis dahin wird weder nach `main` promotet noch das Issue geschlossen. |

### Scope-Ausschlüsse

Keine zusätzlichen Ausschlüsse. Die in `requirement.md` genannten Grenzen sind verbindliche Ausgangsconstraints und werden vollständig eingehalten: keine Produkt-/Feed-Verhaltensänderung, kein `npm audit fix --force`, kein Breaking-Downgrade auf `semantic-release@21.1.2`, keine dauerhafte oder unbegründete Scan-Ausnahme und keine ungeprüfte Annahme zur Nicht-Ausführung des npm-Plugins. Diese Constraints sind bereits Teil der Anforderung und werden hier nicht als neue, bestätigungspflichtige Einschränkungen geführt.

Die Nicht-Aktivierung von Dependabot Security Alerts ist kein Scope-Ausschluss gegenüber den Akzeptanzkriterien: Die Anforderung verlangt administrative Verifikation und Dokumentation, nicht Aktivierung. Ebenso ist die CI-basierte Release-Verifikation kein Ausschluss eines lokalen Nachweises, sondern die ausdrücklich zulässige Nachweisform für eine Toolchain, die lokal wegen Node 24 nicht vollständig ausführbar ist.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Behebung der verwundbaren Kette | **Repositoryeigenes Shim-Paket** für `@semantic-release/npm` unter `stubs/semantic-release-npm/`, eingebunden als Root-devDependency per `file:`-Protokoll plus npm-`overrides`-Eintrag `"@semantic-release/npm": "$@semantic-release/npm"`; Shim-Version exakt `14.0.0-beta.2` wie in der erfolgreichen Inventory-Sonde | Einziger bisher nachgewiesener Weg, die `inBundle`-Kette vollständig aus dem Lockfile und der Installation zu entfernen: Die korrigierte Sonde erreichte `npm ls` Exit 0, fehlendes `node_modules/npm` und Audit Exit 0 / 0 Befunde. Alternativen sind verworfen: Upstream-Fix nicht verfügbar (`semantic-release` und `npm` bereits latest, npm latest bündelt weiterhin verwundbare Major-Linien); normale `overrides` auf `tar`/`glob`/`minimatch` erreichen `inBundle`-Abhängigkeiten nicht; ein direkter `file:`-Override ohne Root-Verankerung erzeugte `ELSPROBLEMS`/`invalid`; `npm audit fix --force` ist ein untersagtes Breaking-Downgrade; `--omit=dev` prüft fachlich am Ziel vorbei; ein Fork/Patch von `semantic-release` oder ein Rewrite der Release-Automatisierung wäre deutlich invasiver und wartungsintensiver. |
| Einordnung und Transparenz des Shim | **Paketidentitäts-Substitution ausdrücklich akzeptieren und sichtbar machen** — nicht als fachlich äquivalenten Ersatz beschreiben | Die upstream Dependency-Kante `semantic-release → @semantic-release/npm` bleibt im upstream Manifest bestehen und wird nur im Repository-Graph auf ein lokales Paket umgeleitet. Die Wiederverwendung von Paketname und Version ist ungewöhnlich und invasiv, aber erforderlich, damit npm die transitive Range `^14.0.0-beta.2` konsistent auflöst. Die Sichtbarkeit wird durch den `file:`-Eintrag in `package.json`, den Lockfile-Eintrag mit `resolved: stubs/semantic-release-npm`, eine eindeutige Paketbeschreibung, Tests und Doku sichergestellt. Die Entscheidung bleibt vertretbar, weil das Plugin belegt nicht geladen wird, die Shim-Funktionen bei versehentlicher Nutzung laut scheitern und bei jedem semantic-release-Update erneut geprüft wird, ob das Shim entfallen kann. |
| Semantik des Shim-Pakets | **Fail-fast-Shim** mit den Plugin-Einstiegspunkten `verifyConditions`, `prepare`, `publish`, `addChannel`; jeder Export wirft beim Aufruf sofort einen beschreibenden Fehler | Ein leerer Stub würde bei versehentlicher Plugin-Aktivierung still oder mit kryptischem „not a function“ versagen. Der Fail-fast-Shim macht eine künftige Konfigurationsabweichung als klaren CI-Fehler sichtbar und erfüllt damit die Inventory-Anforderung an eine beherrschte Umsetzung. |
| Schutz gegen versehentliche Plugin-Aktivierung | **CI-erzwungene Node-Regressionstests** gegen `release.config.js`, `package.json` und `package-lock.json` | Der Inventory-Nachweis belegt den Ist-Zustand, aber keine zukünftige Konfiguration. Die Tests stellen sicher, dass keine Pluginliste `@semantic-release/npm` enthält, die Override-/`file:`-Konfiguration konsistent bleibt und die npm-Bundle-Kette nicht unbemerkt in das Lockfile zurückkehrt. |
| CI-Ausführung der Node-Tests und des Installationsnachweises | **Neuer `release-toolchain`-Job in `pr-staging-ci.yml` und `staging-ci.yml`** auf `ubuntu-latest` mit dem repositoryweit gepinnten `actions/setup-node` und derselben Range `>=26.13 <27` wie die Release-Jobs; Schritte: `npm ci`, `npm test`, `node scripts/verify-release-toolchain-install.mjs`; in `staging-ci.yml` wird der Job zusätzlich in die `needs`-Kette des `version`-Jobs aufgenommen | Jeder GitHub-gehostete Job startet mit einem frischen Checkout ohne `node_modules`; `npm ci` ist damit ein echter Frischinstallationsnachweis bereits im PR, nicht erst nach dem Merge. Ubuntu und Node 26 entsprechen dem `version`-/Publish-Ausführungskontext. Die Aufnahme in `needs` verhindert, dass der erste staging-seitige semantic-release-Lauf startet, wenn die Toolchain-Regression oder Installationsverifikation bereits fehlschlägt. |
| Lokale Spiegelung | **Explizite npm-Kommandos statt Erweiterung von `scripts/Run-StaticChecks.ps1`** | `Run-StaticChecks.ps1` spiegelt den bisherigen CI-Job `static-checks`; die neuen Prüfungen bilden einen eigenen CI-Job `release-toolchain`. Sie werden lokal unmittelbar mit `npm test`, frischem `npm ci` und `node scripts/verify-release-toolchain-install.mjs` nachgewiesen. Dadurch bleibt die lokale Static-Check-Spiegelung verständlich und es entsteht kein falscher Eindruck, die npm-Toolchain-Prüfung sei Teil des .NET-Static-Checks. |
| Ausnahme-/Allowlist-Mechanismus | **Nicht implementieren** — nur als vollständig spezifizierter Fallback dokumentiert | Die Shim-Lösung erreicht nachweislich 0 Audit-Befunde; eine Ausnahme ist laut Anforderung nur die letzte Option. Falls die Verifikation wider Erwarten high/critical-Befunde zeigt, die nicht kurzfristig behoben werden können, wird eine JSON-Datei `.github/security-scan-exceptions.json` mit Einträgen `{ advisory, package, owner, expires, justification, exposure }` und ein Auswerteskript ergänzt, das `npm audit --json` advisory-spezifisch filtert. Fallback-Owner ist der Repository-Maintainer `@martin-stromberg`; als Ablaufdatum gilt spätestens `2027-01-01` (nächstes monatliches Architektur-/Sicherheitsreview), früher wenn upstream ein Fix verfügbar wird. |
| Release-Verifikation | **CI-Dry-Run im ersten erfolgreichen `staging-ci`-`version`-Job nach dem Merge**, kein künstlich erzwungener echter Publish auf `main` | Die Änderung betrifft den installierten Dependency-Graph; die geladenen Plugins bleiben unverändert. Ein PR-interner semantic-release-Lauf ist kein verlässlicher Ersatz, weil PR-Checkouts detached sind und der bestehende Branch-/Tag-Kontext der Staging-Versionsermittlung fehlt. Der erste echte `version`-Lauf ist daher bewusst der Post-Merge-Nachweis. Das verbleibende Risiko ist klein, weil Installation und Tests vorher mit identischem OS-/Node-Profil laufen, aber es wird ausdrücklich als Risiko mit Wiederaufnahme-/Rollbackweg geführt. |
| Umgang mit moderaten Befunden | **Alle moderaten Befunde der betrachteten Kette werden mitbehandelt** | Die 14 moderaten Kernbefunde hängen im aktuellen Report an derselben `@semantic-release/npm`/`npm`-Bundle-Kette. Die Shim-Lösung entfernt diese Kette vollständig; die korrigierte Sonde erreichte daher nicht nur keinen High-Befund, sondern insgesamt `found 0 vulnerabilities`. Es gibt damit keinen ausgeschlossenen Moderate-Teilumfang. Sollten nach der Neuauflösung unerwartet moderate Restbefunde aus einer anderen Kette auftreten, bleiben sie gate-konform sichtbar und werden dokumentiert statt pauschal unterdrückt. |

## Programmabläufe

### Shim-Einbindung und Lockfile-Bereinigung

1. `stubs/semantic-release-npm/package.json` wird mit Name `@semantic-release/npm`, Version `14.0.0-beta.2`, Lizenz `PolyForm-Noncommercial-1.0.0`, `private: true` gegen versehentliche Publikation, einer eindeutigen Shim-Beschreibung und ESM-Modulaufbau angelegt.
2. `stubs/semantic-release-npm/index.js` exportiert `verifyConditions`, `prepare`, `publish` und `addChannel`; jede Funktion wirft beim Aufruf einen Fehler mit klarem Hinweis auf die absichtliche Repository-Ersetzung und die Release-Management-Dokumentation.
3. Root-`package.json` erhält die devDependency `"@semantic-release/npm": "file:stubs/semantic-release-npm"` und den `overrides`-Eintrag `"@semantic-release/npm": "$@semantic-release/npm"`.
4. `package-lock.json` wird per `npm install --package-lock-only` neu aufgelöst.
5. Erste lokale Prüfung: `npm ls` endet mit Exit 0; das Lockfile enthält kein `node_modules/npm` und keine npm-`inBundle`-Einträge für `tar`/`glob`/`minimatch`; `@semantic-release/npm` ist als Link auf `stubs/semantic-release-npm` aufgelöst.
6. `npm audit --package-lock-only --audit-level=high` muss Exit 0 liefern. Zeigt der Lauf entgegen der Sonde Restbefunde, wird die Ursache im JSON-Report bestimmt; bei Auflösungsabweichung wird die Konfiguration korrigiert, bei anderweitig nicht behebbaren high/critical-Befunden greift der spezifizierte Ausnahme-Fallback statt stiller Unterdrückung.

Beteiligte Artefakte: `package.json`, `package-lock.json`, `stubs/semantic-release-npm/package.json`, `stubs/semantic-release-npm/index.js`

### Node-Regressionstests und reale Installationsverifikation

1. `scripts/release-toolchain.test.mjs` prüft repositoryseitige Invarianten: keine Pluginliste enthält `@semantic-release/npm`; `package.json` enthält Override und `file:`-devDependency konsistent; das Lockfile enthält keine npm-Bundle-Kette; das Shim exportiert genau die erwarteten Fail-fast-Funktionen.
2. `scripts/verify-release-toolchain-install.mjs` prüft nach einem realen `npm ci` den installierten Zustand: `node_modules/@semantic-release/npm` ist das repositoryeigene Shim; `node_modules/npm` fehlt; `node_modules/npm/node_modules/tar`, `.../glob` und `.../minimatch` fehlen; `npm ls --all` endet ohne `ELSPROBLEMS`/`invalid`; die Ausgabe enthält keine npm-Bundle-Kette.
3. `npm test` führt die vorhandenen und neuen Node-Tests aus.
4. Der Verifikationslauf ist bewusst vom Lockfile-Audit getrennt: Der Audit prüft den deklarierten Graphen, die Verifikation prüft die tatsächlich installierten Dateien und Links.

Beteiligte Artefakte: `scripts/release-toolchain.test.mjs`, `scripts/verify-release-toolchain-install.mjs`, `package.json`, `package-lock.json`, `node_modules` als flüchtiger Prüfgegenstand

### CI-Einbindung der Release-Toolchain-Prüfung

1. In `pr-staging-ci.yml` wird ein neuer Job `release-toolchain` ergänzt. Er hängt wie die übrigen Prüfjobs an `detect-backmerge` und wird bei reinen Backmerges übersprungen.
2. In `staging-ci.yml` wird derselbe Job ergänzt; zusätzlich wird `version.needs` um `release-toolchain` erweitert.
3. Beide Jobs verwenden `ubuntu-latest`, den repositoryweit gepinnten `actions/setup-node` mit `>=26.13 <27` und starten ohne vorhandenes `node_modules`.
4. Die Schritte sind `npm ci`, `npm test` und `node scripts/verify-release-toolchain-install.mjs`. Ein Fehler in einem Schritt beendet den Job und macht den PR bzw. den Staging-Lauf rot.
5. `static-checks` und die Security-Scan-Composite bleiben unverändert; der Audit-Scan bleibt ein eigenständiges Gate.

Beteiligte Artefakte: `.github/workflows/pr-staging-ci.yml`, `.github/workflows/staging-ci.yml`

### Lokaler Frischinstallationsnachweis

1. Vor dem Commit wird das vorhandene, generierte `node_modules` vollständig entfernt.
2. `npm ci` wird aus diesem frischen Zustand ausgeführt und muss Exit 0 liefern. EBADENGINE-Warnungen unter lokalem Node 24 sind bekannt und akzeptabel, solange der Installations-Exit 0 bleibt; der verbindliche Node-26-Nachweis erfolgt zusätzlich in CI.
3. `node scripts/verify-release-toolchain-install.mjs` muss die oben genannten Dateisystem- und `npm ls`-Bedingungen bestätigen.
4. `npm audit --package-lock-only --audit-level=high` muss Exit 0 liefern.
5. Die wesentlichen Ausgaben (Installations-Exit, fehlende npm-Pfade, `npm ls`-Status, Audit-Zusammenfassung) werden in `test-results.md` oder einem Feature-Nachweis dokumentiert.

Beteiligte Artefakte: lokale Arbeitskopie, `scripts/verify-release-toolchain-install.mjs`, `test-results.md` bzw. Feature-Nachweise

### Security-Gate-Verifikation

1. `scripts/Run-StaticChecks.ps1` wird vollständig lokal ausgeführt; der enthaltene Security-Check muss mit Exit 0 enden.
2. Nach Push/PR werden `release-toolchain` und `static-checks` in `pr-staging-ci.yml` grün.
3. Nach Merge nach `staging` werden `release-toolchain`, `static-checks` und der nachgelagerte `version`-Job in `staging-ci.yml` grün.
4. Der wöchentliche `security-scan.yml` wird per `workflow_dispatch` manuell ausgelöst und muss grün werden; es wird nicht auf den Montags-Schedule gewartet.

Beteiligte Artefakte: `.github/actions/security-scan/action.yml` (unverändert), `scripts/Run-StaticChecks.ps1` (unverändert), CI-Läufe

### Release-Verifikation und Post-Merge-Fehlerbehandlung

1. Nach dem Merge nach `staging` wird der erste `staging-ci`-Lauf aktiv überwacht statt blind abgewartet.
2. Der `version`-Job muss mit Node 26.13.x `npm ci` und `npx semantic-release --dry-run --no-ci --branches staging` erfolgreich ausführen.
3. Das Log wird auf `Running semantic-release version 26.x`, geladene Pluginzeilen und erfolgreiche Versionsermittlung ausgewertet. Es darf keine Plugin-Lade- oder Schrittzeile für `@semantic-release/npm` geben.
4. Der Logauszug wird im PR/Issue dokumentiert. Erst danach gilt die Release-Verifikation als erbracht; eine Promotion nach `main` und der Issue-Abschluss warten auf diesen Nachweis.
5. Scheitert der `version`-Job, gilt folgender Wiederaufnahmeweg: sofort `gh run view --job <id> --log-failed` auswerten; keine Promotion nach `main`; den automatisch erzeugten `staging → main`-Draft-PR als Draft ungemergt lassen; Fix-forward auf demselben Task-Branch oder einem Folgebranch gegen `staging` erstellen; nach dem Push wird automatisch ein neuer `staging-ci`-Lauf ausgelöst.
6. Bei einem transienten Infrastrukturfehler kann der fehlgeschlagene Job erneut ausgelöst werden. Bei einem shim-/override-bezogenen Fehler ist Fix-forward der Normalweg.
7. Nur wenn der Fehler nicht zeitnah korrigierbar ist und die Änderung andere Arbeiten auf `staging` blockiert, wird der Merge-Commit auf einem Revert-Branch per normalem `git revert` zurückgenommen und dieser Revert als PR gegen `staging` gemergt. Kein Force-Push auf `staging`. Dieser Revert ist nur ein kontrollierter Rückkehrweg zur Diagnosebasis, keine Lösung des ursprünglichen Audit-Problems; Issue #228 bleibt in diesem Fall offen.
8. Ein echter Publish auf `main` ist vom Post-Merge-Fehler nicht betroffen, solange die Promotion nicht erfolgt. Beim nächsten regulären Release wird der Publish-Lauf zusätzlich im Issue verlinkt.

Beteiligte Artefakte: `.github/workflows/staging-ci.yml`, `staging-to-main-promotion.yml` (unverändert), CI-Laufprotokolle, PR/Issue-Kommentare

### Dependabot- und Dokumentationsabgleich

1. Der administrative Dependabot-Befund aus dem Inventory (Alerts/Security-Fixes deaktiviert, Scope-Einschränkung) wird mit Datum in `docs/help/release-management/wiederkehrende-reviews.md` festgehalten.
2. Die Entscheidung, Security Alerts nicht zu aktivieren, wird begründet: Security-Update-PRs zielen plattformbedingt auf `main` und würden am `verify-pr-source.yml`-Gate scheitern; der wöchentliche Scan plus reguläre Dependabot-Version-Updates gegen `staging` bleiben der gewählte Erkennungsweg.
3. Die veralteten Versionsangaben (`25.x`/`25.0.9`) in `docs/help/release-management/*` werden auf den aktuellen Stand gebracht.
4. Das Shim-Verfahren wird präzise als Paketidentitäts-Substitution beschrieben: keine upstream Entfernung, kein funktionskompatibles Plugin, Zulässigkeit nur wegen des belegten Nichtladens plus CI-Regressionsschutz und Fail-fast-Verhalten.
5. Verworfene Updatepfade (Upstream nicht verfügbar, Overrides wirkungslos auf `inBundle`, direkter `file:`-Override invalid, Force-Fix untersagt, Fork/Rewrite zu invasiv) und die Fallback-Ausnahmespezifikation werden dokumentiert.
6. Bei jedem semantic-release-Update wird als wiederkehrender Prüfpunkt festgelegt: prüfen, ob upstream die npm-Abhängigkeit entfernt oder entschärft hat; falls ja, Shim und Override entfernen.

Beteiligte Artefakte: `docs/help/release-management/ablauf-technisch.md`, `docs/help/release-management/business-rules.md`, `docs/help/release-management/troubleshooting.md`, `docs/help/release-management/wiederkehrende-reviews.md`

## Neue Klassen

Keine .NET-Klassen. Neue Dateien/Module:

| Datei/Modul | Typ | Zweck |
|-------------|-----|-------|
| `stubs/semantic-release-npm/package.json` | npm-Manifest | Deklariert das repositoryeigene Shim-Paket unter dem Namen `@semantic-release/npm` in Version `14.0.0-beta.2` mit Lizenz `PolyForm-Noncommercial-1.0.0` und `private: true` und macht die Substitution in der Beschreibung erkennbar |
| `stubs/semantic-release-npm/index.js` | Node-Modul | Fail-fast-Exporte der Plugin-Einstiegspunkte `verifyConditions`, `prepare`, `publish`, `addChannel` |
| `scripts/release-toolchain.test.mjs` | Node-Testdatei | Regressionstests für Pluginlisten, Override-/`file:`-Konsistenz, Lockfile-Bereinigung und Shim-Fail-fast-Verhalten |
| `scripts/verify-release-toolchain-install.mjs` | Node-Verifikationsskript | Prüft nach `npm ci` den real installierten Graphen und die Abwesenheit der npm-Bundle-Pfade; wird lokal und CI-erzwungen ausgeführt |

## Änderungen an bestehenden Klassen

### `package.json` (npm-Manifest)

- **Neue devDependency:** `"@semantic-release/npm": "file:stubs/semantic-release-npm"` — verankert das Shim als Root-Abhängigkeit, damit der `$`-Override konsistent greifen kann
- **Neuer `overrides`-Eintrag:** `"@semantic-release/npm": "$@semantic-release/npm"` — leitet die transitive semantic-release-Dependency auf das Root-Shim um
- **Unverändert:** `scripts.test` bleibt `node --test "scripts/*.test.mjs"`; die neue Testdatei wird dadurch automatisch erfasst

### `package-lock.json` (Lockfile)

- Wird vollständig neu aufgelöst: Entfernung von `node_modules/npm` und der `inBundle`-Einträge für `tar`/`glob`/`minimatch`; `@semantic-release/npm` zeigt als Link auf `stubs/semantic-release-npm`

### `.github/workflows/pr-staging-ci.yml` (Workflow)

- **Neuer Job `release-toolchain`:** frische Ubuntu-Umgebung, Node `>=26.13 <27`, `npm ci`, `npm test`, `node scripts/verify-release-toolchain-install.mjs`; Backmerge-Skip-Verhalten wie die übrigen Prüfjobs

### `.github/workflows/staging-ci.yml` (Workflow)

- **Neuer Job `release-toolchain`:** identisch zum PR-Job
- **Geänderte `version.needs`:** zusätzlich `release-toolchain`, damit der erste semantic-release-Dry-Run erst nach erfolgreicher Toolchain-Prüfung startet

### `docs/help/release-management/*` (Dokumentation)

- Aktualisierung veralteter Versionsangaben; Ergänzung um Shim-Verfahren und dessen präzise Einordnung, Exposure-Begründung, CI-/Installationsnachweise, verworfene Pfade, Dependabot-Verifikationsergebnis, Fallback-Ausnahmespezifikation und wiederkehrenden Shim-Prüfpunkt

Keine Änderungen an: `release.config.js` (Pluginlisten sind bereits korrekt und werden testüberwacht), `.github/actions/security-scan/action.yml`, `.github/workflows/security-scan.yml`, `.github/workflows/release.yml`, den Release-Skripten, `scripts/Run-StaticChecks.ps1`.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine fachlichen Eingabevalidierungen (kein Benutzerfluss, keine externe Fachschnittstelle). Die technischen Prüfregeln werden als Tests bzw. Verifikationsschritte umgesetzt:

| Objekt | Regel | Fehlerfall |
|--------|-------|------------|
| `release.config.js` | Keine Pluginliste darf `@semantic-release/npm` enthalten | Node-Test schlägt im `release-toolchain`-Job fehl |
| `package.json` | `overrides`-Eintrag und `file:`-devDependency müssen vorhanden und konsistent sein | Node-Test schlägt fehl |
| `package-lock.json` | Kein Eintrag `node_modules/npm`, keine `inBundle`-`tar`/`glob`/`minimatch` unter npm; Shim-Link muss auf `stubs/semantic-release-npm` zeigen | Node-Test schlägt fehl |
| Reale Installation nach `npm ci` | `node_modules/npm` und die gebündelten Pfade `tar`/`glob`/`minimatch` müssen fehlen; `npm ls --all` ohne `ELSPROBLEMS`/`invalid` | `verify-release-toolchain-install.mjs` endet mit Exit ungleich 0 |
| Shim-Exporte | Alle vier Plugin-Einstiegspunkte existieren und werfen beim Aufruf einen verständlichen Fehler | Node-Test schlägt fehl; bei späterer versehentlicher Aktivierung schlägt der Release-Lauf mit klarer Meldung fehl |

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `package.json` → `devDependencies["@semantic-release/npm"]` | npm-Manifest | `file:stubs/semantic-release-npm` | Root-Verankerung des Shim |
| `package.json` → `overrides["@semantic-release/npm"]` | npm-Manifest | `$@semantic-release/npm` | Ersetzung der transitiven Dependency im aufgelösten Graph |
| `pr-staging-ci.yml`/`staging-ci.yml` → Job `release-toolchain` | CI-Konfiguration | aktiviert außer bei reinen Backmerges | CI-erzwungene Node-Tests und Frischinstallationsverifikation vor bzw. beim Staging-Lauf |
| `staging-ci.yml` → `version.needs` | CI-Konfiguration | enthält zusätzlich `release-toolchain` | Verhindert den ersten semantic-release-Lauf bei bereits rotem Toolchain-Gate |

## Seiteneffekte und Risiken

- **Paketidentitäts-Substitution:** Das Shim verwendet denselben Paketnamen und dieselbe Version wie das upstream Paket. Das ist ungewöhnlich und darf nicht als upstream Entfernung oder funktionale Äquivalenz missverstanden werden. Mitigation: sichtbarer `file:`-Eintrag, Lockfile-`resolved`-Pfad, `private: true` gegen versehentliche Publikation, eindeutige Paketbeschreibung, Tests, Doku und wiederkehrender Prüfpunkt.
- **Künftige semantic-release-Updates:** Dependabot-Bumps können die deklarierte Range für `@semantic-release/npm` ändern oder upstream die Abhängigkeit entfernen/entschärfen. Der `$`-Override ist namensbasiert; dennoch muss jedes semantic-release-Update prüfen, ob das Shim noch nötig ist bzw. entfernt werden kann. Dieser Prüfschritt wird in `wiederkehrende-reviews.md` dokumentiert.
- **Versehentliche Plugin-Aktivierung:** Wird durch Konfigurationstest und Fail-fast-Shim doppelt abgesichert. Restrisiko: ein zukünftiger semantic-release-Mechanismus lädt Plugins anders als die derzeit upstream belegte Ersetzungssemantik. Dies wird bei jedem semantic-release-Update erneut geprüft.
- **Post-Merge-Erstverifikation:** Trotz PR-seitigem Frischinstallations- und Testnachweis läuft `semantic-release` im echten Staging-Kontext erstmals nach dem Merge. Mitigation: identisches OS-/Node-Profil im `release-toolchain`-Job, `release-toolchain` in `version.needs`, aktive Überwachung, keine Promotion nach `main` und kein Issue-Abschluss vor grünem `version`-Job, dokumentierter Fix-forward-/Revert-Weg.
- **Rollback-Nutzen begrenzt:** Ein Revert stellt den vorherigen, bereits audit-roten Lockfile-Zustand wieder her. Er ist daher nur ein kontrollierter Rückzugsweg zur Diagnose bzw. zur Entblockung von shim-spezifischen Nebenwirkungen, keine Remediation. Fix-forward ist der primäre Weg.
- **Lokale Node-Version 24:** Lokale `npm ci`-/Test-Nachweise können EBADENGINE-Warnungen zeigen und ersetzen keinen semantic-release-Lauf. Die verbindliche Release-Ausführungsumgebung bleibt CI mit Node 26.13.x; der neue CI-Job nutzt dieselbe Range.
- **`npm ci`-Reproduzierbarkeit:** Das `file:`-Protokoll erfordert, dass `stubs/semantic-release-npm` eingecheckt ist. Der CI-Job prüft genau dies aus einem frischen Checkout; fehlende Shim-Dateien würden sofort sichtbar.
- **Dependabot-npm-PRs:** Können das Lockfile verändern. Der CI-erzwungene Regressionstest verhindert, dass ein solcher PR die verwundbare Kette unbemerkt reaktiviert; ein Fehlschlag ist dann das gewünschte sichtbare Verhalten.
- **Lizenzprüfung:** Das Shim ist repositoryeigen, kein Drittanbieter-Paket; keine neue externe Lizenz und kein Copyleft-Risiko absehbar. `index.js` benötigt den Slash-Lizenzheader; `.json`-Dateien liegen außerhalb des Lizenzheader-Checks. Die finale `/license-check`-Prüfung erfolgt nach der Implementierung.
- **E2E-Baseline:** Die im Inventory dokumentierten FlaUI-E2E-Fehlschläge sind fachlich unabhängig und bleiben außerhalb dieses DevOps-Scopes.

Keine `inventory/querschnitt.md` vorhanden — keine Querschnittsliste erforderlich.

## Umsetzungsreihenfolge

1. **Shim-Paket anlegen**
   - Voraussetzungen: Keine (nur vorhandenes Repo)
   - Beschreibung: `stubs/semantic-release-npm/package.json` mit Name `@semantic-release/npm`, Version `14.0.0-beta.2`, Lizenz `PolyForm-Noncommercial-1.0.0`, `private: true` und eindeutiger Shim-Beschreibung erstellen; `stubs/semantic-release-npm/index.js` mit vier Fail-fast-Exporten erstellen; `index.js` mit PolyForm-Slash-Lizenzheader versehen. Die Versionswahl ist durch `inventory/test-results/npm-stub-root-override-probe.txt` bereits verifiziert und keine offene Frage.

2. **Root-Manifest und Lockfile umstellen**
   - Voraussetzungen: Schritt 1
   - Beschreibung: `package.json` um devDependency und `overrides` erweitern; `npm install --package-lock-only` ausführen; erste Lockfile-Prüfung auf Shim-Link und Abwesenheit von `node_modules/npm`.

3. **Node-Regressionstests schreiben**
   - Voraussetzungen: Schritt 2; vorhandene Testinfrastruktur `node --test` und Muster in `scripts/*.test.mjs`
   - Beschreibung: `scripts/release-toolchain.test.mjs` mit PolyForm-Lizenzheader und den unter „Tests“ genannten Prüfungen erstellen; `npm test` lokal grün ausführen.

4. **Installationsverifikationsskript schreiben**
   - Voraussetzungen: Schritt 2; vorhandene Node-Laufzeit
   - Beschreibung: `scripts/verify-release-toolchain-install.mjs` mit PolyForm-Lizenzheader implementieren. Es prüft nach einem bereits erfolgten `npm ci` die reale Installation, die fehlende npm-Bundle-Kette und `npm ls --all` ohne `ELSPROBLEMS`/`invalid`; klare Fehlermeldungen ausgeben.

5. **CI-Job in PR- und Staging-Workflow ergänzen**
   - Voraussetzungen: Schritte 3–4, damit der Job ausführbare Tests und Verifikation aufruft
   - Beschreibung: `release-toolchain`-Job in `pr-staging-ci.yml` und `staging-ci.yml` ergänzen; in `staging-ci.yml` `version.needs` um `release-toolchain` erweitern; Backmerge-Skip-Verhalten übernehmen; Node-Range `>=26.13 <27` verwenden.

6. **Lokalen Frischinstallationsnachweis durchführen**
   - Voraussetzungen: Schritte 1–5 vollständig im Arbeitsstand
   - Beschreibung: `node_modules` vollständig entfernen; `npm ci` ausführen (Exit 0 erforderlich); `node scripts/verify-release-toolchain-install.mjs` ausführen; `npm ls --all` ohne `ELSPROBLEMS`/`invalid` bestätigen; `npm audit --package-lock-only --audit-level=high` mit Exit 0 bestätigen; Ergebnisse dokumentieren.

7. **Lokale Audit- und statische Prüfungen**
   - Voraussetzungen: Schritt 6
   - Beschreibung: `scripts\Run-StaticChecks.ps1` vollständig ausführen (Format, Security, Static Analysis/Build, LicenseHeaders) mit Exit 0. Zusätzlich bleibt der bereits erfolgte explizite `npm test`-Nachweis dokumentiert, weil dieser nicht Teil des Static-Checks-Skripts ist.

8. **Dokumentation aktualisieren**
   - Voraussetzungen: Schritte 1–7, damit dokumentierte Feststellungen dem finalen Stand entsprechen
   - Beschreibung: `docs/help/release-management/ablauf-technisch.md`, `business-rules.md`, `troubleshooting.md`, `wiederkehrende-reviews.md` wie unter „Programmabläufe → Dependabot- und Dokumentationsabgleich“ beschrieben aktualisieren.

9. **PR-Checks und manuellen Wochenscan verifizieren**
   - Voraussetzungen: Schritte 1–8 committed und gepusht; PR gegen `staging` geöffnet
   - Beschreibung: PR-Checks mit `gh pr checks --watch --fail-fast` bzw. äquivalent fail-fast überwachen; bei Fehlschlag sofort `gh run view --job <id> --log-failed` diagnostizieren. Erwartet werden grüne Jobs `release-toolchain` und `static-checks`. Danach `security-scan.yml` per `workflow_dispatch` auslösen und grün verifizieren. Während längerer Läufe Zwischenstände transparent kommunizieren.

10. **Merge nach staging und ersten `version`-Lauf verifizieren**
    - Voraussetzungen: Schritt 9 grün; Merge-Freigabe vorhanden
    - Beschreibung: Merge nach `staging` durchführen; `staging-ci` aktiv fail-fast überwachen. Erwartet werden grüner `release-toolchain`-Job und anschließend grüner `version`-Job. Den semantic-release-Logauszug (Node-Version, semantic-release-Version, geladene Plugins, keine `@semantic-release/npm`-Pluginzeile, Versionsermittlung) im PR/Issue dokumentieren. Vor diesem Nachweis weder Promotion nach `main` mergen noch Issue #228 schließen.

11. **Post-Merge-Fehlerfall beherrschen (nur bei Bedarf)**
    - Voraussetzungen: Schritt 10 zeigt einen Fehler im `version`-Job oder im Staging-Gesamtlauf
    - Beschreibung: Sofort fehlgeschlagenes Joblog auswerten; Promotion blockieren bzw. Draft-PR als Draft ungemergt lassen; transienten Fehler erneut auslösen oder Fix-forward auf demselben Task-/einem Folgebranch gegen `staging` liefern. Nur bei nicht zeitnah behebbarem, shim-bedingtem Blocker einen normalen Revert-PR gegen `staging` vorbereiten. Kein Force-Push. Issue bleibt bis zum grünen Wiederholungslauf offen.

12. **Issue-Dokumentation und Abschluss**
    - Voraussetzungen: Schritt 10 erfolgreich (bzw. Schritt 11 abgeschlossen und Wiederholungslauf grün)
    - Beschreibung: In Issue #228 die verworfenen Updatepfade, den Shim-Ansatz samt Paketidentitäts-Substitution und Exposure-Begründung, Dependabot-Ergebnis, Frischinstallations-/CI-Nachweise und Release-Verifikation zusammenfassen. Commit-Messages enthalten `Closes #228` erst im finalen Commit bzw. gemäß Staging-Workflow, damit das Issue erst bei Erreichen des Default-Branches automatisch schließt.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse / Datei | Was wird geprüft / bereitgestellt? |
|--------------------|--------------------|-------------------------------------|
| `release.config.js enthält kein @semantic-release/npm` | `scripts/release-toolchain.test.mjs` | Beide Pluginlisten (`releasePlugins`, `dryRunPlugins`) werden unter den relevanten `RESOLVE_DRY_RUN`-Werten geladen/ausgewertet; kein Eintrag darf das npm-Plugin referenzieren |
| `package.json und overrides sind konsistent` | `scripts/release-toolchain.test.mjs` | Root-`file:`-devDependency und `$`-Override existieren gemeinsam und verweisen auf dasselbe Shim-Ziel |
| `package-lock.json enthält keine npm-Bundle-Kette` | `scripts/release-toolchain.test.mjs` | Kein Schlüssel `node_modules/npm`; keine npm-`inBundle`-Einträge für `tar`/`glob`/`minimatch`; `@semantic-release/npm` ist als Link auf `stubs/semantic-release-npm` aufgelöst |
| `Shim schlägt fail-fast` | `scripts/release-toolchain.test.mjs` | Import des Shim; jeder Export (`verifyConditions`, `prepare`, `publish`, `addChannel`) ist eine Funktion und wirft beim Aufruf einen Fehler mit dem dokumentierten Hinweis |
| `verify-release-toolchain-install` | `scripts/verify-release-toolchain-install.mjs` | Nach `npm ci`: installiertes `@semantic-release/npm` ist das Repository-Shim; `node_modules/npm` und `node_modules/npm/node_modules/{tar,glob,minimatch}` fehlen; `npm ls --all` endet Exit 0 ohne `ELSPROBLEMS`/`invalid` |

### Betroffene bestehende Tests

Keine — die bestehenden Node-Tests (`resolve-release-version.test.mjs`, `release-assets.test.mjs`, `create-update-manifest.test.mjs`) prüfen die unveränderten Release-Skripte; .NET-Tests sind nicht betroffen. Der bestehende `npm test`-Aufruf erfasst die neue Testdatei automatisch über `scripts/*.test.mjs`.

### E2E-Tests (primärer Funktionsnachweis)

Keine produktseitigen E2E-Tests erforderlich. Begründung: Die Anforderung betrifft ausschließlich die CI/CD-Release-Toolchain (npm-Abhängigkeiten, Audit-Gate, Pipeline-Verifikation). Es gibt keinen über UI oder Nutzeraktion in der Anwendung erreichbaren Ablauf; die sichtbare Wirkung entsteht in CI-Läufen, Installationszuständen und Audit-Reports, nicht in der App. FlaUI wäre daher kein passender primärer Funktionsnachweis.

Als technischer End-to-End-Nachweis dienen stattdessen die Akzeptanzszenarien 1–4: frischer `npm ci`-Lauf plus reale Installationsverifikation im PR, grünes Security-Gate, manuell ausgelöster Wochenscan und echter `staging-ci`-`version`-Dry-Run nach dem Merge. Diese Nachweise decken den vollständigen betroffenen Systemablauf von Dependency-Auflösung bis Release-Versionsermittlung ab. Die bestehenden, fachlich unabhängigen FlaUI-Baseline-Fehlschläge werden nicht angefasst.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: PR-Gate mit frischer Toolchain-Installation wird grün | Push des Task-Branch / PR gegen `staging` | Lockfile enthält vor der Änderung die verwundbare Kette; `static-checks` auf `staging` ist rot (Lauf `47749360945`); CI-Runner besitzt kein `node_modules` | Implementierung Schritte 1–8; PR öffnen; `pr-staging-ci.yml` läuft | Neuer `release-toolchain`-Job führt `npm ci` aus frischem Zustand mit Node 26 aus, `npm test` ist grün, `verify-release-toolchain-install.mjs` bestätigt fehlende npm-Bundle-Pfade und sauberes `npm ls`; `static-checks` inklusive npm-Audit ist grün; Artefakt `npm-audit.txt` zeigt 0 high/critical-Befunde | PR-Checks (`gh pr checks`), Joblogs, Audit-Artefakt |
| 2 | Lokaler sauberer Installationsnachweis | Entwickler entfernt `node_modules` und führt die geplanten Kommandos aus | Implementierter Arbeitsstand; lokale Node-Version 24 ist für Installations-/Testnachweis ausreichend, aber nicht für semantic-release-Ausführung | `npm ci`; `node scripts/verify-release-toolchain-install.mjs`; `npm audit --package-lock-only --audit-level=high` | `npm ci` Exit 0; `node_modules/npm` sowie die gebündelten Pfade fehlen real; `npm ls` ohne `ELSPROBLEMS`/`invalid`; Audit Exit 0 | dokumentierte Ausgabe in `test-results.md` oder Feature-Nachweis |
| 3 | Release-Verifikation per erstem Post-Merge-CI-Dry-Run | Merge nach `staging` | PR-Gate grün; erfolgreicher `version`-Job existiert seit dem Audit-Fehlschlag noch nicht und wird jetzt erstmals wieder erzeugt | `staging-ci.yml` läuft; `release-toolchain` ist grün; `version` startet wegen erweiterter `needs`-Kette erst danach und führt `npm ci` plus semantic-release-Dry-Run aus | Log zeigt Node 26.13.x, `Running semantic-release version 26.x`, nur die erwartete Dry-Run-Pluginliste, erfolgreiche Versionsermittlung und keine `@semantic-release/npm`-Pluginzeile; RC-Versionierung/nachgelagerte Jobs können fortgesetzt werden | CI-Logauszug im PR/Issue dokumentiert |
| 4 | Wöchentlicher Scan ohne Warten auf Schedule | Manueller `workflow_dispatch` von `security-scan.yml` | Implementierter Stand auf dem Branch bzw. nach Merge verfügbar | Workflow manuell auslösen und Status verfolgen | `security-scan`-Job grün | Workflow-Lauf-Status und Report-Artefakte |
| 5 | Regressionsschutz bei versehentlicher Reaktivierung | Späterer PR fügt `@semantic-release/npm` einer Pluginliste hinzu oder reaktiviert die Kette im Lockfile | Implementierter Endzustand mit `release-toolchain`-Job | PR-CI läuft | `release-toolchain.test.mjs` schlägt CI-erzwungen fehl; falls zusätzlich eine Plugin-Aktivierung bis zum Release durchginge, wirft der Shim einen klaren Fehler | roter `release-toolchain`-Job mit verständlicher Meldung |
| 6 | Post-Merge-Fehler im ersten `version`-Lauf | `staging-ci` nach Merge schlägt im `version`-Job fehl | Änderung ist auf `staging`, aber noch nicht auf `main`; automatischer Promotion-Draft existiert ggf. | Wartezustand endet sofort beim Fehlschlag; fehlgeschlagenes Joblog auswerten; Promotion nicht mergen und den automatischen Draft-PR als Draft bestehen lassen; transienten Fehler erneut auslösen oder Fix-forward-PR gegen `staging` erstellen; neuer Push startet den Lauf erneut | Kein Publish auf `main`; Fehler ist sichtbar; Wiederaufnahme erfolgt durch Retry bzw. neuen Push. Falls ein shim-bedingter Blocker nicht zeitnah lösbar ist, normaler Revert-PR gegen `staging` als Rückkehr zur Diagnosebasis; Issue bleibt offen | fehlgeschlagener/erneuter Workflow-Lauf, Fix-forward- oder Revert-PR, dokumentierte Entscheidung im Issue |
| 7 | Dependabot-Dokumentation | Fachlicher Auftrag aus Issue #228 | Verifikation bereits im Inventory erfolgt (Alerts/Security-Fixes deaktiviert, Scope-Einschränkung dokumentiert); kein Admin-Objekt muss erzeugt werden | Ergebnis und Nicht-Aktivierungsentscheidung in `wiederkehrende-reviews.md` festhalten; target-branch-Einschränkung und den gewählten Erkennungsweg benennen | Doku enthält datiertes Verifikationsergebnis, die Entscheidung mit Begründung und den Verweis auf wöchentlichen Scan plus reguläre Version-Updates | Dokumentationsdiff; Review im PR |
| 8 | Verworfene Pfade und Shim-Einordnung nachvollziehbar | Reviewer prüft PR/Issue | Implementierter Endzustand | Doku-/Issue-Eintrag lesen | Upstream-Unverfügbarkeit, Overrides-`inBundle`-Grenze, invalider direkter `file:`-Override, Force-Fix-Verbot, Fork/Rewrite-Abwägung und die präzise Paketidentitäts-Substitution sind mit Inventory-Nachweisen dokumentiert | Dokumentationsdiff, Issue-Kommentar |

## Offene Punkte

Keine. Die in `requirement.md` gestellten Fragen sind durch die Bestandsaufnahme beantwortet bzw. durch die hier getroffenen Designentscheidungen geschlossen. Die zuvor verbliebenen Unsicherheiten sind ebenfalls aufgelöst: Die Shim-Version ist durch die erfolgreiche Sonde auf `14.0.0-beta.2` festgelegt; die CI-Ausführung erfolgt im neuen `release-toolchain`-Job; der Frischinstallationsnachweis ist lokal und CI-seitig verbindlich eingeplant; der Lizenzheader-Geltungsbereich ist geklärt (`.js` mit Slash-Header, `.json` außerhalb des Checks); das Post-Merge-Risiko hat einen benannten Wiederaufnahme- und Rollbackweg.
