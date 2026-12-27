# Lingo

Private Lernseite: eigene deutsche Sätze ins Niederländische übersetzen, in Einheiten zu 15 Sätzen
und mit Wiederholung in wachsenden Abständen.

Angular 22 (Material) → ASP.NET Core 10 (REST) → PostgreSQL 18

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
