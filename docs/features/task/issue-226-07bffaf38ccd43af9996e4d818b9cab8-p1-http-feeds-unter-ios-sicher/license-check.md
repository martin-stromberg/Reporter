<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: PolyForm Noncommercial License 1.0.0 (Quelle: `LICENSE` im Repo-Root sowie `"license": "PolyForm-Noncommercial-1.0.0"` in `package.json`)
- Vertriebsmodell: Weitergabe/Open-Source-Release (nichtkommerziell gemäß PolyForm-Noncommercial-1.0.0; Quelle: `LICENSE`)

## Abhängigkeiten

Es wurden **keine neuen oder geänderten Drittanbieter-Abhängigkeiten** in diesem Branch festgestellt.

Nachweis: `git diff --name-only --diff-filter=AM $(git merge-base HEAD staging)` (= `4120143`) über alle Manifestdateien der beteiligten Ökosysteme (`*.csproj`, `packages.config`, `Directory.Packages.props`, `package.json`, `package-lock.json`, `yarn.lock`, `requirements.txt`, `pyproject.toml`, `go.mod`, `Cargo.toml`, `pom.xml`, `build.gradle*`) liefert keine Treffer — weder in den Commits des Branches noch im ungestagten/ungetrackten Arbeitsstand (`git status` zeigt keine geänderten oder neuen Manifestdateien).

Das neu hinzugekommene Skript `scripts/devtools/TestFeedServer.py` verwendet ausschließlich die Python-Standardbibliothek (`base64`, `json`, `sys`, `http.server`) und führt damit keine neue Drittanbieter-Abhängigkeit ein.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| —     | —       | —                             | —      | —         | —         |

## Einschränkungen der Prüfung

Keine — da keinerlei neue oder geänderte Abhängigkeiten existieren, war keine Lizenzermittlung für Einzelpakete erforderlich. Unveränderte Bestandsabhängigkeiten wurden gemäß Vorgehensbeschreibung nicht erneut geprüft.
