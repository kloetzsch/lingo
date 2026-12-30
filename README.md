# Lingo

Private Lernseite: eigene deutsche Sätze ins Niederländische übersetzen, in Einheiten zu 15 Sätzen
und mit Wiederholung in wachsenden Abständen.

Angular 22 (Material) → ASP.NET Core 10 (REST) → PostgreSQL 18

## Spezifikation

Was Lingo tut, beschreiben die Szenarien in [`spec/`](spec) in deutschem Gherkin. Sie sind maßgeblich, und jedes
läuft als Test: mit `@browser` in der fertigen App (`./dev e2e`), alle anderen gegen das Backend
(`./dev dotnet test backend.tests`). Wie sich das Verhalten ändern lässt, steht in der [AGENTS.md](AGENTS.md).

## Architektur

Den Aufbau von Lingo zeigen [Diagramme nach dem C4-Modell](docs/architektur/README.md). Hier geht es um den
Vertrag zwischen Backend und Frontend. Wann die Diagramme anzupassen sind, steht in der [AGENTS.md](AGENTS.md).

Grundsatz: **Die OpenAPI ist der Vertrag zwischen Backend und Frontend.**

- Das Backend beschreibt seine REST-Schnittstelle selbst. Typisierte Ergebnisse und Metadaten stehen
  direkt am Endpunkt, daraus entsteht bei jedem Build die `openapi.json`.
- Das Frontend spricht nur über den daraus generierten Client mit dem Backend (`frontend/src/app/api`,
  nicht eingecheckt). Typen und URLs der API werden dort nie von Hand geschrieben.
- Gebaut wird immer in dieser Reihenfolge, auch bei `docker compose up --build`:

```
Backend bauen ──→ openapi.json ──→ Client generieren ──→ Frontend bauen
      │                │                                       │
Backend-Tests    Vergleich mit                          Gesamttest mit
                 der Kopie im Repo                      fertigen Containern
```

Ansehen lässt sich die Schnittstelle unter http://localhost:8080/api/docs (Swagger), als Datei unter
http://localhost:8080/api/openapi.json oder als Kopie in [openapi.json](openapi.json).
Achtung: „Try it out“ in Swagger arbeitet mit den echten Lerndaten.

### Schnittstelle ändern

1. Endpunkt im Backend ändern. Ergebnisse als `Results<Ok<…>, NotFound>` angeben, nicht als `IResult`,
   dazu `WithName`, `WithTags` und `WithSummary`.
2. Neue Endpunkte oder Statuscodes in `backend.tests/OpenApiTests.cs` eintragen.
3. `./dev openapi` aktualisiert die Kopie im Repo. Der Git-Diff zeigt, was sich am Vertrag ändert.
4. Frontend anpassen. Passt etwas nicht mehr zusammen, kompiliert es nicht.
5. Alles zusammen einchecken.

### Was die CI absichert

Bei jedem Push und Pull Request prüft [GitHub Actions](.github/workflows/ci.yml): Das Backend lässt sich
bauen, die eingecheckte `openapi.json` und die Architekturdiagramme sind aktuell, Backend- und
Frontend-Tests laufen, und alle Szenarien aus `spec/` sind erfüllt, die mit `@browser` in den fertigen Containern.

Der Vertrag sichert die Form der Daten, nicht ihre fachliche Richtigkeit. Dafür sind die Szenarien und
die Backend-Tests da.

## Starten

Voraussetzung ist nur Docker mit dem Compose-Plugin.

    docker compose up --build

Danach läuft die App unter http://localhost:8080, die API unter http://localhost:8080/api/lessons.

    docker compose down       # stoppen, Daten bleiben erhalten
    docker compose down -v    # stoppen und Datenbank löschen

Die Datenbank ist auf `localhost:5432` erreichbar (Datenbank, Benutzer und Passwort: `lingo`).
Ein anderes Passwort lässt sich über `.env` setzen, siehe `.env.example`.

## Lektion anlegen

1. Unter **Verwaltung** auf „Prompt kopieren“ klicken.
2. Den Prompt bei Claude einfügen und `[THEMA]` ersetzen.
3. Das JSON aus der Antwort in der Verwaltung einfügen, prüfen und importieren.

Ein erneuter Import mit gleichem Titel ergänzt neue Sätze und Übersetzungen. Der Lernstand bleibt erhalten.

## Tests und Werkzeuge

.NET und Node.js laufen in Containern, installiert sein muss nur Docker:

    ./dev dotnet test backend.tests
    ./dev npm ci                         # einmalig
    ./dev npm test -- --watch=false
    ./dev e2e                            # ganze App im Browser, mit eigener Datenbank

Nach Änderungen an der REST-Schnittstelle die Kopie des Vertrags erneuern:

    ./dev openapi

Nach Änderungen am Architekturmodell (`docs/architektur/**/*.dsl`) die Diagramme erneuern:

    ./dev c4

Nach Änderungen am Datenmodell eine Migration erzeugen:

    ./dev dotnet tool restore            # einmalig
    ./dev dotnet ef migrations add <Name> --project backend

Migrationen werden beim Start des Backends automatisch eingespielt.

Die Testdatenbank läuft danach weiter. Beenden: `docker compose -f compose.tools.yaml down`

## Entwickeln mit Hot Reload

Benötigt zusätzlich das .NET SDK 10 und Node.js 24. In drei Terminals:

    docker compose up db
    cd backend && dotnet watch
    cd frontend && npm ci && npm start    # http://localhost:4200

Der API-Client entsteht dabei aus der `openapi.json` im Projektordner. Nach Änderungen an der
Schnittstelle `./dev openapi` ausführen und `npm start` neu starten.
