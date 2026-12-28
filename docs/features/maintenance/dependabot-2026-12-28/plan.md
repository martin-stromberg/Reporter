<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Umsetzungsplan: Dependabot-Wartung nach PR #236

## unbewiesen

Die gemeinsame Installation und Kompatibilität der zwölf Updates, lokale Checks, Lizenzprüfung, unabhängiges Code-Review, finale PR-CI und erfolgreicher Integrationsmerge sind noch nicht ausgeführt. Die bisherigen Inventarstände ersetzen keine Testnachweise.

## kaputt

Keine bestätigten Defekte aus der Bestandsaufnahme; mögliche Merge-, Lockfile- und Major-Kompatibilitätsprobleme sind erst in der Implementierung prüfbar.

## unbekannt

Der zum Integrationszeitpunkt aktuelle Remote-Stand, konkrete Paket-Peer-Konflikte und Testergebnisse sind noch zu ermitteln. Die Abnahme erfasst die tatsächlich verwendeten Laufzeitversionen.

## Übersicht

Die zwölf Dependabot-PRs werden auf dem neuesten `origin/staging` im bestehenden Zweig `maintenance/dependabot-2026-12-28` zusammengeführt. Drei Bereiche werden gemeinsam geprüft: Node-/GitHub-Automatisierung, xUnit-Testabhängigkeiten und EF-Core-/SQLite-Abhängigkeiten. PR #236 ist mit `ef430f4612838ce332788f6a7fc0eb35f7125d44` bereits integriert.

Strukturquellen: `AGENTS.md`, `CONTRIBUTING.md`, `README.md`, die bestehende `todo.md` sowie das Wartungs-/Feature-Muster unter `docs/features/task/issue-226-07bffaf38ccd43af9996e4d818b9cab8-p1-http-feeds-unter-ios-sicher/`. Eingaben sind `requirement.md` und `inventory.md`; verlinkte Inventardetaildateien oder eine Querschnittsliste bestehen nicht. Artefakte bleiben im vorhandenen Feature-Verzeichnis; es entsteht kein paralleler Aufgabenordner.

## Systemform und Pflichtstufe

**Feature: technische Dependencywartung, Stufe 3.** Umgebungs-Gate: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r1, am 2026-12-28 vom Orchestrator vollständig geprüft; diese Prüfung wurde für die delegierte Planung übergeben. Inhalte und Zugänge werden nicht ins Repository übernommen.

| Dienstkriterium | Bewertung | Begründung |
|---|---|---|
| Dauerbetrieb / eigenständige Ereignisreaktion | Nein | Aktualisiert werden Bibliotheken und endliche Build-/Test-/Release-Werkzeugläufe; kein neuer dauerhaft betriebener Prozess. |
| Zeitliche / umgebungsbedingte Korrektheit | Nein | Engine- und Paketkompatibilität werden geprüft; es wird kein neuer Claim zu Token-Ablauf, Drift oder langfristiger Degradation eingeführt. |
| Wiederanlauf nach Prozess-/Wirt-/Netzausfall | Nein | Ein unterbrochener Wartungscheck wird nach Zustandsprüfung erneut gestartet; es entsteht kein Dienst mit persistenter Wiederaufsetzgarantie. |
| Mehrgliedrige Kette über Systemgrenzen | Ja | Lokale Integration, Remote-CI und GitHub-Merge führen gemeinsam zum sichtbaren Wartungsergebnis. |

Mit einem Ja und dem ausdrücklich nicht dienstförmigen Build-/Testwerkzeug-Scope sind Dienst-Kettenmatrix, Fehler-Injektionen, Kalenderzeit-Gatter und neue Sonden/Alarmierung nicht anwendbar; die fachliche Abnahme der geänderten Werkzeug- und Datenpfade bleibt Pflicht. Bei Scope-Änderung und Abnahme wird diese Einstufung erneut geprüft.

## Scope-Klärung

