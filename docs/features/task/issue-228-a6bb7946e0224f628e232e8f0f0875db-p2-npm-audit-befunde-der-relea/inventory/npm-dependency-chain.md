<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# npm-Dependency- und Audit-Befunde

Dieses Detaildokument beschreibt den Ist-Zustand der npm-Abhängigkeiten und der Audit-Befunde auf Commit `41201433d39bdef468e1418b6465ef4013c86b25`. Es enthält keine Umsetzungsentscheidung.

## Reproduzierte Befundlage

Der Gate-Befehl wurde lokal exakt wie in CI ausgeführt:

```bash
npm audit --package-lock-only --audit-level=high
```

Ergebnis: **Exit-Code 1, 16 vulnerabilities (14 moderate, 2 high)**. Vollständige Ausgabe: [test-results/npm-audit-high.txt](test-results/npm-audit-high.txt), maschinenlesbares Ergebnis: [test-results/npm-audit.json](test-results/npm-audit.json).

Auswertung des JSON-Reports:

- `dependencies.total`: 465, davon `dev`: 465, `prod`: 1 (nur das Wurzelpaket), `optional`: 4.
- Severity-Zählung: `high`: 2, `moderate`: 14, `critical`/`low`/`info`: 0.
- High-Einträge: `npm` (`7.21.0 - 8.5.4 || 8.19.0 - 8.19.2 || >=9.0.0-pre.0`) und `tar` (`<=8.0.1`).
- Moderate Stamm- oder Ausbreitungseinträge: u. a. `glob` (`<=14.0.5`), `minimatch` (`7.0.0 - 11.0.7`), `@semantic-release/npm`, `@semantic-release/github`, `semantic-release` sowie npm-interne Pakete wie `@npmcli/arborist`, `libnpmdiff`, `libnpmexec`, `libnpmfund`, `libnpmpack` und `tuf-js`.

Ein Vergleichslauf ohne Entwicklungsabhängigkeiten:

```bash
npm audit --package-lock-only --omit=dev --audit-level=high
```

endet mit **Exit-Code 0 / `found 0 vulnerabilities`** ([test-results/npm-audit-omit-dev.txt](test-results/npm-audit-omit-dev.txt)). Das bestätigt: Alle relevanten npm-Befunde liegen ausschließlich in den `devDependencies` der Release-Toolchain. Zugleich ist `--omit=dev` als Gate keine fachlich passende Lösung, weil genau diese Toolchain den Release-Prozess betrifft; diese Regel ist bereits in `docs/help/release-management/business-rules.md:117-118` dokumentiert.

## Historischer Vergleich vor/nach dem semantic-release-Update

Zur Frage, ob die Befundkette durch das letzte semantic-release-Update neu entstand, wurden historische `package.json`/`package-lock.json`-Paare in temporäre Verzeichnisse kopiert und dort mit derselben aktuellen Advisory-Datenbank auditiert. Das Repository wurde nicht verändert; vollständiger Nachweis: [test-results/npm-audit-history-probe.txt](test-results/npm-audit-history-probe.txt).

Belegte Momentaufnahmen:

| Commit | Rolle | zentrale Lockfile-Versionen | Audit mit aktueller Advisory-Datenbank |
|--------|-------|-----------------------------|------------------------------------------|
| `2f17049` | vor dem Update auf semantic-release 26 | `semantic-release@25.0.9` → `@semantic-release/npm@13.2.0` → `npm@11.21.2`; npm-Bundle weiterhin `tar@7.5.22`, `glob@13.0.6`, `minimatch@10.2.5`; zusätzlich `cross-spawn@7.0.6` | `24 vulnerabilities (21 moderate, 2 high, 1 critical)` |
| `db72e70` | unmittelbares semantic-release-Update auf `26.0.1` | `semantic-release@26.0.1` → `@semantic-release/npm@14.0.0-beta.2` → `npm@12.2.3`; npm-Bundle unverändert `tar@7.5.22`, `glob@13.0.6`, `minimatch@10.2.5`; noch `cross-spawn@7.0.6` | `17 vulnerabilities (14 moderate, 2 high, 1 critical)` |
| `c4e9c3f` | nach dem cross-spawn-Fix aus #224 | gleiche semantic-release/npm-Bundle-Kette, aber `cross-spawn@7.1.2` | `16 vulnerabilities (14 moderate, 2 high)` |

