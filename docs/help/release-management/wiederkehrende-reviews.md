<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

← [Zurück zur Übersicht](index.md)

# Release-Management — Wiederkehrende Reviews

## Zweck

Drei eigenständige GitHub-Actions-Workflows erzeugen zeitgesteuert GitHub-Issues, die wiederkehrende Qualitäts- und Pflegeaufgaben des Repositories anstoßen: ein monatliches Architektur- und Sicherheitsreview, eine wöchentliche NuGet-Paketprüfung und ein jährliches Compliance- und Copyright-Review. Jedes Issue beginnt mit einer `@softwarewerkstatt`-Erwähnung im Body, über die eine externe Automatisierung die Analyse aufnimmt. Eine Duplikatprüfung verhindert, dass ein neuer Zyklus ein weiteres Issue anlegt, solange das vorherige noch offen ist.

## Zeitpläne und Issues

Alle Cron-Angaben laufen in UTC; jeder Workflow lässt sich zusätzlich jederzeit manuell über `workflow_dispatch` starten (z. B. *Actions → Workflow auswählen → Run workflow*).

| Workflow-Datei | Workflow-Name | Zeitplan (UTC) | Issue-Titel (Muster) | Label |
|----------------|---------------|----------------|----------------------|-------|
| `.github/workflows/review-architecture.yml` | `Scheduled Architecture Review` | Monatlich am 1., 06:00 (`0 6 1 * *`) | `Architektur- und Sicherheitsreview <JJJJ-MM>` | `scheduled-architecture-review` |
| `.github/workflows/review-nuget.yml` | `Scheduled NuGet Review` | Wöchentlich montags, 06:00 (`0 6 * * 1`) | `NuGet-Paketprüfung KW <JJJJ-Www>` | `scheduled-nuget-review` |
| `.github/workflows/review-compliance.yml` | `Scheduled Compliance Review` | Jährlich am 1. Januar, 06:00 (`0 6 1 1 *`) | `Compliance- und Copyright-Review <JJJJ>` | `scheduled-compliance-review` |

Die Datumsangaben im Titel werden zur Laufzeit per `date -u` ermittelt und sind damit locale-unabhängig und sortierbar. Die Issue-Bodies enthalten die festen Prüfaufträge an `@softwarewerkstatt` (u. a. Sicherheitsrisiken und CVEs, NuGet-Update-Empfehlungen mit Risikobewertung, Copyright-/Impressums-/Lizenzprüfung).

Der Body des monatlichen Architektur- und Sicherheitsreviews enthält zusätzlich die verbindlichen Rahmenentscheidungen für die Bearbeitung: Die Systemgrenze umfasst App, statische Website, CI/CD sowie Release- und GitHub-Konfiguration; unterstützte Plattformen richten sich nach dem öffentlich dokumentierten Support der jeweiligen Anbieter; das Review ist risikobasiert mit vertiefenden Einzelprüfungen; einfache und zweifelsfreie Empfehlungen werden direkt in einem PR gegen `staging` umgesetzt, komplexe Empfehlungen in Folge-Issues erfasst. Dadurch sind diese Punkte bei jedem monatlich automatisch erzeugten Issue bereits geklärt.

## Duplikatvermeidung

Alle drei Workflows folgen demselben Muster, das den bestehenden PR-Automatisierungen (`staging-to-main-promotion.yml`, `sync-staging-with-main.yml`) entspricht:

1. `gh label create <label> --force` stellt das typspezifische Label idempotent sicher — beim ersten Lauf wird es angelegt, spätere Läufe aktualisieren es fehlerfrei.
2. `gh issue list --label <label> --state open` listet offene Issues dieses Typs; die Auswertung erfolgt über `jq`.
3. Nur bei leerer Liste wird per `gh issue create` ein neues Issue mit Titel, Body und Label angelegt; existiert bereits ein offenes Issue, endet der Lauf mit einer Log-Meldung ohne weitere Aktion.

Die Duplikatprüfung gilt auch bei manueller Auslösung — ein neuer Zyklus wird bewusst dadurch gestartet, dass das vorherige Review-Issue geschlossen wird. Eine `concurrency`-Gruppe je Workflow (`cancel-in-progress: false`) verhindert parallele Läufe und damit Doppelerzeugung.

## Dependabot

Ergänzend zu den Issue-basierten Review-Zyklen läuft Dependabot (`.github/dependabot.yml`) wöchentlich für die Ökosysteme `nuget`, `npm` und `github-actions` und öffnet Update-PRs gegen `staging` (`target-branch`). Die Aufgabenteilung ist bewusst komplementär:

- **Dependabot** erzeugt konkrete, einzeln mergebare Update-PRs, die jeweils die `PR CI for Staging`-Gates durchlaufen. Beim `github-actions`-Ökosystem hält es außerdem die auf Commit-SHAs gepinnten externen `uses:`-Referenzen (inkl. `# vN`-Kommentar) aktuell — in Workflows wie in den Composite Actions unter `.github/actions/`.
- **Die Scheduled-Review-Issues** bleiben unverändert bestehen: Sie liefern die periodische Sichtprüfung mit Risikobewertung (u. a. CVEs, veraltete Pakete), die Dependabot-PRs nicht ersetzen. `review-nuget.yml` erfasst dabei auch Pakete, die Dependabot nicht anheben kann — etwa `Microsoft.Maui.Controls` mit `$(MauiVersion)` (SDK-gesteuert).

