<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Dependabot-Konfiguration und administrative Verifikation

Dieses Detaildokument beschreibt den Ist-Zustand der Dependabot-Konfiguration, die administrativ abgefragten Repository-Einstellungen und die bekannte Wechselwirkung mit dem Staging-Workflow.

## Versionierte Konfiguration

`.github/dependabot.yml` enthält drei wöchentliche Update-Blöcke:

- `nuget`, directory `/`, `target-branch: "staging"` (Zeilen 6-10)
- `npm`, directory `/`, `target-branch: "staging"` (Zeilen 12-16)
- `github-actions`, directory `/`, `target-branch: "staging"` (Zeilen 18-22)

Die Dokumentation beschreibt zusätzlich, dass die Dependabot-Konfiguration wie andere Schedule-/Plattformkonfigurationen erst vom Default-Branch `main` gelesen wird (`docs/help/release-management/wiederkehrende-reviews.md:42`).

## Administrative API-Prüfung vom 07.12.2026

Vollständiger Nachweis: [test-results/dependabot-api.txt](test-results/dependabot-api.txt). Verwendet wurde ein authentifizierter `gh api`-Zugriff auf `repos/martin-stromberg/Reporter`.

Ergebnisse:

1. `GET /vulnerability-alerts`:
   - HTTP 404 Not Found (`dependabot-api.txt:1-29`)
   - `X-Accepted-Oauth-Scopes: repo`; der verwendete Token hat `repo` (Zeilen 13 und 20).
   - Nach GitHub-API-Semantik ist das ein starkes Indiz dafür, dass vulnerability alerts nicht aktiviert sind.

2. `GET /automated-security-fixes`:
   - HTTP 404 Not Found (`dependabot-api.txt:31-59`)
   - `X-Accepted-Oauth-Scopes: repo`; der verwendete Token hat `repo` (Zeilen 43 und 50).
   - Auch dieses Ergebnis spricht dafür, dass Dependabot security updates nicht aktiviert sind.

3. `GET /dependabot/alerts?per_page=100`:
   - HTTP 403 Forbidden mit API-Meldung `Dependabot alerts are disabled for this repository.` (`dependabot-api.txt:61-90`)
   - Die Antwort nennt zugleich einen zusätzlichen Scope-Hinweis (`This API operation needs the "delete_repo" scope`), obwohl die Accept-Scopes u. a. `security_events` enthalten. Der verwendete Token hat keinen `security_events`-Scope und keinen `delete_repo`-Scope.

Zusätzlich lieferte `gh api repos/martin-stromberg/Reporter --jq .security_and_analysis` eine leere Ausgabe bei Exit-Code 0 ([test-results/repo-security-analysis.txt](test-results/repo-security-analysis.txt)); das Repository-Objekt enthält für diesen Token damit kein auswertbares `security_and_analysis`-Detail.

### Bewertung / Grenze

Die drei Antworten zusammen belegen als Bestandsfeststellung: Dependabot-Alerts und automatische Security-Fixes erscheinen repositoryseitig **deaktiviert**. Wegen des Scope-Hinweises beim Alerts-Endpunkt ist die Aussage nicht als unbeschränkte Admin-Garantie zu lesen; für eine endgültige UI-/Admin-Änderung wäre ein Token oder Browserzugang mit ausreichenden Repository-Administrations-/Security-Events-Rechten erforderlich. Die vorhandenen `repo`-basierten Prüf-Endpunkte liefern jedoch bereits zweimal 404 und die Alerts-API meldet explizit „disabled“.

## Dependabot-PR-Historie

Nachweis: [test-results/dependabot-prs.txt](test-results/dependabot-prs.txt).

- Zum Untersuchungszeitpunkt gab es **keine offenen** Dependabot-PRs (Zeilen 1-3).
- PR #209 (`chore(deps-dev): bump semantic-release from 25.0.9 to 26.0.1`) wurde am 23.11.2026 gegen `staging` gemergt (Zeile 6).
- Mehrere andere Dependabot-PRs wurden ungemergt geschlossen, darunter:
  - #194 `@semantic-release/github` 12.0.9 → 12.0.11,
  - #195 `conventional-changelog-conventionalcommits` 9.3.1 → 10.4.1,
  - mehrere NuGet- und GitHub-Actions-Updates.
- Die Schließungen der .NET-11-bezogenen PRs sind teilweise durch die .NET-11-Migration erklärbar; für die npm-PRs #194/#195 liegt in diesem Inventory keine weitere Ursachenforschung vor.

## Security-Update-spezifische Plattformeinschränkung

Die vorhandene Dokumentation nennt bereits eine wichtige Einschränkung (`docs/help/release-management/wiederkehrende-reviews.md:40`):

- Reguläre Dependabot-Version-Updates verwenden `target-branch: staging`.
- Dependabot-**Security**-Update-PRs ignorieren `target-branch` plattformbedingt und zielen auf den Default-Branch `main`.
- `verify-pr-source.yml` erlaubt PRs nach `main` nur aus `staging` (`verify-pr-source.yml:14-18`).
- Daher würden direkte Dependabot-Security-PRs nach `main` am Source-Gate scheitern und müssen separat behandelt werden.

Diese Einschränkung ist unabhängig davon relevant, ob Security Alerts aktiviert werden oder nicht. Sie betrifft besonders sicherheitsgetriebene npm-Updates, weil genau diese eher über Security-Update-PRs als über normale wöchentliche Version-Update-PRs entstehen würden.

## Bezug zu den npm-Audit-Befunden

- Die reguläre wöchentliche Dependabot-Konfiguration kann Top-Level-Versionen in `package.json` anheben, löst aber nicht automatisch das hier beobachtete transitive npm-Bundle-Problem, wenn upstream keine passende non-vulnerable Kombination anbietet.
- Die aktuell blockierenden High-Befunde entstehen transitiv innerhalb der `semantic-release`-Toolchain. Ein einzelner Dependabot-Bump eines direkten Plugins wie `@semantic-release/github` würde die `npm`/`tar`-Kette nicht zwingend entfernen.
- Umgekehrt können Dependabot-PRs, die relevante Updates brächten, am bestehenden Security-Gate scheitern, solange der Audit-Befund unverändert besteht (siehe [ci-security-scan.md](ci-security-scan.md)).
