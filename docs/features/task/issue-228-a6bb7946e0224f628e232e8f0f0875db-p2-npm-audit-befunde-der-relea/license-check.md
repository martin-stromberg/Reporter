# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: PolyForm Noncommercial License 1.0.0 (Quelle: `LICENSE` im Repo-Root sowie `"license": "PolyForm-Noncommercial-1.0.0"` in `package.json`)
- Vertriebsmodell: Open-Source-Release unter nicht-kommerzieller Lizenz (Quelle: `LICENSE`); die npm-Abhängigkeiten sind ausschließlich `devDependencies` der Release-Toolchain (semantic-release) und werden **nicht** mit dem ausgelieferten Produkt (.NET-MAUI-App) weitergegeben — sie laufen nur in der CI.

## Abhängigkeiten

### Änderungen in diesem Branch (package.json / package-lock.json)

Die Änderung des Branches besteht darin, das upstream-Paket `@semantic-release/npm` durch einen repositoryeigenen Fail-Fast-Shim zu ersetzen (`file:stubs/semantic-release-npm`, abgesichert über die npm-`overrides`-Klausel). Dadurch fallen **185 Pakete** aus dem Lockfile heraus (gesamte `npm`/`tar`/`glob`/`minimatch`-Dependency-Chain inkl. `@actions/*`, `@pnpm/*`, `execa`, `fs-extra` usw.). **Es kommt keine einzige neue externe Abhängigkeit hinzu.**

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| `@semantic-release/npm` → `stubs/semantic-release-npm` (Shim) | 14.0.0-beta.2 | Ja — neu (als `file:`-Referenz auf internen Stub) | PolyForm-Noncommercial-1.0.0 | Projektintern, gleiche Lizenz wie das Projekt | Unauffällig — der Shim ist repositoryeigener Code (`stubs/semantic-release-npm/index.js`, deklariert `"license": "PolyForm-Noncommercial-1.0.0"` und `"private": true`), wird nicht publiziert und steht unter derselben Lizenz wie das Projekt selbst. Es handelt sich ausdrücklich **nicht** um das upstream-Paket. |
| 185 entfernte Pakete (u. a. `npm`, `tar`, `glob`, `minimatch`-Chain) | — | Ja — entfernt | — | — | Unauffällig — Entfernung von Abhängigkeiten ist lizenzseitig nie ein Problem. |

### Verbleibende Abhängigkeiten nach der Änderung (inventarisiert aus package-lock.json)

Direkte devDependencies: `@semantic-release/commit-analyzer` 13.0.1, `@semantic-release/github` 12.0.9, `@semantic-release/release-notes-generator` 14.1.1, `conventional-changelog-conventionalcommits` 9.3.1, `semantic-release` 26.0.1 — alle MIT-lizenziert, alle unverändert gegenüber dem Basisbranch.

Lizenzverteilung aller verbleibenden Lockfile-Einträge (inkl. transitiver):

| Lizenz | Anzahl | Kategorie | Bewertung |
|--------|--------|-----------|-----------|
| MIT | 236 | Permissiv | Unauffällig |
| ISC | 24 | Permissiv | Unauffällig |
| Apache-2.0 | 6 | Permissiv | Unauffällig |
| BSD-2-Clause / BSD-3-Clause | 3 / 3 | Permissiv | Unauffällig |
| BlueOak-1.0.0 (`lru-cache` 11.5.3, `graceful-fs` 4.2.12) | 2 | Permissiv (MIT-äquivalente Modelllizenz) | Unauffällig |
| (MIT OR CC0-1.0) (`type-fest`) | 2 | Permissiv (Doppellizenz, MIT wählbar) | Unauffällig |
| CC0-1.0 (`spdx-license-ids` 3.0.23) | 1 | Public-Domain-äquivalent | Unauffällig |
| CC-BY-3.0 (`spdx-exceptions` 2.5.0) | 1 | Permissiv mit Namensnennung; betrifft nur eine SPDX-Datenliste, keine Software im engeren Sinn, und nur in der CI-Toolchain | Unauffällig |
| PSF-2.0 (`argparse` 3.0.4) | 1 | Permissiv (Python Software Foundation License) | Unauffällig |
| PolyForm-Noncommercial-1.0.0 (`stubs/semantic-release-npm`) | 1 | Projektintern, identisch mit Projektlizenz | Unauffällig |

Keine Copyleft-Lizenzen (GPL/LGPL/MPL/AGPL) in keiner verbleibenden Abhängigkeit vorhanden. Da sämtliche npm-Pakete reine Build-/CI-Werkzeuge sind und nicht in das ausgelieferte Produkt eingehen, wären sie selbst bei schwachem Copyleft unkritisch — dieser Fall liegt jedoch gar nicht vor.

### NuGet / .NET

Keine Änderungen an `*.csproj`, `Directory.Packages.props` oder `packages.config` in diesem Branch — die .NET-Abhängigkeiten sind vom Branch unberührt.

## Unstimmigkeiten

Keine.

## Einschränkungen der Prüfung

- Der Lockfile-Eintrag `node_modules/@semantic-release/npm` trägt keine eigene Lizenzmetadaten, weil npm `file:`-Verknüpfungen als Link-Eintrag abbildet; die eigentliche Lizenzangabe steht im verknüpften Verzeichnis `stubs/semantic-release-npm/package.json` (PolyForm-Noncommercial-1.0.0) und wurde daraus entnommen.
- Die Lizenzinventur der verbleibenden Pakete basiert auf den `license`-Feldern in `package-lock.json` (281 Einträge). Pakete ohne maschinenlesbares Lizenzfeld gab es außer dem genannten Link-Eintrag keine; eine stichprobenartige Prüfung einzelner `LICENSE`-Dateien in `node_modules` wurde nicht durchgeführt, da alle betroffenen Pakete unverändert aus dem Basisbranch stammen und nicht Gegenstand dieses Branches sind.
