<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/review-usability.md

- **CI/Statische Prüfung** — Zeile 1: Der Datei fehlt der projektweise vorgeschriebene PolyForm-Lizenzheader. `node scripts/add-license-headers.mjs --check` endet im aktuellen Working Tree deshalb mit Exit 1 (`missing header: ...\review-usability.md`); damit würde auch `scripts\Run-StaticChecks.ps1` bzw. der CI-Job `static-checks` fehlschlagen.

  Empfehlung: Den PolyForm-Lizenzheader wie in den übrigen Lifecycle-Dokumenten ergänzen oder die Datei entsprechend der Lifecycle-Konvention vor dem Static-Check/Commit entfernen.

### scripts/release-toolchain.test.mjs / scripts/verify-release-toolchain-install.mjs

- **Fehlende Validierung/Testqualität** — `scripts/release-toolchain.test.mjs:83-94` prüft die Shim-Version nur im bereits erzeugten Lockfile (`stubs/semantic-release-npm`), nicht das tatsächliche Quellmanifest `stubs/semantic-release-npm/package.json`; `scripts/verify-release-toolchain-install.mjs:31-34` prüft beim installierten Shim ebenfalls nur `private` und Lizenz, nicht die Version. Eine Probe mit auf `0.0.1` geänderter Shim-Version blieb vollständig grün: `npm ci` Exit 0, die sechs Toolchain-Tests Exit 0 und `verify-release-toolchain-install.mjs` Exit 0. Die dokumentierte Invariante „Shim-Version bleibt zur upstream Range von semantic-release passend" wird daher faktisch nicht erzwungen; bei einem späteren `semantic-release`-Update kann die Versionsdrift unbemerkt bleiben.

  Empfehlung: In `release-toolchain.test.mjs` das echte Shim-Manifest einlesen und dessen Version mit Lockfile/Erwartungswert sowie der von `semantic-release` deklarierten `@semantic-release/npm`-Range abgleichen. In `verify-release-toolchain-install.mjs` zusätzlich die installierte Shim-Version prüfen und bei Abweichung klar fehlschlagen.

### scripts/release-toolchain.test.mjs / scripts/verify-release-toolchain-install.mjs

- **Testqualität/Fehlende Validierung** — Die Rückkehr der verwundbaren Kette wird nur im hoisierten Standardlayout erkannt: `scripts/release-toolchain.test.mjs:70-80` prüft nur exakt `node_modules/npm` bzw. Schlüssel unter diesem Root-Pfad; `scripts/verify-release-toolchain-install.mjs:48-54` prüft denselben Pfad nur im Dateisystem. Der zusätzliche Textcheck auf `npm@12` in `scripts/verify-release-toolchain-install.mjs:72-75` ist versionsfixiert. Verschachtelte legitime Layouts wie `node_modules/semantic-release/node_modules/npm` oder eine zweite, nicht zum Shim aufgelöste Kopie unter `.../node_modules/@semantic-release/npm` werden nicht systematisch erfasst — gerade solche Layouts können entstehen, wenn ein künftiges `semantic-release`-Update eine andere `@semantic-release/npm`-Range verlangt und die Root-Shim-Version nicht mehr dedupet.

  Empfehlung: Das Lockfile nicht nur ab dem Root-Pfad, sondern nach jedem Pfadsegment `node_modules/npm` sowie nach allen `@semantic-release/npm`-Paket-Einträgen durchsuchen; jeder `@semantic-release/npm`-Eintrag muss der bekannte Shim-Link sein. Den Installationscheck ebenfalls layoutunabhängig machen (z. B. `npm ls --all --json` auswerten oder `node_modules` rekursiv nach Paketpfaden `*/node_modules/npm` und `*/node_modules/@semantic-release/npm` prüfen) statt nur `npm@12` als Textmarke zu suchen.

### docs/help/release-management/ablauf-technisch.md

