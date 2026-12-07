<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Anforderung – npm-Audit-Befunde der Release-Toolchain

Quelle: GitHub Issue #228, Priorität **P2**, Bereich **CI/CD Release-Toolchain**. Review-Baseline: Commit `41201433d39bdef468e1418b6465ef4013c86b25`, Reviewdatum 2026-12-06.

## Fachliche Zusammenfassung

Die npm-basierte Release-Toolchain um `semantic-release@26.0.1` soll so überarbeitet werden, dass der wöchentliche Security-Scan und die statischen PR-/Staging-Gates wieder belastbar grün werden. Zuvor ist nachzuweisen, ob und wie die transitive Kette `semantic-release` → `@semantic-release/npm@14.0.0-beta.2` → `npm@12.2.3` → `tar@7.5.22`/`glob@13.0.6`/`minimatch@10.2.5` im konkreten Release-Lauf geladen, initialisiert oder ausgeführt wird. Auf dieser Grundlage ist eine kompatible Upstream-Aktualisierung, das Entfernen/Vermeiden der ungenutzten Kette, ein alternativer Release-Aufbau oder — nur als letzte Option — eine befristete, sichtbar begründete Ausnahme umzusetzen. Die Produktentscheidung aus #224, beliebige inklusive HTTP-Feeds zuzulassen, bleibt unverändert und ist von dieser DevOps-Maßnahme nicht betroffen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Das npm-Dependency- und Audit-Befundbündel der Release-Toolchain in `package-lock.json`, insbesondere die Kette `@semantic-release/npm`/`npm`/`tar` sowie die gemeldeten Advisories zu `tar`, `glob` und `minimatch`. Ein Lauf von `npm audit --package-lock-only --audit-level=high` in `.github/actions/security-scan` ist die jeweils bewertete Beobachtungseinheit.
- **Auslösende Ereignisse:** Fachlicher Auftrag durch Zuweisung von Issue #228; technisch relevante Prüfauslöser sind der wöchentliche Workflow `.github/workflows/security-scan.yml`, die `static-checks`-Jobs in `staging-ci.yml`/`pr-staging-ci.yml` sowie Release-Dry-Runs und der automatische Veröffentlichungspfad in `.github/workflows/release.yml`.
- **Erwartete Wirkung:** `npm audit --package-lock-only --audit-level=high` endet wieder ohne blockierenden Befund, oder eine Ausnahme ist im Scan bzw. dessen ausgewertetem Report mit Advisory-Links, betroffener Dependency-Kette, Exposure-Begründung, Owner und Ablaufdatum nachvollziehbar sichtbar. Der Release-Prozess bleibt funktionsfähig und ist nach der Änderung durch einen dokumentierten `semantic-release`-Dry-Run oder einen erfolgreichen Pipeline-Lauf verifiziert; die relevante Node-/`semantic-release`-Kompatibilität ist benannt. Dependabot Security Alerts/Updates sind administrativ verifiziert und das Ergebnis ist dokumentiert.
- **Umgang mit fehlenden Objekten:**
  - Kompatible Upstream-Versionen sind noch nicht bekannt: sie sind zu ermitteln und bei Eignung zu verwenden; bei Nichteignung ist der Grund zu dokumentieren.
  - Ein maschinenlesbares oder reportbasiertes Ausnahmeformat existiert aktuell nicht nachweisbar: falls eine Ausnahme nötig wird, ist es zusammen mit Owner, Ablaufdatum und Advisory-Bezug zu erzeugen statt den Befund still zu überdecken.
  - Der administrative Zugang zu Dependabot Security Alerts ist unklar: er ist zu prüfen; bei fehlendem Zugriff ist die Feststellung und die daraus folgende Entscheidung/Eskalation zu dokumentieren.
  - Ein belastbarer Nachweis zur Plugin-Initialisierung fehlt: er ist per Debug-Log, Dry-Run, Source-Verweis oder Release-Protokoll zu erzeugen.