| Feld | Festlegung |
|---|---|
| Verarbeitungseinheit | PRs #237, #238, #239, #241, #242, #243, #246, #247, #248, #250, #251, #252 einschließlich notwendiger Integrations- und Kompatibilitätskorrekturen. |
| Auslösende Ereignisse | Nutzerauftrag nach Merge von #236; Aktualisierung des Wartungszweigs auf den aktuellen `origin/staging`. |
| Erwartete Wirkung | Ein geprüfter gemeinsamer Wartungs-PR ist in `staging` gemergt; danach sind die zwölf Original-PRs nachvollziehbar abgeschlossen. |
| Fehlende Objekte | Vorhandenen Wartungszweig wiederverwenden; fehlenden Remotezweig/Integrations-PR erstellen; Original-PRs samt Heads neu abrufen; fehlende Installationsverzeichnisse reproduzierbar installieren; Testdatenbanken isoliert erzeugen und nach Tests bereinigen. Fehlende Zugänge/SDKs als Blocker mit konkretem Ersatzweg dokumentieren. |

### Scope-Ausschlüsse

Keine zusätzlichen Einschränkungen gegenüber dem Nutzerauftrag. Die Anforderung umfasst die zwölf Dependabot-Updates und deren notwendige Korrekturen, keine eigenständige Produkt-/UI-Erweiterung oder Infrastrukturarbeit. Der getrennte `main`-Promotion-PR #235 gehört nicht zu diesem Auftrag und bleibt unberührt. Konsolidierung, Konfliktbehebung, Checks und Merges sind autorisiert.

## Designentscheidungen

| Bereich | Ansatz | Begründung |
|---|---|---|
| Integration | Originale Dependabot-Heads nach Möglichkeit per Merge mit ihren Commit-SHAs erhalten; Änderungen fachlich in drei Bereichen prüfen. | Erlaubt Rückverfolgbarkeit und erleichtert das Abschließen der Original-PRs nach dem Gruppenmerge. |
| npm-Lockfile | Gemeinsames Zielmanifest herstellen und bei Konflikten mit kompatiblem npm per `npm install` einen konsistenten Graphen erzeugen; anschließend `npm ci`. | Konfliktmarkierungen oder blind kombinierte Lockfile-Fragmente beweisen keinen installierbaren Graphen. Unbeabsichtigte Änderungen prüfen. |
| Major-Kompatibilität | Bestehende Release-Konfiguration und lokales npm-Shim beibehalten, nur notwendige Anpassungen anhand realer Paket-APIs und Peer-Ranges vornehmen. | Verhindert unbeabsichtigte Release- oder npm-Publish-Verhaltensänderungen. |
| Abnahme | Reale Installation, Commit-Analyse, Release-Notes-Erzeugung und SQLite-/Migrationstests; bestehende Remote-Gates am finalen PR. | Prüft die geänderten Pfade ohne eine zusätzliche Releasepublikation oder neue Infrastruktur als Testvoraussetzung. |

## Programmabläufe

### Integration der drei Bereiche

1. `origin/staging`, PR-Zustände, Zielbranches und originale Head-SHAs frisch erfassen. Bereits anderweitig gemergte Eingaben anhand ihres Inhalts berücksichtigen; nicht blind erneut integrieren.
2. Wartungszweig auf den neuesten Basisstand bringen und bestehende Nutzeränderungen erhalten. Die zwölf PR-Diffs gegen das Inventar abgleichen.
3. Node/GitHub: #237 `setup-node` 7.2.0, #246 `upload-pages-artifact` 5.0.1, #247 Notes 15.0.1, #248 Analyzer 14.0.0, #250 Conventional Commits 10.4.3, #251 `semantic-release` 26.0.3 und #252 GitHub-Plugin 13.0.2 integrieren. SHA-Pins und Versionskommentare an allen betroffenen Workflow-Fundstellen konsistent halten.
4. xUnit: #238 Runner 4.0.2 und #239 xUnit v3 4.0.4 in `Reporter.Tests` und `Reporter.E2ETests` integrieren.
5. Daten: #241 `Microsoft.Data.Sqlite` 11.0.1, #242 EF Design 11.0.1 und #243 EF SQLite 11.0.1 an den betroffenen Projektstellen konsistent integrieren.
6. Gemeinsamen npm-Graphen einschließlich `@semantic-release/core`-Peers und lokalem `@semantic-release/npm`-Shim prüfen. Node `>=26.13 <27` in den betroffenen CI-/Release-Jobs sicherstellen. Installierte Majors über bestehende Plugin-Konfiguration ausführen.

Beteiligte Komponenten: `package.json`, `package-lock.json`, `release.config.js`, `stubs/semantic-release-npm`, `scripts/release-toolchain.test.mjs`, `scripts/verify-release-toolchain-install.mjs`, `.github/workflows/`, die drei im Inventar genannten `.csproj`-Dateien.

