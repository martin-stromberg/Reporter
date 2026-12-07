<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Code-Review

## Ergebnis

**Status:** Keine Befunde

## Nachprüfung der Befunde aus review-code.1.md

### 1. Lizenzheader in review-usability.md — behoben

`docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/review-usability.md:1` trägt jetzt den PolyForm-Lizenzheader. `node scripts/add-license-headers.mjs --check` endet im aktuellen Working Tree mit Exit 0 (`0 file(s) missing a license header`); der CI-`static-checks`-Job ist damit nicht mehr gefährdet.

### 2. Versionsinvariante — behoben und wirksam

- `scripts/release-toolchain.test.mjs:110-126` liest jetzt das echte Shim-Manifest `stubs/semantic-release-npm/package.json`, gleicht dessen Version mit dem Lockfile-Eintrag ab und prüft zusätzlich gegen die von `semantic-release` im Lockfile deklarierte `@semantic-release/npm`-Range (`^14.0.0-beta.2`) mittels des neuen Semver-Helpers `scripts/release-toolchain-semver.mjs`.
- `scripts/verify-release-toolchain-install.mjs:42-64` prüft die installierte Shim-Version gegen das Quellmanifest und gegen die Range des installierten `semantic-release`.
- Negative-Probe im aktuellen Working Tree (Shim-Version temporär auf `0.0.1` gesetzt, anschließend vollständig rückgängig gemacht — `git diff stubs/` sauber): ein Test schlägt fehl (`pass 54, fail 1`) und `verify-release-toolchain-install.mjs` endet mit Exit 1. Nach der Wiederherstellung: `pass 55, fail 0`, Verifikation Exit 0. Die Invariante wird damit tatsächlich erzwungen — der im Erstreview beschriebene blinde Fleck ist geschlossen.
- Der Semver-Helper erzwingt bei nicht unterstützten Range-Typen einen manuellen Review per Exception statt stiller Drift-Akzeptanz (`release-toolchain-semver.mjs:97-99`); die Prerelease-/Caret-Semantik ist durch 12 eigene Testfälle abgedeckt und entspricht dem npm-Verhalten (u. a. `14.0.0` erfüllt `^14.0.0-beta.2`, `15.0.0-beta.1` nicht, fremde Prerelease-Tupel wie `14.0.1-beta.1` nicht).

### 3. Verschachtelte Installationen — behoben

- Lockfile-Seitig prüft `scripts/release-toolchain.test.mjs:68-108` jetzt layoutunabhängig: `(^|/)node_modules/npm(/|$)` an beliebiger Tiefe, `inBundle`-Einträge von `tar`/`glob`/`minimatch` überall, und jeder `@semantic-release/npm`-Eintrag an beliebiger Tiefe muss der Shim-Link auf `stubs/semantic-release-npm` sein.
- Installationsseitig walkt `scripts/verify-release-toolchain-install.mjs:77-135` den gesamten `node_modules`-Baum rekursiv, erkennt `node_modules/npm`-Kopien und nicht-shim-auflösende `@semantic-release/npm`-Kopien an jeder Verschachtelungstiefe; Symlinks werden nicht descendent, sodass der Scan terminiert. Der versionsfixierte `npm@12`-Textcheck ist entfallen; ergänzend wird `npm ls --all` auf Exit 0, `ELSPROBLEMS` und `invalid` geprüft.
- Der Scan prüft gefundene Kopien mit `continue` korrekt ohne Abstieg, und das Root-Shim-Verzeichnis selbst wird über `realpathSync`-Vergleich als legitim erkannt — kein falscher Treffer auf dem eigenen Shim.

### 4. Dokumentationsdiagramm — behoben

`docs/help/release-management/ablauf-technisch.md:160-162` ergänzt im Mermaid-Diagramm den Knoten `C2[release toolchain: npm ci + Tests + Installationsverifikation]` mit Kante `C2 --> D`, passend zu `version.needs` in `.github/workflows/staging-ci.yml:263` (`needs: [detect-backmerge, static-checks, build-and-test, release-toolchain]`). Diagramm, Fließtext und Workflow sind jetzt konsistent.

## Vollprüfung des aktuellen Stands (keine neuen Probleme)

- **Testlauf:** `npm test` im Working Tree: 55/55 grün (inkl. der 12 neuen Semver-Tests und der Shim-Fail-fast-Tests). `node scripts/verify-release-toolchain-install.mjs` Exit 0 mit allen `ok`-Zeilen.
- **Neue Datei `scripts/release-toolchain-semver.mjs`:** Korrekte Caret-Obergrenzen auch für 0.x-Basen, numerische/alphanumerische Prerelease-Identifier-Vergleiche semver-konform, keine ungenutzten internen Funktionen. Die Exports `parseVersion`/`compareVersions` sind öffentliche API eines klar abgegrenzten Utility-Moduls — kein toter Code.
- **Workflows:** Der `release-toolchain`-Job hängt in beiden Workflows korrekt an `detect-backmerge` mit Skip-Bedingung; Node-Pin `'>=26.13 <27'` ist konsistent zum `version`-Job und dokumentiert begründet (engines von `semantic-release@26`).
- **Keine regressiven Nebenbefunde:** Keine God-Methoden, kein duplizierter Code zwischen Test- und Verify-Skript (Range-Prüfung ist in den gemeinsamen Helper ausgelagert statt kopiert), Fehlerfälle werden mit aussagekräftigen Meldungen und Exit 1 behandelt, keine stillen Catch-Blöcke mit sicherheitsrelevanter Wirkung (die `catch`-Fälle bei `readdirSync`/`realpathSync` führen zu konservativen Ergebnissen bzw. expliziten FAIL-Meldungen).
- **Dokumentation:** `architektur.md`, `troubleshooting.md` und `business-rules.md` beschreiben Shim-Mechanik, Invarianten und Dependabot-Einordnung konsistent zum implementierten Stand.

## Geprüfte Dateien

- `.github/workflows/pr-staging-ci.yml`
- `.github/workflows/staging-ci.yml`
- `package.json`
- `package-lock.json`
- `scripts/release-toolchain.test.mjs`
- `scripts/release-toolchain-semver.mjs`
- `scripts/verify-release-toolchain-install.mjs`
- `stubs/semantic-release-npm/package.json`
- `stubs/semantic-release-npm/index.js`
- `docs/help/release-management/ablauf-technisch.md`
- `docs/help/release-management/architektur.md`
- `docs/help/release-management/business-rules.md`
- `docs/help/release-management/installation.md`
- `docs/help/release-management/troubleshooting.md`
- `docs/help/release-management/wiederkehrende-reviews.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/review-usability.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/plan.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea/todo.md`
- `docs/features/task/issue-228-a6bb7946e0224f628e232e8f0f0875db-p2-npm-audit-befunde-der-relea-tasks.md`
