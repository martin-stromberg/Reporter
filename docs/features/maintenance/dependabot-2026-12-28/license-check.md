<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Lizenzprüfung der Abhängigkeiten

## unbewiesen

Die Lizenzhinweise in tatsächlich ausgelieferten Binärartefakten wurden nicht geprüft. Unveränderte Bestandsabhängigkeiten, der vollständige transitive NuGet-Graph und in Actions eingebettete Drittanbieterpakete wurden nicht erneut inventarisiert. Builds, Restore, Funktionstests und statische Checks gehören zur separaten Abnahme.

## kaputt

Keine Lizenzinkompatibilität in den unten einzeln geprüften Änderungen festgestellt.

## unbekannt

Keine unbekannte Lizenz unter den geprüften Zielständen. Außerhalb der angegebenen Reichweite wird keine Vollständigkeit des gesamten Produkt-Lizenzinventars behauptet.

## Ergebnis

**Status:** Keine Unstimmigkeiten

Der Status gilt für die geänderten direkten Abhängigkeiten, sämtliche neu hinzugekommenen oder metadatengeänderten npm-Lockeinträge und die beiden geänderten Action-Pins. Die ermittelten Drittanbieterlizenzen erlauben die Verwendung im PolyForm-Projekt bei Erfüllung ihrer Hinweis- und Weitergabepflichten. Das eigene npm-Shim behält seine Projektlizenz.

## Prüfbasis und Snapshot

| Snapshot | Anwendung / Stand | Umgebung und Konfiguration | Dienste / Daten / Rolle | Reichweite / Referenz |
|---|---|---|---|---|
| LICENSE-20261228 | HEAD d244ffa385eb0c85f51663835ffb560b2db43564; Basis origin/staging ef430f4612838ce332788f6a7fc0eb35f7125d44 | Windows/PowerShell; lokal vorhandenes package-lock.json, node_modules und NuGet-Cache; Node v24.15.0 zum Lesen von JSON | GitHub Contents API ausschließlich lesend; keine Produktdaten; Reviewerrolle | Laut Umgebungsbeschreibung der Entwicklungsmaschine r1, am 2026-12-28 durch den Orchestrator geprüft. Keine Laufzeit-/Produktionsabnahme. |

Alle folgenden Bewertungsnachweise gehören zu LICENSE-20261228. AGENTS.md, Lifecycle-Lizenzprüfanweisung und Betriebsvertrag wurden vollständig gelesen; das bestehende Featuremuster unter docs/features/task/issue-226-07bffaf38ccd43af9996e4d818b9cab8-p1-http-feeds-unter-ios-sicher/license-check.md wurde gelesen und um die Pflichtabschnitte ergänzt. Stufe 3: einmalige statische Prüfung von Abhängigkeitsmetadaten, ohne Dienstbetrieb; Kettenmatrix, Fehler-Injektionen, Kalenderzeit-Gatter und Sonde sind nicht anwendbar.

## Projektlizenz und Vertriebsmodell

- Projektlizenz: PolyForm Noncommercial License 1.0.0, selbst gelesen in LICENSE sowie package.json und stubs/semantic-release-npm/package.json.
- Vertriebsmodell: Weitergabe von App-/Plattformartefakten über Releases, nichtkommerzielle Projektlizenz mit separater kommerzieller Lizenzmöglichkeit. Quellen: README.md, insbesondere Release-Management und Lizenz; .github/workflows/release.yml. Kein neu eingeführtes SaaS-Modell.
- MIT, ISC, BSD-2-Clause, Apache-2.0 und BlueOak-1.0.0 sind hier permissiv; CC0-1.0 begründet ebenfalls keine Copyleft-Pflicht. Bei (MIT OR CC0-1.0) genügt die MIT-Alternative. Lizenz-/Copyright- und gegebenenfalls NOTICE-Pflichten bleiben bestehen; die Projektlizenz ersetzt die Drittanbieterlizenzen nicht.

## Abhängigkeiten

### npm: vollständiger geänderter Lockgraph

Selbst ausgeführter Vergleich aller packages-Einträge aus git show ef430f4:package-lock.json mit dem aktuellen Lockfile, einschließlich Metadatenänderungen bei unveränderter Version. Für sämtliche 45 betroffenen Drittanbieter-Pfade stimmen version und license im installierten package.json mit dem Lockfile überein. Quelle je Zeile: package-lock.json → packages[Pfad] sowie Pfad/package.json; Pfade sind zur eindeutigen Zuordnung auch bei verschachtelten Kopien angegeben. Die fünf direkten npm-Zielstände sind darin enthalten. Entfernte Einträge führen keine neue Lizenz ein.