Bestandsfeststellung: Die vulnerable `@semantic-release/npm` → `npm` → gebündelte `tar`/`glob`/`minimatch`-Kette existierte bereits vor dem Update auf semantic-release 26. Das Update änderte die konkreten Versionen (`13.2.0`/`npm@11.21.2` zu `14.0.0-beta.2`/`npm@12.2.3`), führte die Kette aber nicht erstmals ein. Der Rückgang der Gesamtzahl von 24 auf 17 bzw. 16 betrifft v. a. andere, parallel bereinigte Befunde bzw. den späteren cross-spawn-Fix und ist nicht als Sicherheitsverbesserung der npm-Bundle-Kette zu lesen.

Einschränkung der Aussage: `npm audit` verwendet die **aktuelle** Advisory-Datenbank. Die historischen Snapshots belegen daher, dass die Lockfile-Graphen schon vor dem Update verwundbare Paketversionen enthielten; sie belegen nicht, zu welchem Datum die einzelnen Advisories erstmals publiziert oder vom damaligen Wochenscan erkannt wurden.

## Konkrete Dependency-Kette

`npm ls @semantic-release/npm npm tar minimatch glob --package-lock-only --all` endet mit Exit-Code 0 und zeigt folgende tragende Kette ([test-results/npm-ls-release-chain.txt](test-results/npm-ls-release-chain.txt), Zeilen 3-33):

```text
semantic-release@26.0.1
└── @semantic-release/npm@14.0.0-beta.2
    └── npm@12.2.3
        ├── glob@13.0.6
        ├── minimatch@10.2.5
        └── tar@7.5.22
```

Lockfile-Nachweise:

- `package-lock.json:4996-5028`: `semantic-release@26.0.1` deklariert `@semantic-release/npm` mit Range `^14.0.0-beta.2` als direkte dependency; `engines.node` ist `>=26.13`.
- `package-lock.json:664-692`: `@semantic-release/npm@14.0.0-beta.2` deklariert `npm` mit Range `^12.2.1`.
- `package-lock.json:2568` und folgende: `npm@12.2.3` ist als Paket mit `bundleDependencies` eingebettet.
- `package-lock.json:4395-4410`: `node_modules/npm/node_modules/tar` hat Version `7.5.22` und `inBundle: true`.
- `package-lock.json:3434-3447`: `node_modules/npm/node_modules/glob` hat Version `13.0.6` und `inBundle: true`.
- `package-lock.json:3774-3786`: `node_modules/npm/node_modules/minimatch` hat Version `10.2.5` und `inBundle: true`.

Wichtig: Die verwundbare Kette entsteht bereits durch `npm ci` bzw. das Lockfile. Sie hängt nicht davon ab, ob `@semantic-release/npm` später als Release-Plugin geladen wird. Die Laufzeitfrage ist separat in [semantic-release-plugin-loading.md](semantic-release-plugin-loading.md) dokumentiert.

## Advisory-Zuordnung

Die im Audit-Text sichtbaren zentralen Advisory-Gruppen sind:

| Paket | Installierte Version / betroffener Range | Severity | Advisory-Gruppe |
|------|-------------------------------------------|----------|-----------------|
| `tar` | `7.5.22`, betroffen `<=8.0.1` | high | 21 einzelne node-tar-Advisories im Report; Beispiele: `GHSA-mpg7-vg3p-wc3m` (PAX-Newline-Injection mit npm-postinstall-RCE-Bezug auf Windows), `GHSA-mhqm-9wj8-w7r4`, `GHSA-25mm-r35j-6hgm` |
| `npm` | `12.2.3`, betroffen u. a. `>=9.0.0-pre.0` | high | aggregierter npm-Paketbefund wegen verwundbarer gebündelter Abhängigkeiten (`@npmcli/arborist`, `@npmcli/map-workspaces`, `glob`, `libnpmdiff` usw.) |
| `glob` | `13.0.6`, betroffen `<=14.0.5` | moderate | `GHSA-3g3m-2fjr-6pw4`, `GHSA-qxr8-q827-836c`, `GHSA-c6wh-w8c3-cv3g`; zusätzlich Abhängigkeit von vulnerablem `minimatch` |
| `minimatch` | `10.2.5`, betroffen `7.0.0 - 11.0.7` | moderate | `GHSA-g3hv-75wg-m249`, `GHSA-c859-jr93-m5j4` |