- **Scope-Ausschlüsse:**
  - Keine Änderung am Feed-Verhalten oder an anderen Produktfunktionen; insbesondere keine Relativierung des Produktguardrails zu beliebigen/HTTP-Feeds.
  - Kein ungeprüftes `npm audit fix --force` und insbesondere kein Breaking Downgrade auf `semantic-release@21.1.2`.
  - Keine dauerhaften Scan-Ausnahmen ohne Begründung, Advisory-Bezug, Owner und Ablaufdatum.
  - Keine stillschweigende Annahme, dass der verwundbare Publish-Pfad nicht ausgeführt werde; die Nicht-Ausführung ist nur nach Verifikation verwendbar.

Verbindliche Akzeptanzkriterien aus der Anforderung:

1. Die tatsächliche Laufzeit-Anwendbarkeit der `@semantic-release/npm`-Kette ist verifiziert und belastbar dokumentiert.
2. Eine Behebung ist umgesetzt und begründet: ungenutzte Abhängigkeit entfernt/vermieden, kompatibler Upstream-Fix übernommen oder sicherer alternativer Release-Aufbau gewählt.
3. Versionskonflikte und verworfene Updatepfade sind dokumentiert; kein ungeprüftes Force-Fix/Breaking-Downgrade wurde ausgeführt.
4. Falls eine temporäre Ausnahme nötig ist, ist sie befristet, sichtbar und vollständig begründet.
5. Der npm-Audit-Scan ist wieder grün oder wertet die sichtbare Ausnahme nachvollziehbar aus.
6. Dependabot Security Alerts/Updates sind administrativ verifiziert und dokumentiert.
7. Der Release-Prozess ist nach der Änderung per dokumentiertem Dry-Run oder erfolgreichem Pipeline-Lauf verifiziert.

## Betroffene Klassen und Komponenten

Voraussichtlich betroffene oder neu zu erstellende Artefakte:

- **npm-/Release-Konfiguration:** `package.json`, `package-lock.json`, `release.config.js`.
- **CI/CD-Komponenten:** `.github/actions/security-scan/action.yml`, `.github/workflows/security-scan.yml`, `.github/workflows/staging-ci.yml`, `.github/workflows/pr-staging-ci.yml`, `.github/workflows/release.yml`, ggf. `.github/dependabot.yml`.
- **Release-Skripte:** `scripts/resolve-release-version.mjs`, `scripts/release-assets.mjs`, `scripts/create-update-manifest.mjs` voraussichtlich primär als Verifikationsgegenstand; Änderungen nur, wenn der gewählte Release-Aufbau es erfordert.
- **Tests:** bestehende Node-Tests `scripts/*.test.mjs` sowie ergänzende Tests, falls Scan-Auswertung, Ausnahmeformat oder Release-Logik geändert wird; dokumentierter Release-Dry-Run/Pipeline-Nachweis.
- **Dokumentation:** `docs/help/release-management/*`, insbesondere Security-Gate, Dependabot-Einschränkungen und ggf. ein neues Ausnahme-/Advisory-Verfahren.
- **Datenmodellklassen, Interfaces, Enums, UI-Komponenten/Controller:** keine Änderung zu erwarten, da es sich um eine DevOps-/CI/CD-Anforderung ohne Produkt-UI handelt.

## Implementierungsansatz

