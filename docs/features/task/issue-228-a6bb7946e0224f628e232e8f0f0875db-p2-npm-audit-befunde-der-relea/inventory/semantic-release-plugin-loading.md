<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# semantic-release-Pluginladen und Laufzeit-Anwendbarkeit

Dieses Detaildokument beantwortet ausschließlich die Bestandsfrage, ob und wie `@semantic-release/npm` im konkreten Repository-Release-Lauf geladen, initialisiert oder ausgeführt wird. Die Installations-/Audit-Betrachtung steht in [npm-dependency-chain.md](npm-dependency-chain.md).

## Kurzergebnis

Der vorhandene Quell- und CI-Protokollnachweis zeigt übereinstimmend:

- `@semantic-release/npm` wird **installiert**, weil `semantic-release@26.0.1` es als dependency deklariert.
- `@semantic-release/npm` wird in den beiden hier verwendeten Laufzeitpfaden **nicht als Plugin geladen**:
  - im Staging-/Resolve-Dry-Run nicht,
  - im automatischen Publish-Pfad auf `main` nicht.
- Es gibt keinen Nachweis einer Plugin-Initialisierung oder eines Plugin-Schritts (`verifyConditions`, `prepare`, `publish`, `addChannel`) von `@semantic-release/npm` in den untersuchten realen CI-Läufen.
- Das npm-Plugin würde, **wenn** es konfiguriert und geladen würde, die lokale npm-CLI mit `preferLocal: true` ausführen. Diese potenzielle Ausführungsart ist im Bestand aber nicht erreicht.

## Repository-Konfiguration

`release.config.js` definiert zwei explizite Pluginlisten:

- `releasePlugins` (Zeilen 3-19):
  - `@semantic-release/commit-analyzer`
  - `@semantic-release/release-notes-generator`
  - `@semantic-release/github`
- `dryRunPlugins` (Zeile 21):
  - nur `@semantic-release/commit-analyzer`
- `plugins` wird in Zeile 26 abhängig von `RESOLVE_DRY_RUN` auf genau eine dieser Listen gesetzt.

`@semantic-release/npm` ist in keiner der beiden Listen enthalten.

## Upstream-Source-Nachweis: Explizite Pluginliste ersetzt die Defaults

Die upstream Quellen wurden aus den veröffentlichten npm-Tarballs gelesen und liegen unverändert in [test-results/semantic-release-plugin-source.txt](test-results/semantic-release-plugin-source.txt).

Relevante Aussagen:

1. `semantic-release@26.0.1` enthält in `SEMANTIC_RELEASE_DEFAULT_CONFIG` eine Default-Pluginliste mit `@semantic-release/npm` und `@semantic-release/github` (Nachweisdatei Zeilen 14-20).
2. Die eigentliche Auflösung erfolgt über `@semantic-release/core`. In `resolve-config.js` wird die Konfiguration flach gemischt:

   ```js
   let options = { ...resolvedBaseConfig, ...config, ...runtimeOptions };
   ```

   (Nachweisdatei Zeilen 72-78). Da `release.config.js` selbst ein `plugins`-Feld setzt, ersetzt dieses Feld die Default-Pluginliste; es findet kein pluginweises Mergen statt.
3. Die spätere Default-Ausfüllung setzt nur dann `plugins: [DEFAULT_ANALYZE_COMMITS_PLUGIN]`, wenn kein `plugins`-Wert vorhanden ist (Nachweisdatei Zeilen 81-99). Hier ist ein expliziter Wert vorhanden.
4. Der Plugin-Builder iteriert ausschließlich über `castArray(options.plugins)` und ruft `loadPlugin` nur für diese Einträge auf (Nachweisdatei Zeilen 119-145).
5. Als einzige automatische Ergänzung existiert ein Fallback für `analyzeCommits` auf den Commit-Analyzer, wenn kein Analyze-Plugin vorhanden wäre (Nachweisdatei Zeilen 158-190). Es gibt keinen analogen Fallback auf `@semantic-release/npm`.
6. Die `PLUGINS_DEFINITIONS` für `verifyConditions`, `verifyRelease`, `generateNotes`, `prepare`, `publish`, `addChannel`, `success` und `fail` enthalten kein Default-Plugin-Modul; nur `analyzeCommits` ist `required` (Nachweisdatei, angehängter Abschnitt `definitions/plugins.js`). Es wird daher auch schrittweise kein npm-Plugin implizit nachgeladen.

Damit ist quellnah belegt: Die bloße Existenz von `@semantic-release/npm` in den semantic-release-Defaults führt bei diesem Repository nicht zum Laden des Plugins, weil die explizite `plugins`-Konfiguration die Defaults ersetzt.

## CI-Laufzeitnachweise

### Staging-Versionsermittlung / Dry-Run

Im erfolgreichen Staging-Lauf `46583620904` (01.12.2026) protokolliert der `version`-Job:

- `Running semantic-release version 26.0.1` — [test-results/staging-run-46583620904-version.log](test-results/staging-run-46583620904-version.log), Zeile 274.
- `Loaded plugin "analyzeCommits" from "@semantic-release/commit-analyzer"` — Zeile 275.
- `Start step "analyzeCommits" of plugin "@semantic-release/commit-analyzer"` — Zeile 280.
- `The next release version is 0.9.0` — Zeile 347.