### Prüfung und Abschluss

1. Lokale Prüfungen und Lizenzprüfung durchführen; Ergebnisse dem konkreten Commit und Umgebungssnapshot zuordnen. Fehler beheben und betroffene Prüfungen erneut ausführen.
2. Integrations-PR nach `staging` erstellen/aktualisieren und Zielobjekt zurücklesen. Frisches unabhängiges Code-Review des finalen Diffs durchführen; Befunde vor Merge schließen.
3. Auf Remote-CI warten. Zustand `pending` bleibt offen; CI-Abschluss löst die erneute Abfrage durch den ausführenden Agenten aus. Bei Unterbrechung PR/Head/Checks erneut abrufen, fehlgeschlagene Läufe gezielt wiederholen oder korrigieren; kein bloßes Zeitablaufen gilt als Erfolg.
4. Unmittelbar vor Merge Basis, Head, Mergefähigkeit, Reviews und erforderliche Checks neu abfragen. Ändert sich der Inhalt, Integrations- und Prüfstand erneuern. Nur den überprüften Head mergen.
5. Remote-Mergecommit und enthaltene Update-Stände zurücklesen. Erst danach die zwölf Original-PRs auf automatischen Abschluss prüfen beziehungsweise mit Verweis auf den Integrations-PR abschließen und deren Endzustände zurücklesen.

## Neue Klassen und Änderungen an bestehenden Klassen

Keine neuen Produktklassen, Eigenschaften, Events oder Eingabeschnittstellen geplant. Änderungen betreffen Paketmanifeste, Workflows und erforderlichenfalls bestehende Toolchain-Konfiguration/Tests. Fachcode wird nur angepasst, wenn ein konkret nachgewiesener Kompatibilitätsfehler der beauftragten Updates dies verlangt; dann Plan und Regressionstest ergänzen.

## Datenbankmigrationen

Keine neue Schemaänderung vorgesehen. Bestehende Migrationen und Repository-Pfade müssen mit den aktualisierten EF-/SQLite-Paketen weiterhin funktionieren.

## Validierungsregeln

Keine neuen Domänen-/Benutzereingaben. Für die Wartung gelten: exakt abgeglichene Update-Zielstände, erfüllte Node-Engines und Peer-Ranges, konsistentes Manifest/Lockfile, gültige Action-SHA-Pins sowie unveränderte Shim-Sicherheitsinvarianten. Verletzungen blockieren den Merge bis zur Korrektur.

## Konfigurationsänderungen

| Eintrag | Änderung / Zweck |
|---|---|
| npm-DevDependencies und Lockfile | Gemeinsame Zielversionen; notwendige kompatible transitive Auflösung ohne blinde Paketupdates. |
| Action-Pins | Betroffene `setup-node`- und `upload-pages-artifact`-Referenzen auf Original-PR-Ziele. |
| `.csproj`-PackageReferences | xUnit-/Runner- und EF-/SQLite-Zielversionen gemäß Inventar. |
| Node-Version / Release-Presets | Bestehende Node-Range `>=26.13 <27`, `conventionalcommits`-Konfiguration und Shim-Vertrag prüfen; Anpassungen nur bei belegtem Bedarf. |

Keine neuen `appsettings`-Einträge oder Geheimnisse erforderlich.

## Seiteneffekte und Risiken

- Major-Updates von Analyzer, Notes, GitHub-Plugin und Preset können APIs, ESM-Auflösung, Peer-Ranges und Releaseentscheidungen ändern. Ein erfolgreiches Importieren allein genügt nicht als Verhaltensnachweis.
- Ein neu erzeugtes Lockfile kann transitive Pakete verändern. Gesamtdiff, Audit und Lizenzprüfung betrachten den tatsächlich installierten Graphen einschließlich `@semantic-release/core`; die Shim-Prüfung verhindert das Wiederauftauchen der ausgeschlossenen npm-Bundle-Kette.
- xUnit/Runner beeinflussen Discovery und Testausführung; EF/SQLite beeinflusst Datenzugriff, Migration und native Laufzeitauflösung. Erfolgreicher Build allein genügt nicht.
- Bekannte kopyleft-pflichtige neue Lizenz ist aus den Eingaben nicht belegt; konkrete Ziel- und transitive Lizenzen bleiben bis zur Lizenzprüfung unbewiesen.
- Lokale Checks und GUI-Tests sequenziell ausführen, solange gemeinsame Buildausgaben, Testdaten oder Desktop-Nutzung nicht nachweislich isoliert sind.

