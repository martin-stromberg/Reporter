<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Release-Management — Architektur

## Beteiligte Komponenten

| Komponente | Typ | Rolle |
|------------|-----|-------|
| `.github/workflows/staging-ci.yml` (`Pre-Release`) | GitHub-Actions-Workflow | Gates, Versionsermittlung, Plattform-Packaging und RC-Pre-Release bei Push auf `staging` |
| `.github/workflows/pr-staging-ci.yml` (`PR CI for Staging`) | GitHub-Actions-Workflow | Gates für PRs gegen `staging`, inkl. Backmerge-Erkennung |
| `.github/workflows/release.yml` (`Release`) | GitHub-Actions-Workflow | Versionsauflösung, Release-Gate, Packaging und Veröffentlichung/Reparatur auf `main` bzw. bei manuellen Tags |
| `.github/workflows/staging-to-main-promotion.yml` (`Staging to Main Promotion`) | GitHub-Actions-Workflow | Draft-PR `staging` → `main` nach erfolgreichem `Pre-Release`-Lauf (`workflow_run`) |
| `.github/workflows/sync-staging-with-main.yml` (`Backmerge Main to Staging`) | GitHub-Actions-Workflow | PR `main` → `staging` bei jedem `main`-Push |
| `.github/workflows/verify-pr-source.yml` (`Verify PR Source`) | GitHub-Actions-Workflow | Lehnt PRs nach `main` ab, die nicht aus `staging` stammen |
| `.github/workflows/security-scan.yml` | GitHub-Actions-Workflow | Wöchentlicher Security-Scan (Schedule/Dispatch), nutzt dieselbe Composite Action wie die Gates |
| `.github/dependabot.yml` | Dependabot-Konfiguration | Wöchentliche Update-PRs gegen `staging` für die Ökosysteme `nuget`, `npm` und `github-actions` (letzteres hält die gepinnten Action-SHAs aktuell) |
| `.github/workflows/review-architecture.yml` (`Scheduled Architecture Review`) | GitHub-Actions-Workflow | Monatliches Architektur- und Sicherheitsreview als Issue mit Label `scheduled-architecture-review` (Schedule/Dispatch, Label-Dedup) |
| `.github/workflows/review-nuget.yml` (`Scheduled NuGet Review`) | GitHub-Actions-Workflow | Wöchentliche NuGet-Paketprüfung als Issue mit Label `scheduled-nuget-review` (Schedule/Dispatch, Label-Dedup) |
| `.github/workflows/review-compliance.yml` (`Scheduled Compliance Review`) | GitHub-Actions-Workflow | Jährliches Compliance- und Copyright-Review als Issue mit Label `scheduled-compliance-review` (Schedule/Dispatch, Label-Dedup) |
| `.github/actions/build-and-package` | Composite Action | Windows-Publish `net11.0-windows10.0.19041.0`/`win-x64` → `release-win-x64.zip` |
| `.github/actions/package-android` | Composite Action | Android-Publish `net11.0-android` → `release-android.apk` |
| `.github/actions/package-ios` | Composite Action | iOS-Publish `net11.0-ios`/`ios-arm64` auf `xcode-27` (Xcode 27.2 via `DEVELOPER_DIR`, SDK-Gate auf der `.ipa`) → `release-ios.ipa` |
| `.github/actions/checkout-release-tag` | Composite Action | Detach-Checkout des Release-Tags für den Asset-Repair-Pfad |
| `.github/actions/security-scan` | Composite Action | Prüfung auf verwundbare NuGet-Pakete und npm-Abhängigkeiten (`package-lock.json`, Schwelle `high`; in den Gates eingebunden) |
| `scripts/resolve-release-version.mjs` | Node-Skript | Klassifiziert den Ref und entscheidet `create` / `upload-existing` / `none` |
| `scripts/release-assets.mjs` | Node-Skript | Baut die konditionale Asset-Liste und emittiert `RELEASE_ASSETS`/`RELEASE_ASSET_PATHS`/`RELEASE_ASSET_FILES` |
| `scripts/create-update-manifest.mjs` | Node-Skript | Erzeugt `update.json` inkl. `sha256`/`sizeBytes`/`assetUrl` pro Asset |
| `release.config.js` | semantic-release-Konfiguration | `branches: ["main"]`, `tagFormat: "v${version}"`, Plugin-Umschaltung via `RESOLVE_DRY_RUN` |
| `package.json` / `package-lock.json` | npm-Manifest | Gepinnte `semantic-release`-Toolchain (26.x) inkl. Shim-Override für `@semantic-release/npm` und `npm test` für `scripts/*.test.mjs` |
| `stubs/semantic-release-npm/` | Repository-internes npm-Paket | Fail-fast-Shim, das das upstream Paket `@semantic-release/npm` im installierten Graphen substituiert (Paketidentitäts-Substitution; entfernt die verwundbare `npm`/`tar`/`glob`/`minimatch`-Kette) |
| `scripts/release-toolchain.test.mjs` | Node-Tests | CI-erzwungene Toolchain-Invarianten: keine Pluginliste referenziert `@semantic-release/npm`, Override/`file:`-devDependency konsistent, Lockfile ohne npm-Bundle-Kette |
| `scripts/verify-release-toolchain-install.mjs` | Node-Skript | Verifiziert nach `npm ci` den real installierten Graphen (Shim-Link, fehlende npm-Bundle-Pfade, sauberes `npm ls --all`); läuft im Job `release toolchain` der PR- und Staging-CI |
| `src/Reporter/Reporter.csproj` | MSBuild-Projekt | `TargetFrameworks` konditional über `IncludeIosTarget` (Default `true` auf Windows) und `IncludeAndroidTarget` (Default `false`) |