**Einschränkung — Security-Update-PRs:** Dependabot-**Security**-Updates (nicht die regulären Version-Updates) ignorieren `target-branch` und zielen plattformbedingt immer auf den Standardbranch `main`. Solche PRs scheitern an `verify-pr-source.yml` (`head_ref == 'staging'`) und sind separat zu behandeln (bekannte Plattform-Einschränkung, keine Fehlkonfiguration).

**Administrative Verifikation vom 07.12.2026:** Die API-Prüfung der Repository-Einstellungen ergab, dass Dependabot Security Alerts und automatische Security-Fixes **deaktiviert** sind (`GET /vulnerability-alerts` und `GET /automated-security-fixes` jeweils HTTP 404 mit `repo`-Scope; `GET /dependabot/alerts` meldet explizit „Dependabot alerts are disabled for this repository.“). Die Aktivierung wird bewusst **nicht** vorgenommen: Security-Update-PRs zielen plattformbedingt auf `main` und würden am `verify-pr-source.yml`-Gate scheitern, ohne den Staging-Workflow zu durchlaufen. Der gewählte Erkennungsweg bleibt der wöchentliche `security-scan.yml`-Lauf plus die regulären Dependabot-Version-Updates gegen `staging`. Grenze der Feststellung: Für eine endgültige UI-/Admin-Änderung wäre ein Zugang mit Repository-Administrations-/Security-Events-Rechten erforderlich; die `repo`-basierte Prüfung ist als Bestandsfeststellung, nicht als unbeschränkte Admin-Garantie zu lesen.

Wie die `schedule`-Trigger der Review-Workflows wird auch `dependabot.yml` nur vom Standardbranch `main` gelesen — die Update-PRs beginnen daher erst, nachdem der Stand per Promotion auf `main` angekommen ist. Eine manuelle Prüfung ist über *Insights → Dependency graph → Dependabot → Check for updates* möglich.

## Prüfpunkt npm-Toolchain-Shim bei semantic-release-Updates

Seit der Behebung der npm-Audit-Befunde (Issue #228) ersetzt ein repositoryeigenes Fail-fast-Shim (`stubs/semantic-release-npm/`) das upstream Paket `@semantic-release/npm` im installierten Graphen (Paketidentitäts-Substitution, siehe [Technischer Ablauf](ablauf-technisch.md)). Bei **jedem** `semantic-release`-Update — typischerweise ein wöchentlicher Dependabot-npm-PR — ist daher verbindlich zu prüfen:

1. Hat upstream die Abhängigkeit `@semantic-release/npm` entfernt, optional gemacht oder deren verwundbare `npm`-Bibliothekskette entschärft? Falls ja: Shim-Verzeichnis, `overrides`-Eintrag und `file:`-devDependency entfernen, Lockfile neu auflösen und die Toolchain-Tests anpassen.
2. Hat sich die deklarierte Version/Range von `@semantic-release/npm` im upstream Manifest geändert? Falls ja: Shim-Version und Konsistenz der Auflösung erneut prüfen — der `$`-Override ist namensbasiert, aber die Lockfile-Konsistenz muss erhalten bleiben.
3. Lädt die neue semantic-release-Version Plugins anders als die bisher belegte Ersetzungssemantik (nur konfigurierte Plugins werden geladen)? Falls ja: die Zulässigkeitsvoraussetzung „Plugin wird nicht geladen" neu bewerten.

Der grüne `release-toolchain`-Job im PR ist notwendige, aber nicht hinreichende Bedingung — die drei Fragen erfordern eine inhaltliche Prüfung des upstream Changelogs. Dieser Prüfpunkt ist zusätzlich Teil des monatlichen Architektur-/Sicherheitsreviews.

## Bereitstellung und Einschränkungen

- **Cron wirkt erst ab `main`:** `schedule`-Trigger laufen ausschließlich auf dem Standardbranch. Bis die Workflow-Dateien über den Promotions-Mechanismus (`staging` → `main`) auf `main` angekommen sind, passiert nichts Zeitgesteuertes — lediglich `workflow_dispatch` steht danach zur Verfügung. Nach dem ersten Merge auf `main` wird der Architektur-Workflow einmalig manuell gestartet, damit Label und erstes Issue sofort entstehen statt erst zum nächsten Monatsersten.
- **Externe Weiterverarbeitung:** Die `@softwarewerkstatt`-Erwähnung ist reiner Issue-Text; ob und wie eine Automatisierung darauf reagiert, liegt außerhalb dieses Repositories.
- **Permissions:** Die Workflows benötigen nur `issues: write` (Label- und Issue-Verwaltung über `GH_TOKEN: ${{ github.token }}`); ein Checkout des Repositories ist nicht erforderlich.