## Umsetzungsreihenfolge und Stabilitätsbilanz

| Schritt | Voraussetzung | Aufgabe | Regressionsweg / geplanter Fortbestandsnachweis | Restlücke bis Ausführung |
|---|---|---|---|---|
| 1 | Bestehender Branch, GitHub-/Git-Zugang | Frische Basis und zwölf PR-Heads prüfen; Integrationsstand erfassen. | Vollständiger PR-/Diff-Abgleich, #236 bereits enthalten. | Remote-Zustand unbekannt. |
| 2 | Schritt 1, kompatible Node-/npm-Version | Node/Actions integrieren, gemeinsamen Lockgraphen erzeugen, Major-/Peer-/Shim-Kompatibilität korrigieren. | `npm ci`, Tests, Installationsverifier, Audit, Release-API-Smoke. | Releaseverhalten bis Smoke unbewiesen. |
| 3 | Schritt 1, vorhandenes .NET-SDK/Projekte | xUnit/Runner sowie EF/SQLite gemeinsam aktualisieren. | Restore/Build, Discovery, reguläre und OS-Lane, Daten-/Migrationstests. | Daten- und Runner-Verhalten unbewiesen. |
| 4 | Schritte 2–3, vorhandene Prüfscripte | Lokale statische Prüfungen, vorhandenen Windows-E2E-Smoke und Lizenzprüfung durchführen; Nachweise erfassen. | `Run-StaticChecks.ps1` Exit 0 ohne Findings; bestehende App-/DB-Nutzung mit aktualisierten Paketen. | Nicht durchführbarer Pflichtcheck bleibt Blocker. |
| 5 | Bereinigter finaler Diff und bestandene lokale Prüfungen | Unabhängiges Review, Integrations-PR und finale Remote-CI. | Review des exakten Stands; alle erforderlichen Gates erfolgreich, OS-Lane-Ergebnis separat bewertet. | Laufende/fehlgeschlagene Checks erlauben keinen Abschluss. |
| 6 | Schritt 5, frisch rückgelesener Remotezustand | Gruppenmerge, Integration zurücklesen, danach Original-PRs abschließen. | Merge-SHA und enthaltene Updates sowie zwölf PR-Endzustände rückgelesen. | Abschluss bis Remote-Bestätigung unbewiesen. |

## Tests

### Neue beziehungsweise ergänzte Tests

`scripts/release-toolchain.test.mjs` um Verhaltens-Smokes ergänzen, soweit diese noch fehlen: Die tatsächlich installierten `analyzeCommits`- und `generateNotes`-APIs mit der vorhandenen `conventionalcommits`-Konfiguration für `fix`, `feat`, Breaking Change und nicht releaseauslösenden Commit ausführen; erwartete Release-Typen und relevante Notes-Inhalte prüfen. Synthetische Commitdaten und ein lokaler Testkontext genügen; keine Tags, GitHub-Releases oder npm-Publikation als Test auslösen. Peer-/Shim-Vertragsprüfungen nur ergänzen, soweit die vorhandenen Tests den neuen Graphen noch nicht absichern.

### Betroffene bestehende Tests und Befehle

| Prüfung | Nachweis |
|---|---|
| `npm ci`, `npm test` | Reproduzierbare Installation und vollständige vorhandene Node-Regressionen; keine still deaktivierten Tests. |
| `node scripts/verify-release-toolchain-install.mjs` | Tatsächlich installiertes Shim, gültige Range/Linkziel, keine unerwünschte npm-Kette. |
| `npm audit` und vorhandene Security-Prüfung | Audit des finalen Graphen; Findings beheben/bewerten, verpflichtendes Security-Gate ohne Findings. |
| `dotnet test --project src/Reporter.Tests/Reporter.Tests.csproj --configuration Release` | Testdiscovery und vollständige Suite; bei Lane-Aufteilung reguläre und `OsInterface`-Lane getrennt ausweisen. |
| `DatabaseMigrationServiceTests`, `ItemContentMigrationServiceTests`, bestehende Repository-Tests | Bestehende Datenbankstände migrieren, erwartete Inhalte erhalten sowie Lesen/Schreiben mit realem SQLite. |
| `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Run-E2ETests.ps1` | Bestehender Windows-App-Smoke samt aktualisiertem E2E-Testhost/SQLite; vorhandene interaktive Testumgebung verwenden. |
| `.\scripts\Run-StaticChecks.ps1` | Pflicht gemäß `AGENTS.md`: Format, Security und Static-Analysis-Build ohne Findings, Exit 0. |
| Lizenzprüfung, unabhängiges Code-Review, finale PR-CI | Zielversionen und transitive Pakete sowie finalen Diff und Remoteprüfstand freigeben. |

