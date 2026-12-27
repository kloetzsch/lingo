# Lingo

Angular 22 (Material) → ASP.NET Core 10 (REST) → PostgreSQL 18

## Starten

Voraussetzung ist nur Docker mit dem Compose-Plugin.

    docker compose up --build

Danach läuft die App unter http://localhost:8080, die API unter http://localhost:8080/api/vocabulary.

    docker compose down       # stoppen, Daten bleiben erhalten
    docker compose down -v    # stoppen und Datenbank löschen

Die Datenbank ist auf `localhost:5432` erreichbar (Datenbank, Benutzer und Passwort: `lingo`).
Ein anderes Passwort lässt sich über `.env` setzen, siehe `.env.example`.

## Entwickeln mit Hot Reload

Benötigt zusätzlich das .NET SDK 10 und Node.js 24. In drei Terminals:

    docker compose up db
    cd backend && dotnet watch
    cd frontend && npm ci && npm start    # http://localhost:4200

Nach Änderungen am Datenmodell eine Migration erzeugen (einmalig vorher
`dotnet tool install --global dotnet-ef --version "10.*"`):

    cd backend && dotnet ef migrations add <Name>

Migrationen werden beim Start des Backends automatisch eingespielt.

Tests: `cd frontend && npm test`