Der Textreport endet mit dem Hinweis `fix available via npm audit fix --force` und zugleich `Will install semantic-release@21.1.2, which is a breaking change` ([test-results/npm-audit-high.txt](test-results/npm-audit-high.txt), Ende). Ein Force-Fix ist damit bereits im Ist-Zustand als Breaking-Downgrade-Pfad erkennbar und durch die Anforderung ausgeschlossen.

## Upstream- und Versionsbefunde

Live-Registry-Abfragen vom 07.12.2026 sind in folgenden Nachweisen gespeichert:

- [test-results/upstream-versions.txt](test-results/upstream-versions.txt)
- [test-results/npm-upstream-metadata.txt](test-results/npm-upstream-metadata.txt)
- [test-results/npm-release-plugin-upstream-metadata.txt](test-results/npm-release-plugin-upstream-metadata.txt)
- [test-results/npm-version-dependency-matrix.txt](test-results/npm-version-dependency-matrix.txt)
- [test-results/semantic-release-version-matrix.txt](test-results/semantic-release-version-matrix.txt)
- [test-results/npm-dist-tags.txt](test-results/npm-dist-tags.txt)

Zentrale Ist-Feststellungen:

1. `semantic-release` ist bereits auf dem npm-`latest`-Stand `26.0.1`; `beta` ist `26.0.2-beta.1`. Die Abhängigkeit auf `@semantic-release/npm` bleibt auch dort erkennbar im gleichen Major-/Beta-Strukturzusammenhang.
2. `@semantic-release/npm` hat `latest` `13.2.0` und `beta` `14.0.0-beta.3`. Das installierte `14.0.0-beta.2` kommt transitiv aus `semantic-release@26.0.1`; es ist keine direkte `package.json`-Abhängigkeit dieses Repositories.
3. `@semantic-release/npm@13.2.0` deklariert `npm ^11.6.2`; `@semantic-release/npm@14.0.0-beta.2` und `beta.3` deklarieren `npm ^12.2.1`.
4. `npm@12.2.3` ist das aktuelle `latest`-Release und deklariert dennoch `tar ^7.5.22`, `glob ^13.0.6`, `minimatch ^10.2.5`. Auch `npm@11.10.0` deklariert `tar ^7.5.7`, `glob ^13.0.2`, `minimatch ^10.1.1`; die tar-Range bleibt damit unter der betroffenen Obergrenze `<=8.0.1`.
5. Die Einzelpakete haben upstream neuere Hauptlinien: `tar@8.1.4`, `glob@15.0.2`, `minimatch@11.0.10`. Diese werden jedoch nicht automatisch in der npm-Bundle-Kette verwendet, weil `npm` seine Abhängigkeiten mit Major-gebundenen Ranges bündelt.
6. `semantic-release@21.1.2` würde auf `@semantic-release/npm ^10.0.2` verweisen; `@semantic-release/npm@10.0.6` deklariert `npm ^9.5.0`. Das ist kein verifizierter sicherer Zielzustand und zugleich ein ausdrücklich untersagtes Breaking Downgrade.

Daraus folgt als reine Bestandsfeststellung: Zum Untersuchungszeitpunkt ist **kein einfacher, bereits verfügbarer Upstream-Updatepfad** erkennbar, der die npm-Bundle-Kette durch bloßes Anheben der vorhandenen Top-Level-Versionen vollständig aus dem Lockfile entfernt.

## Direkte Repository-Abhängigkeiten

`package.json` enthält nur fünf npm-`devDependencies`:

- `@semantic-release/commit-analyzer` `13.0.1`
- `@semantic-release/github` `12.0.9`
- `@semantic-release/release-notes-generator` `14.1.1`
- `conventional-changelog-conventionalcommits` `9.3.1`
- `semantic-release` `26.0.1`

`@semantic-release/npm`, `npm`, `tar`, `glob` und `minimatch` sind nicht direkt deklariert. Es existieren im Repository auch keine eigenen Source-Referenzen auf `@semantic-release/npm` oder das npm-Package als Bibliothek; eine Suche über `scripts`, `release.config.js`, `package.json`, `.github/workflows` und `.github/actions` nach `@semantic-release/npm`, `require("npm")`, `from "npm"` oder direkten npm-`execa`/`spawnSync`-Aufrufen lieferte keine Treffer.

## Temporäre Override-Sonde (kein Repository-Eingriff)