Bestehende Test-Erwartungen nur bei belegter API-/Paketvertragsänderung anpassen. Keine Tests allein zur Bestätigung geänderter Versionsliterale ergänzen.

### E2E und reale Abnahme

Es wird kein Benutzerfluss oder UI-Layout geändert; deshalb sind keine neuen UI-E2E-Szenarien, Designentwürfe oder mobilen Screenshots erforderlich. Der vorhandene Windows-E2E-Smoke bleibt als Regression für den aktualisierten Runner und die SQLite-Nutzung vorgesehen. Primärer Funktionsnachweis der Werkzeugänderungen ist Installation → reale Commit-Analyse/Notes-Erzeugung → finale PR-CI → rückgelesener Integrationsmerge. Datenänderungen werden zusätzlich mit den bestehenden echten SQLite-/Migrationstests abgenommen; ein produktiver Release oder Pages-Deployment ist dafür nicht erforderlich.

## Akzeptanzszenarien

| Szenario | Ausgangszustand / Auslöser | Schritte und sichtbare Wirkung | Nachweis |
|---|---|---|---|
| Vollständiger Wartungsabschluss | #236 gemergt, zwölf PRs zur Integration, gemeinsamer PR kann noch fehlen. | Aktuelle Basis → alle Updates → lokale Checks/Review → PR erstellen → CI abwarten → Gruppenmerge → Original-PRs abschließen. `staging` enthält Zielstände; PR-Zustände belegen den Abschluss. | Commit-/PR-Zuordnung, Testberichte, Review und frisch rückgelesene Merge-/PR-Zustände. |
| Lockfile-/Peer-Konflikt | Überlappende npm-Änderungen erzeugen Konflikt oder Installationsfehler. | Zielmanifest konsolidieren, Graph per npm erzeugen, Peer-/Shim-Vertrag prüfen; sauberes `npm ci` und Verhaltenstests erlauben Fortsetzung. | Installationsausgabe, finaler Graphdiff und Smoke-Resultate. |
| Daten-/Runner-Regressionsschutz | Bestehende Migrationen und Testdaten; neue Paketversionen. | Testdatenbank erzeugen → Migration/Datenzugriff → Discovery und Tests → erwartete Inhalte/Ergebnisse prüfen. | Bestehende .NET-Suiten und Windows-Smoke mit Testzahlen/Exit-Codes. |
| CI wartet, scheitert oder Basis ändert sich | PR offen; aktueller Head noch nicht vollständig geprüft. | Status offen halten; nach CI-Ereignis erneut abrufen, bei Fehler korrigieren/neustarten, bei neuer Basis integrieren und betroffene Gates wiederholen. Original-PRs bleiben bis erfolgreichem Gruppenmerge offen. | Run-IDs, Head-SHA, Statusverlauf und finale Abfrage. |

Für jeden Nachweis in `test-results.md` eine Snapshot-ID zuordnen: exakter Commit, Node/npm/.NET-Versionen und Plattform, relevante bereinigte Konfiguration, verwendete Dienste/Modi, synthetische Testdaten, Kontenrollen, Zielabweichungen sowie Umgebungsbeschreibung r1/Prüfdatum. Tatsächliche Beobachtung und erwarteter Inhalt gegenüberstellen; keine Infrastrukturdetails oder Zugangsdaten übernehmen. Fehlende Nachweise bleiben ausdrücklich unbewiesen.

## Offene Punkte

Keine offenen fachlichen Entscheidungen. Major-/Peer-Kompatibilität, Testergebnisse und jeweils aktueller Remotezustand sind geplante technische Prüfungen; ihre Ergebnisse werden bei der Umsetzung dokumentiert und können erforderliche Korrekturen auslösen.