## Abhängigkeiten

- **GitHub Actions** (`ubuntu-latest`, `windows-latest`, `xcode-27`): Ausführungsumgebung; iOS-Packaging benötigt zwingend das arm64-Image `xcode-27` — das einzige GitHub-Image mit Xcode 27.x (27.0/27.1/27.2). Das gepinnte `Microsoft.iOS.Sdk`-Pack (`27.2.11039`) verlangt exakt Xcode 27.2; die Action aktiviert `/Applications/Xcode_27.2.app` über `DEVELOPER_DIR` (Input `xcode-path`) und verifiziert das Build-SDK der erzeugten `.ipa` (`DTSDKName` ≥ `iphoneos27`, Apple ITMS-90725). Alle externen `uses:`-Referenzen sind auf Commit-SHAs gepinnt (`uses: <owner>/<repo>@<sha> # vN`); der `github-actions`-Eintrag in `dependabot.yml` aktualisiert die Pins wöchentlich.
- **GitHub Releases & Pull Requests API** via `gh` CLI (`GH_TOKEN` = `github.token`): Release-Erzeugung/-Upload, Asset-Vollständigkeitsprüfung (paginierte Listenabfrage), PR-/Label-Verwaltung. Erforderliche Permissions stehen in den Workflows (`contents`/`pull-requests`/`issues`/`checks`).
- **semantic-release** (npm, `npx`/`npm run release`): Versionsermittlung per Dry-Run (`--branches staging` bzw. Default `main`) und Tag-/Release-Erzeugung im automatischen Pfad; Commit-Analyse über Preset `conventionalcommits`.
- **.NET SDK 11.0.x + MAUI-Workloads** (`dotnet workload restore Reporter.sln`): Build, Tests und `dotnet publish` pro Zielplattform; die TFM-Auswahl läuft über die Schalter `IncludeIosTarget`/`IncludeAndroidTarget`.
- **Git-Tags** als Versionsgedächtnis: RC-Zählung über `git tag --list "v<version>-rc.*"`; stabile Tags `vX.Y.Z` werden von semantic-release bzw. `gh release create` angelegt und müssen per Backmerge auf `staging` erreichbar bleiben.

## Datenfluss

1. **Version:** Conventional-Commit-Historie → `semantic-release --dry-run` → `version`/`rc_version`/`rc_tag` (staging) bzw. `version`/`tag`/`release_action` (main).
2. **Artefakte:** `dotnet publish` pro Plattform-Job → `actions/upload-artifact` (`release-win-x64`, `release-android`, `release-ios`) → `actions/download-artifact` (`pattern: release-*`, `merge-multiple`) im Aggregations-Job.
3. **Asset-Liste:** `vars.IOS_SIGNING_ENABLED` → `release-assets.mjs` → `GITHUB_ENV` (`RELEASE_ASSETS`, `RELEASE_ASSET_PATHS`, `RELEASE_ASSET_FILES`) → `create-update-manifest.mjs`, `gh release …` und `release.config.js` konsumieren dieselbe Liste.
4. **Manifest:** `create-update-manifest.mjs` liest die Artefaktdateien, berechnet `sha256`/`sizeBytes` und schreibt `update.json` mit Download-URLs `https://github.com/<repo>/releases/download/<tag>/<asset>`.
5. **Release:** Aggregations-Job → `gh release create --prerelease` (staging) bzw. `npm run release` / `gh release create` / `gh release upload --clobber` (main).

## Diagramm

```mermaid
graph TD
    subgraph Staging-Pfad
        S1[staging-ci.yml] --> S2[detect-backmerge]
        S2 --> S3[static checks / build & test / release toolchain]
        S3 --> S4[version: semantic-release Dry-Run]
        S4 --> S5[package-windows / package-android / package-ios]
        S5 --> S6[prerelease: release-assets.mjs + create-update-manifest.mjs]
        S6 --> S7[(GitHub Pre-Release vX.Y.Z-rc.N)]
        S6 --> S8[staging-to-main-promotion.yml: Draft-PR]
    end
    subgraph Main-Pfad
        M1[release.yml] --> M2[resolve-release-version.mjs]
        M2 --> M3[release gate: dotnet test]
        M3 --> M4[package-*-Jobs ggf. mit checkout-release-tag]
        M4 --> M5[publish: Manifest + Release]
        M5 --> M6[(GitHub Release vX.Y.Z)]
        M7[sync-staging-with-main.yml] --> M8[Backmerge-PR main→staging]
    end
    S8 -. Merge durch Maintainer .-> M1
    M6 -. Push auf main .-> M7
    M8 -. Merge .-> S1
```

## Skalierung und Zuverlässigkeit

- **Idempotenz:** `resolve-release-version.mjs` erkennt vollständige Releases (`release_action: none`) und unvollständige (`upload-existing` inkl. `--clobber`-Upload); Labels und PRs werden per `--force`/Existenzprüfung nicht doppelt angelegt.
- **Parallelität:** Die drei `package-*`-Jobs laufen parallel auf getrennten Runnern; `concurrency`-Gruppen verhindern gleichzeitige `staging-ci`-/`release`-Läufe.
- **Fehlertoleranz:** Ein übersprungener `package-ios`-Job blockiert die Aggregation nicht (`!failure() && !cancelled()`); `cancel-in-progress: false` beim Release verhindert halb veröffentlichte Releases durch Abbruch.
- **Repair-Pfad:** `checkout-release-tag` baut Ersatz-Artefakte exakt aus dem getaggten Commit — kein Re-Tag nötig.