Zusätzlich wurde in einem temporären Verzeichnis eine minimale `package.json` mit `semantic-release@26.0.1` und Overrides auf `@semantic-release/npm@13.2.0`, `npm@11.10.0`, `tar@8.1.4`, `glob@15.0.2` und `minimatch@11.0.10` per `npm install --package-lock-only --ignore-scripts` geprüft. Das Repository selbst wurde nicht verändert; Nachweis: [test-results/npm-overrides-probe.txt](test-results/npm-overrides-probe.txt).

Beobachtungen:

- Die Overrides auf `@semantic-release/npm` und `npm` greifen grundsätzlich (`@semantic-release/npm@13.2.0`, `npm@11.10.0 overridden`).
- Die Overrides auf `tar`, `glob` und `minimatch` greifen **nicht** in die innerhalb des npm-Pakets gebündelten Abhängigkeiten: `node_modules/npm/node_modules/tar` bleibt `7.5.7` mit `inBundle: true`, `glob` bleibt `13.0.2`, `minimatch` bleibt `10.1.2`; separate Root-Einträge für die Zielversionen entstehen nicht.
- Die Probe erzeugt weiterhin Audit-Befunde (`14 vulnerabilities (7 moderate, 6 high, 1 critical)` im Probe-Report). Die höhere critical/high-Zahl gegenüber dem Repository-Stand ist allein als Sonderbefund dieser künstlichen npm-11-Override-Kombination zu lesen, nicht als Repository-Baseline.
- Der lokale Lauf zeigte erwartungsgemäß `EBADENGINE`-Warnungen, weil Node 24 statt der von semantic-release geforderten >=26.13 verwendet wurde; die Lockfile-Auflösung selbst lief dennoch durch.

Damit ist im Bestand zusätzlich belegt: Ein naiver npm-`overrides`-Ansatz auf die Einzelpakete `tar`/`glob`/`minimatch` erreicht die vulnerable `npm`-Bundle-Kette nicht.

Ergänzend wurden zwei weitergehende, ausdrücklich als Sonden gekennzeichnete Stub-Experimente mit einem leeren lokalen `file:`-Paket für `@semantic-release/npm` durchgeführt:

- Ein naiver Override nur mit `file:./stubs/semantic-release-npm` entfernte zwar `node_modules/npm`, erzeugte aber eine invalide Auflösung (`npm ls` Exit 1, `ELSPROBLEMS`/`invalid`) und ist damit mechanisch unbrauchbar ([test-results/npm-stub-override-probe.txt](test-results/npm-stub-override-probe.txt)).
- Eine korrigierte Sonde mit direktem Root-`file:`-Eintrag plus Override `"@semantic-release/npm": "$@semantic-release/npm"` erzeugte dagegen einen konsistenten temporären Baum: `npm ls` Exit 0, `node_modules/npm` nicht vorhanden, `npm audit --package-lock-only --audit-level=high` Exit 0 / `found 0 vulnerabilities` ([test-results/npm-stub-root-override-probe.txt](test-results/npm-stub-root-override-probe.txt)).

Die korrigierte Sonde belegt damit als reine Machbarkeitsfeststellung: Die vulnerable Kette kann aus dem installierten npm-Graph verschwinden, wenn die harte `@semantic-release/npm`-Dependency durch ein repositoryeigenes Ersatzpaket ersetzt wird. Sie ist **kein** belastbarer Remediationsnachweis und keine Empfehlung: Der verwendete Stub war leer und semantisch nicht äquivalent, würde bei versehentlicher Plugin-Aktivierung versagen und müsste in einer echten Umsetzung separat abgesichert, dokumentiert und gegen unbeabsichtigte Plugin-Nutzung beherrscht werden.

## Einordnung ohne Umsetzungsentscheidung

- Der Scan untersucht mit `--package-lock-only` den deklarierten Lockfile-Graph; ein vorhandenes `node_modules` ist nicht erforderlich.
- Die Kette wird bei jedem `npm ci` in den Release-/Version-Jobs installiert, auch wenn das npm-Plugin zur Laufzeit nicht geladen wird.
- Die moderate Schwere allein blockiert nicht: Das Gate verwendet bewusst `--audit-level=high`. Weil `npm` und `tar` high sind, schlagen alle Consumer des Security-Scan-Composite dennoch fehl.
- Ob und wie die Kette zur Release-Laufzeit initialisiert oder ausgeführt wird, ist eine getrennte Frage und in [semantic-release-plugin-loading.md](semantic-release-plugin-loading.md) belegt.