| Paketpfad | Zielversion | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| node_modules/@babel/code-frame | 7.29.20 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@babel/helper-validator-identifier | 7.29.20 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@conventional-changelog/template | 1.4.2 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@octokit/endpoint | 11.0.6 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@octokit/graphql | 9.0.6 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@octokit/plugin-paginate-rest | 16.0.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@octokit/request | 10.0.19 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@semantic-release/commit-analyzer | 14.0.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@semantic-release/core | 1.0.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@semantic-release/github | 13.0.2 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@semantic-release/release-notes-generator | 15.0.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@semantic-release/release-notes-generator/node_modules/conventional-changelog-writer | 9.3.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/@simple-libs/stream-utils | 2.0.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/agent-base | 9.0.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/ansi-regex | 6.6.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/content-type | 3.1.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/conventional-changelog-angular | 9.4.3 | Ja | ISC | Permissiv | Unauffällig |
| node_modules/conventional-changelog-conventionalcommits | 10.4.3 | Ja | ISC | Permissiv | Unauffällig |
| node_modules/conventional-commits-filter | 6.0.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/conventional-commits-parser | 7.1.6 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/get-east-asian-width | 1.7.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/hosted-git-info | 10.1.1 | Ja | ISC | Permissiv | Unauffällig |
| node_modules/http-proxy-agent | 9.1.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/https-proxy-agent | 9.1.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/json-with-bigint | 3.5.14 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/lru-cache | 11.6.6 | Ja | BlueOak-1.0.0 | Permissiv | Unauffällig |
| node_modules/marked-terminal | 7.3.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/mime | 4.1.2 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/normalize-package-data | 8.0.0 | Ja | BSD-2-Clause | Permissiv | Unauffällig |
| node_modules/normalize-package-data/node_modules/hosted-git-info | 9.0.3 | Ja | ISC | Permissiv | Unauffällig |
| node_modules/p-map | 7.1.2 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/proxy-agent-negotiate | 1.1.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/read-package-up | 12.0.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/read-package-up/node_modules/type-fest | 5.10.0 | Ja | (MIT OR CC0-1.0) | Permissiv | Unauffällig |
| node_modules/read-pkg | 10.1.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/read-pkg/node_modules/type-fest | 5.10.0 | Ja | (MIT OR CC0-1.0) | Permissiv | Unauffällig |
| node_modules/semantic-release | 26.0.3 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/semver | 7.8.6 | Ja | ISC | Permissiv | Unauffällig |
| node_modules/spdx-license-ids | 3.0.24 | Ja | CC0-1.0 | Freigabe | Unauffällig |
| node_modules/undici | 8.14.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/unicorn-magic | 0.4.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/url-join | 5.2.0 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/yargs | 18.2.1 | Ja | MIT | Permissiv | Unauffällig |
| node_modules/yargs-parser | 22.0.1 | Ja | ISC | Permissiv | Unauffällig |
| node_modules/yargs/node_modules/string-width | 8.3.0 | Ja | MIT | Permissiv | Unauffällig |

Zusätzlich wurde node_modules/lru-cache/LICENSE.md vollständig gelesen: Blue Oak Model License Version 1.0.0 erlaubt die Nutzung und verlangt bei Weitergabe Lizenztext oder Lizenzlink; kein Copyleft-Konflikt. Der interne Ersatz stubs/semantic-release-npm steht auf 14.0.0 unter PolyForm-Noncommercial-1.0.0 (Lockfile und lokales Manifest). Er bezeichnet sich ausdrücklich als eigenes Fail-fast-Shim ohne npm-Publishing und ist kein neu eingeführtes Upstream-Paket.

### NuGet: geänderte direkte Zielstände

Die exakten Zielversionen wurden aus den drei geänderten csproj-Dateien geprüft; die Lizenzangaben wurden selbst aus den gleichnamigen .nuspec-Dateien des lokalen NuGet-Caches unter paketname/version gelesen. Alle fünf Angaben haben type="expression"; es wurde kein Restore durchgeführt.

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| Microsoft.EntityFrameworkCore.Design | 11.0.1 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.1 | Ja | MIT | Permissiv | Unauffällig |
| Microsoft.Data.Sqlite | 11.0.1 | Ja | MIT | Permissiv | Unauffällig |
| xunit.v3 | 4.0.4 | Ja | Apache-2.0 | Permissiv | Unauffällig |
| xunit.runner.visualstudio | 4.0.2 | Ja | Apache-2.0 | Permissiv | Unauffällig |

### GitHub Actions

LICENSE wurde über gh api repos/actions/{repository}/contents/LICENSE?ref={SHA} am exakt in den Workflows gepinnten Commit abgerufen, dekodiert und gelesen. Beide Texte erteilen die MIT-Rechte einschließlich Weitergabe mit Copyright-/Lizenzhinweis.

| Paket | Version / Commit | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| actions/setup-node | 7.2.0 / 8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce | Ja | MIT | Permissiv | Unauffällig |
| actions/upload-pages-artifact | 5.0.1 / 184611a949513b20f61dfa428290541c8711cfdf | Ja | MIT | Permissiv | Unauffällig |

Beleglinks: [setup-node LICENSE](https://github.com/actions/setup-node/blob/8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce/LICENSE), [upload-pages-artifact LICENSE](https://github.com/actions/upload-pages-artifact/blob/184611a949513b20f61dfa428290541c8711cfdf/LICENSE).

## Einschränkungen der Prüfung und Stabilitätsbilanz

Keine Rechtsberatung oder Prüfung von Marken-/Patentrechten. Die Prüfung bewertet Lizenzkompatibilität der Änderungen, nicht die Vollständigkeit von Distribution-Notices. NuGet-Transitivgraphen und Action-Bundles sind nicht vollständig aufgelöst; npm wurde anhand des vollständigen geänderten Lockgraphen geprüft. Der lokale Node-Prozess diente ausschließlich der Metadatenauswertung; seine Version ist kein Nachweis der für Release geforderten Node-Laufzeit. Der zunächst sandboxgesperrte API-Abruf gelang anschließend mit genehmigter Leseeskalation. Keine Produktdatei, Installation, Git-Referenz oder Workflow-Ausführung wurde verändert; einzig dieser Bericht wurde geschrieben. Fortbestand der App-/Release-/Testfunktion bleibt Gegenstand der separaten Tests und Run-StaticChecks.ps1-Prüfung.