- **Konsistenz** — Zeile 159: Das Mermaid-Diagramm zeigt nach dem Backmerge-Zweig weiterhin nur `static checks + build & test` als Vorgänger der Versionsermittlung. Der tatsächliche Workflow lässt `version` seit dieser Änderung zusätzlich auf `release-toolchain` warten (`.github/workflows/staging-ci.yml:263`), und der Fließtext in Zeile 32 beschreibt das bereits. Das Diagramm widerspricht damit der dokumentierten und implementierten Needs-Kette.

  Empfehlung: Den Knoten im Mermaid-Diagramm um `release toolchain` ergänzen (oder die drei Gates als getrennte parallele Knoten vor `version` darstellen), damit die verbindliche CI-Reihenfolge auch im Diagramm sichtbar ist.

## Geprüfte Schwerpunkte ohne weiteren Befund

- **npm-override/file-Shim-Mechanik:** Ein separater Frischinstallationsprobe-Lauf mit den aktuellen `package.json`/`package-lock.json`- und Shim-Dateien war erfolgreich (`npm ci --ignore-scripts` Exit 0); `node_modules/@semantic-release/npm` löste reell auf `stubs/semantic-release-npm` auf, `node_modules/npm` war nicht vorhanden. Im Haupt-Working-Tree waren `npm test` (42/42 grün), `node scripts/verify-release-toolchain-install.mjs` (Exit 0) und `npm audit --package-lock-only --audit-level=high` (`found 0 vulnerabilities`) erfolgreich.
- **Lockfile:** `package-lock.json` enthält den Shim-Link `node_modules/@semantic-release/npm` → `stubs/semantic-release-npm` und keinen Root-Eintrag `node_modules/npm`; externe Registry-Pakete behalten ihre Integrity-Einträge. Die oben genannten Befunde betreffen die Vollständigkeit des Regressionsschutzes, nicht den aktuell erzeugten Lockfile-Zustand.
- **Workflow-Needs/Backmerge:** Der neue Job hängt in beiden Workflows korrekt an `detect-backmerge` und übernimmt die Skip-Bedingung; `.github/workflows/staging-ci.yml:263` nimmt ihn korrekt in `version.needs` auf. Dadurch startet der erste staging-seitige semantic-release-Dry-Run erst nach erfolgreicher Toolchain-Prüfung, während reine Backmerges weiterhin übersprungen werden.
- **Windows/Linux-Kompatibilität:** Die neuen Node-Skripte verwenden `path.join`, `fileURLToPath` und `pathToFileURL` plattformneutral; die Shim-`file:`-Spezifikation mit forward slashes funktioniert in der Windows-Frischinstallationsprobe. Keine cmd-spezifischen Umleitungen oder plattformabhängigen Shell-Konstrukte in den neuen Skripten gefunden.
- **Supply-Chain-Einordnung:** Das Shim ist repositoryeigen und führt keine neue externe Paketquelle ein; die Maskierung des upstream Pakets ist hier Zweck der Substitution und durch die Pluginlisten-/Fail-fast-Prüfung abgesichert. Die verbleibenden supply-chain-relevanten Lücken sind die oben genannten unvollständigen Invarianten- und Layoutprüfungen.

## Geprüfte Dateien

- `.github/workflows/pr-staging-ci.yml`
- `.github/workflows/staging-ci.yml`
- `.github/actions/security-scan/action.yml` (Kontext für das npm-Audit-Gate)
- `release.config.js` (Kontext für die Pluginlisten)
- `package.json`
- `package-lock.json`
- `scripts/release-toolchain.test.mjs`
- `scripts/verify-release-toolchain-install.mjs`
- `stubs/semantic-release-npm/package.json`
- `stubs/semantic-release-npm/index.js`
- `docs/help/release-management/ablauf-technisch.md`
- `docs/help/release-management/architektur.md`
- `docs/help/release-management/business-rules.md`
- `docs/help/release-management/installation.md`
- `docs/help/release-management/troubleshooting.md`
- `docs/help/release-management/wiederkehrende-reviews.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/plan.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/todo.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea-tasks.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/review.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/review-usability.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/verification/local-fresh-install.txt`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/inventory/semantic-release-plugin-loading.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/inventory/test-results/npm-stub-root-override-probe.txt`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/inventory/test-results/npm-stub-override-probe.txt`
