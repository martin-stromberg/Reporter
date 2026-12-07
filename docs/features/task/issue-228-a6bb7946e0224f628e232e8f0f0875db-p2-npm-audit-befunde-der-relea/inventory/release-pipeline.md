<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Release- und Staging-Pipeline im Kontext der npm-Toolchain

Dieses Detaildokument ordnet die npm-Abhängigkeiten den konkreten Workflow-Pfaden zu. Es beschreibt nur den Ist-Zustand.

## Node- und Installationspfade

`semantic-release@26.0.1` verlangt `node >=26.13` (`package-lock.json:5024-5026`). Deshalb verwenden die relevanten Jobs `actions/setup-node` mit:

```yaml
node-version: '>=26.13 <27'
```

Nachweisstellen:

- `staging-ci.yml:254-261` im `version`-Job, gefolgt von `npm ci`.
- `release.yml:38-45` im `resolve`-Job, gefolgt von `npm ci`.
- `release.yml:203-210` im `publish`-Job, gefolgt von `npm ci`.

Damit installiert jeder dieser Jobs denselben Lockfile-Graph inklusive der transitiven Kette `semantic-release → @semantic-release/npm → npm → tar/glob/minimatch`. Die Installation erfolgt unabhängig davon, ob später alle installierten Pakete zur Laufzeit importiert werden.

Lokal steht dagegen Node `v24.15.0` zur Verfügung ([test-results/environment.txt](test-results/environment.txt)). Ein echter lokaler `semantic-release`-Lauf ist damit nicht kompatibel; lokale Node-Skripttests sind davon nicht betroffen.

## Staging-Versionsermittlung

`.github/workflows/staging-ci.yml`:

- `version` benötigt `detect-backmerge`, `static-checks` und `build-and-test` (Zeilen 236-240).
- Der Job führt `npm ci` aus (Zeilen 260-261).
- Danach läuft `npx semantic-release --dry-run --no-ci --branches staging` mit `RESOLVE_DRY_RUN: 'true'` (Zeilen 263-280).
- Die Ausgabe wird per Regex auf `the next release version is X.Y.Z` ausgewertet und steuert `changed`, `version`, `rc_tag` und `rc_version`.

Da `static-checks` aktuell am npm-Audit scheitert, ist dieser Pfad im aktuellen Staging-Lauf nicht erreicht worden. Der zuletzt erfolgreiche ältere Lauf `46583620904` ist in [semantic-release-plugin-loading.md](semantic-release-plugin-loading.md) als Pluginnachweis dokumentiert.

## Release-Auflösung auf main

`.github/workflows/release.yml` beginnt mit dem `resolve`-Job (Zeilen 20-59). Er ruft `node scripts/resolve-release-version.mjs` auf.

`scripts/resolve-release-version.mjs`:

- verwendet für automatische Releases `runSemanticReleaseDryRun()`;
- startet `npx semantic-release --dry-run --no-ci` mit `RESOLVE_DRY_RUN: "true"` (Zeilen 118-128);
- extrahiert die Versionsankündigung in `semanticReleaseDryRunVersion` (Zeilen 105-116);
- nutzt GitHub-Releases zur Erkennung manueller Tags, fehlender Assets und Repair-Fälle.

Auch dieser Pfad nutzt nur die Dry-Run-Pluginliste aus `release.config.js`.

## Publish-Pfad

`.github/workflows/release.yml` im `publish`-Job:

- lädt Release-Artefakte herunter, erzeugt Asset-Listen und `update.json` (Zeilen 218-233);
- ruft für automatische Releases `npm run release` auf (Zeilen 235-241);
- ersetzt danach die generierten Release Notes durch `docs/RELEASE_NOTES.md` via `gh release edit` (Zeilen 243-247);
- hat separate manuelle/repair-Pfade über `gh release create` bzw. Asset-Uploads.

`npm run release` entspricht `semantic-release` (`package.json`). In diesem nicht-dry-run Fall greift `releasePlugins` aus `release.config.js`: Commit-Analyzer, Release-Notes-Generator und `@semantic-release/github`. Es gibt keinen konfigurierten npm-Publish-Schritt.

## Branch-/PR-Ordnung

- `verify-pr-source.yml` akzeptiert PRs nach `main` nur mit `head_ref == "staging"` (Zeilen 14-18).
- `staging-to-main-promotion.yml` erstellt bei Änderungen auf `staging` automatisch einen Draft-PR `staging → main` (Zeilen 59-72).
- `sync-staging-with-main.yml` erstellt nach Pushes auf `main` bei Bedarf einen Backmerge-PR `main → staging` (Zeilen 38-50).
- `dependabot.yml` zielt für reguläre Version-Updates auf `staging`; die bekannte Security-Update-Einschränkung wird in [dependabot-admin.md](dependabot-admin.md) behandelt.

## Funktionale Tragweite des Audit-Fehlers

Der npm-Audit-Befund verändert nicht direkt den Code der Release-Erzeugung, blockiert aber die vorgelagerte Qualitätsstraße:

1. `pr-staging-ci.yml` und `staging-ci.yml` nutzen denselben Scan.
2. Auf `staging` hängt der `version`-Job von erfolgreichen `static-checks` ab.
3. Ohne `version.changed` entstehen keine RC-Packages und keine belastbare Vorstufe für eine Promotion.
4. Bereits geöffnete oder neue Dependabot-PRs können durch dasselbe Gate blockiert werden.

Die Audit-Befunde sind damit release-blockierend, obwohl die fragliche npm-Plugin-Kette in den nachgewiesenen Release-Läufen nicht als Plugin ausgeführt wird.
