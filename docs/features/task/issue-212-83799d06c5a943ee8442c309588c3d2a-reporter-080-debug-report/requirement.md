<!-- Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details. -->

# Übersetzte Anforderung — Issue #212 „Reporter 0.8.0 debug report" (gelöschte Artikel tauchen als ungelesen wieder auf)

## Fachliche Zusammenfassung

Die Retention-Bereinigung (`RetentionCleanupService.CleanupAsync`) löscht gelesene Artikel nach Ablauf der Aufbewahrungsfrist. Liefert ein ruhender Feed dieselben Artikel weiterhin aus, verliert die Dublettenerkennung ihren Anker: Sie prüft ausschließlich gegen die noch gespeicherten `items`-Zeilen und legt die erneut ausgelieferten Artikel als neue, ungelesene Einträge an — der Lesestatus geht aus Anwendersicht verloren (Debug-Report: „Synchronized 10 items, 10 new" nach zuvor wiederholt „0 new"). Zu ergänzen ist ein Mechanismus, der beim erneuten Ausliefern bereits bekannter, automatisch gelöschter Artikel verhindert, dass daraus ungelesene Einträge entstehen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein Feed-Abruf eines einzelnen abonnierten Feeds — konkret die Dedup-Entscheidung pro im Feed-Dokument ausgeliefertem `SyndicationItem` in `FeedSyncService.CollectNewItems`. Zweite beteiligte Einheit: der Start-Aufräumlauf `RetentionCleanupService.CleanupAsync`, der die Dedup-Anker entfernt.
- **Auslösende Ereignisse:**
  - Jeder Sync-Pfad, der `IFeedSyncService.SyncFeedAsync`/`SyncAllAsync` erreicht: automatische Hintergrund-Aktualisierung (`AutoRefresh`, hier 30 min), Abruf beim App-Start, iOS-System-Hintergrundabgleich, manuelle Aktualisierung (Ziehen zum Aktualisieren, Einzelabruf in der Feeddetailansicht).
  - `App.OnStart` → `IRetentionCleanupService.CleanupAsync` als der Ereignis, der die Anker-Löschung ausführt.
- **Erwartete Wirkung:** Ein vom Feed erneut ausgelieferter Artikel, der zuvor durch die automatische Bereinigung gelöscht wurde, erscheint nicht wieder als ungelesener Eintrag: Ungelesen-Liste, Ungelesen-Zähler und Artikellisten der Feeddetailansicht bleiben unverändert, es wird keine neue-Artikel-Benachrichtigung ausgelöst, und der Artikel zählt im `SyncLog` nicht als „new". Bereits gelesene Artikel bleiben fachlich gelesen.
- **Umgang mit fehlenden Objekten:**
  - Merksatz gelöschter Artikel-Schlüssel (Tombstones): existiert in keiner Bestandsdatenbank — **erzeugen** (per EF-Core-Migration; Bestandsinstallationen starten mit leerem Merksatz, bereits erfolgte Fehl-Reimporte bleiben davon unberührt).
  - Tombstones eines gelöschten Feeds: **verwerfen** — beim Feed-Löschen per FK-Kaskade mitentfernen (Muster wie `items`/`keywords`: `ON DELETE CASCADE` auf `feed_id`); ein später neu angelegter Feed derselben URL beginnt ohne Merksatz.
- **Scope-Ausschlüsse:**
  - Keine nachträgliche Korrektur bereits erfolgter Fehl-Reimporte: Die beim Kunden bereits wieder als ungelesen eingespielten 10 Artikel bleiben bestehen; der Anwender liest sie erneut.
  - Keine Änderung an der Aufbewahrungsfrist-Semantik (`Settings.RetentionDays`, Stichtag `ReadAt ?? PublishedAt`), an der Keyword-Löschregel oder an der `IsSavedForLater`-Löschinvariante.
  - Keine Behandlung geänderter `<guid>`-/Permalink-Werte im Feed-XML: Ein Artikel mit geändertem `guid` gilt weiterhin als neuer Artikel (Hypothese 2 des Issues wurde anwenderseitig entkräftet; die Dedup-Logik `NormalizeGuidOrHash` bleibt unverändert).
  - Keine UI-Änderung: kein neuer Schalter, keine neue Anzeige, keine Migration sichtbarer Einstellungen.
  - Keine Wiederherstellung gelöschter Artikelinhalte/Bilder — betroffen ist nur die Ungelesen-/Duplikat-Wirkung des Reimports.

## Betroffene Klassen und Komponenten