In demselben Log gibt es **0** Treffer für `@semantic-release/npm`.

### Automatischer Publish-Pfad auf main

Im Release-Lauf `46601729993` (01.12.2026, Publikation von `v0.9.0`) protokolliert der `publish`-Job:

- `Running semantic-release version 26.0.1` — [test-results/release-run-46601729993-publish.log](test-results/release-run-46601729993-publish.log), Zeile 368.
- geladene Plugin-Schritte ausschließlich von:
  - `@semantic-release/github` (Zeilen 369, 372-375),
  - `@semantic-release/commit-analyzer` (Zeile 370),
  - `@semantic-release/release-notes-generator` (Zeile 371).
- Publish-Schritt: `Start step "publish" of plugin "@semantic-release/github"` — Zeile 460.
- Ergebnis: `Published GitHub release: .../releases/tag/v0.9.0` — Zeile 465; `Release 0.9.0 published on default channel` — Zeile 473.

Auch in diesem Log gibt es **0** Treffer für `@semantic-release/npm` und **0** Plugin-Schritte mit `plugin "@semantic-release/npm"` bzw. Logprefix `[@semantic-release/npm]`. Die extrahierten Schlüsselzeilen und Nulltrefferzählungen sind zusätzlich in [test-results/plugin-loading-log-evidence.txt](test-results/plugin-loading-log-evidence.txt) zusammengefasst.

## Was das npm-Plugin tun würde, wenn es geladen würde

Die Quelle von `@semantic-release/npm@14.0.0-beta.2` wurde ebenfalls aus dem npm-Tarball gelesen: [test-results/semantic-release-npm-plugin-source.txt](test-results/semantic-release-npm-plugin-source.txt).

Relevante Ist-Feststellungen:

- Das Plugin exportiert u. a. `verifyConditions`, `prepare`, `publish` und `addChannel` (Zeilen 20-89).
- `prepare` ruft `npm version ...` über `execa("npm", ..., { preferLocal: true })` auf (Zeilen 74-86) und optional `npm pack` ebenfalls mit `preferLocal: true` (Zeilen 88-101).
- `publish` ruft `npm publish ...` mit `preferLocal: true` auf (Zeilen 121-138).
- `verify-auth` kann `npm whoami` bzw. einen `npm publish --dry-run` mit `preferLocal: true` ausführen (Zeilen 145-198).
- `add-channel` ruft `npm dist-tag add ...` mit `preferLocal: true` auf (Zeilen 200-236).

`preferLocal: true` bedeutet im execa-Kontext, dass eine lokal installierte CLI aus `node_modules/.bin` bevorzugt wird. Da `@semantic-release/npm` das `npm`-Package als dependency mitbringt, wäre die vulnerable npm-CLI im geladenen Pluginfall potenziell ausführbar. Dieser Pfad ist in den oben belegten Läufen aber nicht konfiguriert und nicht erreicht.

Zusätzlich ist das Repository-Package selbst `"private": true` (`package.json`). Selbst ein hypothetisch geladenes npm-Plugin wäre daher nicht als normaler npm-Publish der Repository-App vorgesehen; dennoch könnten Plugin-Verify-/Prepare-Schritte npm-Kommandos starten. Für die Bestandsaufnahme bleibt entscheidend: Das Plugin wird nicht geladen.

## Einordnung der beiden Ausführungspfade

| Pfad | Auslöser | Konfiguration | Nachweis |
|------|----------|---------------|----------|
| Staging-Versionierung | `staging-ci.yml` Job `version` | `RESOLVE_DRY_RUN=true` → `dryRunPlugins` | nur Commit-Analyzer geladen |
| Release-Auflösung auf main | `release.yml` Job `resolve` → `scripts/resolve-release-version.mjs` | `spawnSync("npx", ["semantic-release", "--dry-run", "--no-ci"], env RESOLVE_DRY_RUN=true)` in `scripts/resolve-release-version.mjs:118-128` | nur Dry-Run-Pluginliste relevant |
| Automatische Publikation auf main | `release.yml` Job `publish` → `npm run release` | `releasePlugins` | GitHub-/Analyzer-/Notes-Plugins geladen, kein npm-Plugin |

## Grenzen des Nachweises

- Der lokale Rechner verwendet Node `v24.15.0`; `semantic-release@26` verlangt `node >=26.13` (`package-lock.json:5024-5026`). Ein echter lokaler semantic-release-Dry-Run war daher nicht zulässig/möglich. Die verwendeten Nachweise sind stattdessen upstream-Quell- und tatsächliche CI-Laufprotokolle; die untersuchten CI-Jobs liefen mit Node `v26.13.1` (Staging-Log Zeile 233, Publish-Log Zeile 235).
- Die Logs belegen den Pluginladevorgang der betrachteten realen Läufe. Sie belegen nicht, dass zukünftige Konfigurationsänderungen den Pfad nicht verändern könnten.
- Der Audit-Scan bewertet unabhängig davon den installierten Lockfile-Graph. „Nicht geladen“ ist daher eine Exposure-Feststellung, aber keine automatische Scan-Ausnahme.