1. Baseline reproduzieren und dokumentieren: `npm audit --package-lock-only --audit-level=high` sowie `npm ls @semantic-release/npm npm tar minimatch glob --package-lock-only --all`; die Advisory-Gruppen zu `tar`, `minimatch` (`GHSA-g3hv-75wg-m249`, `GHSA-c859-jr93-m5j4`) und `glob` (`GHSA-3g3m-2fjr-6pw4`, `GHSA-qxr8-q827-836c`, `GHSA-c6wh-w8c3-cv3g`) sind den betroffenen Paketpfaden zuzuordnen.
2. Plugin- und Laufzeit-Anwendbarkeit prüfen: Ob `semantic-release@26.0.1` `@semantic-release/npm` trotz expliziter Pluginliste in `release.config.js` lädt oder initialisiert, ist per Debug-Log, CI-nahm Dry-Run, Source-Verweis oder Release-Protokoll nachzuweisen. Dabei sind die beiden vorhandenen Pfade zu unterscheiden: `RESOLVE_DRY_RUN=true` verwendet `dryRunPlugins`, der automatische Publish-Pfad verwendet `releasePlugins` mit `@semantic-release/github`.
3. Remediationsoptionen vergleichen: kompatible Upstream-Aktualisierung von `semantic-release` und/oder den transitiv betroffenen Paketen, Vermeidung der `@semantic-release/npm`-Kette oder ein alternativer Aufbau der automatischen GitHub-Release-Erzeugung. Die Entscheidung muss Versions-, Node- und Release-Verhalten begründen; die aktuelle Workflow-Pinning-Range ist `node-version: '>=26.13 <27'` wegen `semantic-release@26`.
4. Nur wenn keine kurzfristig korrekte Behebung möglich ist, eine befristete Ausnahme im Security-Scan einführen. Sie muss maschinell oder im ausgewerteten Report sichtbar sein und darf nicht als pauschale Dauerunterdrückung implementiert werden.
5. Nach der Umsetzung Release-Dry-Run oder Pipeline-Lauf, `npm test` für die Node-Skripte und die projektkonformen statischen Prüfungen nachweisen; Ergebnis und Restrisiken in der Release-Management-Dokumentation festhalten.

## Konfiguration

Keine benutzer- oder produktseitige Konfiguration vorgesehen. Falls eine Scan-Ausnahme benötigt wird, sollte sie repositoryweit und versioniert auf Ebene der Security-Scan-Konfiguration bzw. eines eindeutig zugeordneten maschinenlesenen Ausnahmeartefakts liegen. Pflichtfelder sind mindestens Advisory-ID/Link, betroffene Dependency-Kette, Exposure-/Nicht-Ausnutzbarkeitsbegründung, Owner und Ablaufdatum. Dependabot-Version-Updates bleiben über `.github/dependabot.yml` gegen `staging` konfiguriert; Security Alerts sind zusätzlich administrativ auf Repository-Ebene zu verifizieren.

## Offene Fragen

1. Lädt oder initialisiert `semantic-release@26.0.1` `@semantic-release/npm` im konkreten Lauf trotz explizit gesetzter Pluginliste? Welcher Nachweis gilt als ausreichend: Debug-Log, Dry-Run, Source-Verweis oder Release-Protokoll?
2. Welche aktuell kompatiblen Upstream-Versionen von `semantic-release`, `@semantic-release/npm`, `npm`, `tar`, `glob` und `minimatch` schließen die Befunde, ohne Node-Versionsanforderungen oder das GitHub-Release-Verhalten zu brechen?
3. Kann die ungenutzte `@semantic-release/npm`-Abhängigkeit technisch entfernt, vermieden oder so eingeschränkt werden, dass sie nicht mehr im installierten Release-Dependency-Graph auftaucht, ohne `semantic-release` selbst funktional zu beschädigen?
4. Sind neben den zwei blockierenden High-Befunden auch alle 14 moderaten Befunde im Behebungsscope, oder genügt für moderate Advisories die weiterhin sichtbare, nicht blockierende Meldung im Report entsprechend der bestehenden Gate-Regel?
5. Falls eine Ausnahme nötig ist: Wer ist der benannte Owner, bis zu welchem konkreten Datum gilt sie und in welchem mechanischen Scan-Format wird sie sichtbar?
6. Sind Dependabot Security Alerts im Repository aktiviert und werden Security-Update-PRs erzeugt? Falls nicht: handelt es sich um eine bewusste Entscheidung, fehlende Berechtigung oder eine administrativ zu korrigierende Konfiguration?
7. Wie soll mit der bereits dokumentierten Plattform-Einschränkung umgegangen werden, dass Dependabot-Security-Update-PRs `target-branch` ignorieren und auf `main` zielen, während `verify-pr-source.yml` nur PRs aus `staging` akzeptiert?
8. Reicht für die Release-Verifikation ein dokumentierter CI-naher Dry-Run aus, oder ist wegen der Änderung am Publish-Pfad zwingend ein erfolgreicher echter Pipeline-Lauf auf `main` erforderlich?