- **Datenmodell (neu):** Neue Entität für den Tombstone-Merksatz (Arbeitsname z. B. `ItemTombstone`: `Id`, `FeedId`, `GuidOrHash`, `DeletedAt`) in `Reporter.Data.Entities`; `DbSet`, Spaltenmapping und Unique-Index `(feed_id, guid_or_hash)` plus `ON DELETE CASCADE`-FK auf `feeds.id` in `ReporterDbContext`; neue EF-Core-Migration in `Reporter.Data.Migrations`. Domänenmodell-Pendant in `Reporter.Core.Models` nur falls der Schlüssel nicht als `string` durchgereicht wird.
- **`IItemRepository` / `ItemRepository` (Reporter.Data):** Aufzeichnung der Tombstones in den automatischen Löschpfaden. `DeleteExpiredAsync(cutoff)` führt aktuell ein direktes `ExecuteDeleteAsync` aus und liefert nur die Anzahl — die zu löschenden `(feed_id, guid_or_hash)`-Paare müssen vor/mit der Löschung ermittelt und im Merksatz abgelegt werden. `DeleteRangeAsync(ids)` (Keyword-Regel) analog — die IDs sind bekannt, die `(FeedId, GuidOrHash)`-Paare müssen vor dem Löschen gelesen werden. Neue Leseabfrage der Tombstone-Schlüssel pro Feed für den Sync (z. B. `GetTombstoneKeysAsync(feedId)`), ggf. Lösch-/Prune-Abfrage.
- **`FeedSyncService` (Reporter.Core):** `RunSyncAsync`/`CollectNewItems` — die Dedup-Menge `knownKeys` (derzeit nur `Item.GuidOrHash` der gespeicherten Artikel, `FeedSyncService.cs:286-288`) um die Tombstone-Schlüssel erweitern; `CollectContext`/`CollectResult` entsprechend ergänzen. Tombstone-Treffer werden wie Bestandstreffer übersprungen: kein `Item`-Insert, kein Eintrag in `NewItems`/`newItems`, keine `NotifyNewItemsAsync`-Benachrichtigung. Optional: Aufräumen von Tombstones, deren Schlüssel im aktuellen Feed-Dokument nicht mehr ausgeliefert werden.
- **`RetentionCleanupService` / `IRetentionCleanupService` (Reporter.Core):** Fachlicher Auslöser; keine Änderung nötig, wenn die Tombstone-Aufzeichnung im `ItemRepository` erfolgt — andernfalls Orchestrierung dort.
- **`FeedRepository.DeleteAsync`:** Sicherstellen, dass Tombstones beim Feed-Löschen per DB-Kaskade mitgehen (kein Repository-Code nötig bei FK-Kaskade, aber zu verifizieren/testen).
- **`IItemRepository.DeleteAsync(Guid)`:** Entscheidung, ob der Einzellöschpfad ebenfalls Tombstones schreibt — hat aktuell keinen produktiven Aufrufer.
- **Tests (`Reporter.Tests`):** `FeedSyncService`-Tests (erneute Auslieferung nach automatischer Löschung erzeugt keine neuen/ungelesenen Items, keine Benachrichtigung, keine „new"-Zählung), `ItemRepositoryTests`/`RetentionCleanupServiceTests` (Tombstone-Aufzeichnung beider Löschregeln, Kaskade beim Feed-Löschen, ggf. Prune-Verhalten), Persistenz-/Migrationstest der neuen Tabelle.

## Implementierungsansatz

- **Hauptrichtung (Empfehlung des Issue): Tombstone-Merksatz.** Die Dublettenerkennung arbeitet heute ausschließlich auf den gespeicherten `items`-Zeilen (`_itemRepository.GetByFeedAsync(feed.Id)` in `FeedSyncService.cs:186`); gelöschte Zeilen verlieren ihren Anker. Der Merksatz konserviert genau den vorhandenen Dedup-Schlüssel `Item.GuidOrHash` (erzeugt in `NormalizeGuidOrHash`, `FeedSyncService.cs:589-601` — Feed-`guid` ≤ 500 Zeichen oder SHA256 über `title|link|publishedAt:O`) und bedient denselben Eindeutigkeitsbegriff wie der Unique-Index `(feed_id, guid_or_hash)` auf `items` (`ReporterDbContext.cs:120`).
- **Erweiterungspunkte:** Schreibseite in den Löschmethoden des `ItemRepository` (Aufzeichnung, ohne die `IsSavedForLater`-Invariante zu berühren); Leseseite in `FeedSyncService.CollectNewItems` (Abgleich vor `knownKeys.Add`). Abhängigkeit: `RetentionCleanupService` → `IItemRepository` (schon vorhanden), `FeedSyncService` → `IItemRepository` (schon vorhanden) — kein neuer Service-Vertrag zwingend nötig; ein separates `IItemTombstoneRepository` ist eine Alternative.
- **Nebeneffekte (zu verifizieren):** Unterdrückte Re-Lieferungen zählen nicht als `newItems` → `DetermineHealth`/`NoRecentItems` bleibt für ruhende Feeds weiterhin wirksam; die im Debug-Report beobachtete Warnung→OK-Umschaltung (`HealthLastChange` = Sync-Zeitpunkt) war ein Symptom des Fehlers und entfällt korrekterweise. `SyncLog.Message` („Synchronized N items, M new[, K filtered]") bleibt ohne Unterdrückungs-Zähler unverändert — optional erweiterbar.
- **Restfälle:** Re-Lieferung mit geändertem `guid` bleibt Neuanlage (fachlich vertretbar, s. Scope-Ausschluss); Artikel, die der Feed nach dem Löschen nicht mehr ausliefert, sind durch den Merksatz dauerhaft abgedeckt bzw. der Merksatz kann beim Sync bereinigt werden.
- **Alternative Richtung aus dem Issue (zur Entscheidung in der Planung):** Die Retention-Löschung auf Artikel beschränken, die der Feed nicht mehr ausliefert. Dazu müsste je Artikel vermerkt werden, ob er beim letzten Abruf noch im Feed-Dokument stand (z. B. `LastSeenInFeedAt` auf `items`); Nachteile: Artikel eines dauerhaft ruhenden Feeds werden nie gelöscht, bei Abruffehlern altert die Seen-Information, und die Löschregel hängt vom jüngsten Abrufzeitpunkt statt nur von der Frist ab.

## Konfiguration

Keine neue Anwendungs- oder Benutzerkonfiguration erforderlich — das Schutzverhalten ist fest verdrahtet (analog zur nicht abschaltbaren `IsSavedForLater`-Ausnahme). `Settings.RetentionDays` bleibt die einzige wirksame Einstellung und ist unverändert. Intern, Entscheidung in der Planung: Begrenzungs-/Aufräumstrategie des Merksatzes (z. B. Tombstones entfernen, deren Schlüssel der Feed beim Abruf nicht mehr ausliefert), ohne eigene Einstellung.

## Offene Fragen

1. **Verwerfen oder Lesestatus-Restauration:** Sollen erneut ausgelieferte, bereits bekannte Artikel komplett übersprungen werden (sie erscheinen nie wieder in Listen — einfachste Erfüllung des Erwartbilds) oder als gelesen reimportiert werden? Restauration müsste den Lesezustand am Tombstone mitschreiben und würde den Artikel bis zur nächsten Frist wieder sichtbar machen.
2. **Merksatz-Lebensdauer:** Tombstones unbegrenzt aufbewahren, bis der Feed den Schlüssel nicht mehr ausliefert (Prune im Sync), oder zeitlich begrenzen? Unbegrenztes Wachstum bei Feeds mit instabilen/rotierenden GUIDs ist abzuwägen.
3. **Abdeckung der Löschpfade:** Gilt die Tombstone-Aufzeichnung nur für `DeleteExpiredAsync` oder auch für die Keyword-Löschregel (`DeleteRangeAsync`) und `DeleteAsync`? Hinweis: Keyword-gefilterte Artikel würden beim Re-Sync ohnehin wieder vom Abruffilter verworfen, solange das Schlagwort existiert — nach Entfernen des Schlagworts aber als ungelesen neu angelegt.
4. **Sichtbarkeit:** Soll die Unterdrückung im `SyncLog.Message` bzw. Session-Debug-Log sichtbar sein (z. B. „N suppressed"), analog zum bestehenden `, N filtered`-Suffix?
5. **Gesundheitsstatus:** Ist es gewünscht, dass unterdrückte Re-Lieferungen die Warnung `NoRecentItems` nicht aufheben (`newItems` bleibt 0)? Nach dem Fix bliebe die Warnung für ruhende Feeds dauerhaft bestehen — das ist konsistent, ändert aber das vom Kunden beobachtete Statusverhalten.
6. **Bestandsschaden:** Genügt für den betroffenen Anwender „erneut lesen", oder soll zusätzlich geprüft werden, ob einmalig bereits falsch reimportierte ungelesene Artikel erkannt/bereinigt werden können (z. B. Ungelesene, deren `PublishedAt` jenseits der Frist liegt)?
