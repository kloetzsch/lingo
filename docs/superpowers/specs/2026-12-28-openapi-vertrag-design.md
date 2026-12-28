# Lingo: OpenAPI als Vertrag zwischen Backend und Frontend – Design

Stand: 2026-12-28. Status: vom Nutzer freigegeben, mit Swagger-Oberfläche im Backend.

Mit **[Festlegung]** markierte Punkte hat Claude vorgeschlagen oder ergänzt. Sie dürfen korrigiert werden.

## Absicht

- Das Projekt soll in einer CI laufen: erst das Backend bauen, dann aus dessen OpenAPI das Frontend.
- Ein grüner Lauf soll belegen, dass Frontend und Backend zusammenpassen und ein Deployment funktionieren wird. Der Nutzer hat die vorhandenen Tests nicht gelesen und will sich darauf nicht verlassen müssen.
- Nebeneffekt: Der Nutzer kann die Schnittstelle in einem ihm bekannten Standardformat bewerten.
- Die README hält das als Architekturmuster der App fest.

## Nicht-Ziele

- Neue Funktionen oder ein anderes Verhalten der App. Pfade und Antwortinhalte bleiben gleich.
- Automatisches Ausliefern. Die CI baut und prüft nur.

## Ansätze

- **A: Eingecheckte Datei, aus der das Frontend baut.** Einfach, die Datei kann aber lokal unbemerkt veralten.
- **B: Nur im Build erzeugt.** Kann nicht veralten, Änderungen sind aber nicht im Git-Diff sichtbar.
- **C: Im Build erzeugt plus eingecheckte Kopie.** Verbindet beides. Nach Änderungen muss die Kopie aktualisiert werden.

Gewählt vom Nutzer: C.

## Ablauf

```
Backend bauen ──→ openapi.json ──→ Client generieren ──→ Frontend bauen
      │                │                                       │
Backend-Tests    Vergleich mit                          Gesamttest mit
                 der Kopie im Repo                      fertigen Containern
```

## Backend

- `dotnet build` erzeugt die OpenAPI über `Microsoft.Extensions.ApiDescription.Server`. Das Backend-Image enthält sie als `openapi.json`.
- Beim Erzeugen startet .NET die App kurz ohne Datenbank. Die Migrationen beim Start müssen dabei übersprungen werden, sonst bricht der Build ab (ausprobiert).
- **[Festlegung]** Beschrieben wird mit Bordmitteln von ASP.NET Core statt eines Swagger-Pakets: typisierte Ergebnisse (`Results<Ok<…>, NotFound>`), benannte Antworttypen statt anonymer, sprechende `operationId`s, Gruppen und kurze Beschreibungen. Jeder Endpunkt nennt alle Statuscodes, die er selbst liefert.
- **[Festlegung]** Zahlen werden nur noch als JSON-Zahlen angenommen, nicht mehr als Zeichenketten wie `"5"`. Sonst steht im Vertrag überall „Zahl oder Text“. Das Frontend sendet schon heute Zahlen.
- Das Backend stellt die OpenAPI und eine Swagger-Oberfläche bereit (vom Nutzer so entschieden). **[Festlegung]** Die Adressen sind `/api/openapi.json` und `/api/docs`. Unter `/api/` erreicht sie nginx ohne Zusatzregel. Beide sind immer verfügbar, nicht nur im Development-Modus; die App ist nur auf dem eigenen Rechner erreichbar. Für die Oberfläche kommt `Swashbuckle.AspNetCore.SwaggerUI` dazu, die Beschreibung selbst erzeugt weiter ASP.NET Core.
- „Try it out“ in der Oberfläche arbeitet mit den echten Lerndaten. Die README weist darauf hin.
- `/api/health`, `/api/openapi.json` und `/api/docs` gehören nicht zum Vertrag. `/api/health` dient nur dem Betrieb.

## Frontend

- `ng-openapi-gen` erzeugt Typen und Aufrufe **[Festlegung]**. Es kommt mit der erzeugten Datei (OpenAPI 3.1) zurecht (ausprobiert).
- Der generierte Code wird nicht eingecheckt und vor Start, Build und Test neu erzeugt.
- `lessons.service.ts` und `practice.service.ts` verlieren handgeschriebene Typen und URLs. Sie entfallen, wenn sie danach nur noch durchreichen.
- Im Docker-Build kommt die `openapi.json` aus dem Backend-Image, über `additional_contexts` in `compose.yaml` (ausprobiert). `docker compose up --build` hält die Reihenfolge damit von selbst ein. Lokal mit Hot Reload gilt die Kopie im Repo.

## Eingecheckte Kopie

- Sie liegt als `openapi.json` im Wurzelverzeichnis **[Festlegung]**.
- Ein Befehl `./dev openapi` erzeugt sie neu **[Festlegung]**.
- Weicht sie vom Backend ab, schlägt die CI fehl und nennt diesen Befehl.

## Tests

- **Vertrag im Backend:** Die Endpunkte haben typisierte Ergebnisse. Der Compiler lässt nur dokumentierte Antworten zu, und aus denselben Typen entsteht die OpenAPI. Ein Test hält alle Operationen mit ihren Statuscodes fest, damit kein Endpunkt unbeschrieben bleibt. Eine Schemaprüfung jeder Antwort zur Laufzeit gibt es nicht (vom Nutzer so entschieden): Sie bräuchte eine weitere Bibliothek und brächte kaum mehr Sicherheit.
- **Frontend:** Die vorhandenen Tests laufen mit den generierten Typen.
- **Gesamttest [Festlegung]:** Playwright bedient die fertigen Container im Browser: Lektion importieren, Satz mit Kacheln beantworten, eine Antwort eintippen, eine falsche anerkennen und das zurücknehmen, Satz und Lektion löschen. Außerdem prüft er, dass die Swagger-Oberfläche die Endpunkte anzeigt. Er läuft in einem eigenen Compose-Projekt mit eigener Datenbank und ohne Ports auf dem Rechner und berührt die echten Lerndaten nicht. Er startet lokal über `./dev e2e`.

Grenze: Der Vertrag sichert die Form der Daten, nicht ihre fachliche Richtigkeit. Dafür bleiben die übrigen Tests zuständig.

## CI

GitHub Actions, bei jedem Push und Pull Request **[Festlegung]**. Schritte in dieser Reihenfolge, jeder Fehler bricht ab:

1. Backend bauen, OpenAPI erzeugen, mit der Kopie vergleichen
2. Backend-Tests
3. Client aus der OpenAPI von Schritt 1 erzeugen, Frontend-Tests
4. Images bauen, Gesamttest

Die CI ruft dieselben `./dev`-Befehle auf, die auch lokal funktionieren.

## README

Ein Abschnitt „Architektur“ hält fest:

- Das Backend beschreibt die Schnittstelle, die OpenAPI ist der Vertrag, das Frontend verwendet nur den generierten Client.
- Typen und URLs der API werden im Frontend nie von Hand geschrieben.
- Vorgehen bei Änderungen: Endpunkt ändern, `./dev openapi`, Diff ansehen, Frontend anpassen, alles zusammen einchecken.
- Wo OpenAPI und Swagger-Oberfläche zu finden sind.
- Was die CI absichert und was nicht.

## Dem Umsetzenden überlassen

Namen der Operationen, Aufteilung der CI in Jobs, Zwischenspeicher.
