# Hinweise für die Arbeit an Lingo

Überblick, Befehle und der Weg für Änderungen an der REST-Schnittstelle stehen in der [README](README.md).

## Spezifikation (Gherkin)

Was die App tut, steht in [`spec/`](spec). Jede Arbeit an ihrem Verhalten beginnt dort. Der Nutzer arbeitet an der
Spezifikation, das Programmieren übernimmt weitgehend die KI.

1. `spec/` ist maßgeblich für das Verhalten der App.
2. Änderungen am Verhalten beginnen in `spec/`. Neue oder geänderte Szenarien gibt der Nutzer frei, erst dann
   entsteht Code.
3. Brainstorming ergibt zuerst geänderte Szenarien in `spec/`. Ein Entwurf in `docs/superpowers/specs` entsteht nur
   zusätzlich, wenn technische Entscheidungen festzuhalten sind.
4. Freigegebene Szenarien nie von sich aus ändern, auch nicht, damit ein Test grün wird. Passt eines nicht zum Code
   oder ist es unklar, nachfragen.
5. Schritte im Testcode prüfen genau das, was im Szenario steht.
6. Spezifikation und Code kommen gemeinsam nach `main`.
7. Was auf `main` steht, ist freigegeben. Neue oder geänderte Szenarien auf einem Branch brauchen das
   ausdrückliche Ja des Nutzers.
8. Verhalten, das kein Szenario beschreibt, bleibt, wie es ist. Statt es zu ändern oder zu entfernen, nachfragen
   oder ein Szenario vorschlagen.

### Szenarien schreiben

- Auf Deutsch, aus Sicht des Lernenden. Jede Datei beginnt mit `# language: de` und erklärt unter `Funktionalität`
  in ein bis zwei Sätzen ihren Zweck.
- Szenarien stehen unter einer `Regel`, gleichartige Fälle sind ein `Szenariogrundriss`.
- Zwischen der Beschreibung eines Szenarios und seinem ersten Schritt steht eine Leerzeile.
- Keine IDs, Stufen, Klickfolgen oder JSON-Felder (außer beim Importformat): statt „Stufe 3“ steht „in 7 Tagen wieder
  fällig“. Beschriftungen von Knöpfen nur, wenn es auf sie ankommt.
- `@browser` ist das einzige erlaubte Tag. Es steht nur, wo es auf die Oberfläche ankommt. Alles andere prüft das
  Backend.

### Schritte umsetzen

- Szenarien ohne `@browser`: `backend.tests/Spec/`. Szenarien mit `@browser`: `e2e/steps/`.
- Vorhandene Formulierungen von Schritten wiederverwenden, bevor neue entstehen.
- Ein Schritt prüft seinen Satz, nicht mehr und nicht weniger. Meldungen vergleicht er vollständig.
- Dass etwas nicht passiert oder nicht zu sehen ist, prüft er erst, wenn die Seite reagiert hat.

Die Tests außerhalb von `spec/` bleiben für technisches Verhalten und für das, was kein Szenario beschreibt.
Vor dem Abschluss beide Läufe ausführen: `./dev dotnet test backend.tests` und `./dev e2e`. `@browser`-Szenarien
laufen nie über `dotnet test`, und „No test matches the given testcase filter“ ist kein Bestehen. Mehr in der
[README](README.md#spezifikation).

## Fehlerbehandlung im Backend

- Erwartbare Fehler (ungültige Eingabe, nicht gefunden, Konflikt) sind Rückgabewerte, keine eigenen Exceptions.
  Endpunkte geben sie als `Results<…>` zurück.
- `catch` steht nur dort, wo eine Bibliothek bei erwartbaren Fehlern wirft, fängt gezielt deren Typen und macht
  daraus sofort einen Rückgabewert. Beispiel: `LessonImport.Parse`.
- Ausfälle und Programmierfehler laufen als Exception durch. ASP.NET Core protokolliert sie und antwortet mit
  Status 500, die Meldung für den Nutzer zeigt das Frontend.

## Architekturdokumentation (C4)

Das Modell liegt in `docs/architektur/**/*.dsl`, die Erklärungen in
[docs/architektur/README.md](docs/architektur/README.md).

Im selben Commit anpassen, wenn sich eines davon ändert:

- Nutzerrollen oder Nachbarsysteme → Context
- Dienste, Datenbanken oder Protokolle → Container
- Bausteine in Backend oder Web-App: neu, entfernt, umbenannt, andere Aufgabe oder Abhängigkeit → Component
- Ablauf beim Abgeben einer Antwort → Ablauf
- `compose.yaml`: Ports, Volumes, Container → Deployment

Nicht nötig bei Fehlerbehebungen, Gestaltung und Umbauten innerhalb eines Bausteins.

Danach `./dev c4` ausführen und den Text in der README der Architektur prüfen. Mermaid-Blöcke nie von Hand
ändern, sie werden überschrieben.

`./dev c4` und damit die CI melden Bausteine, die im Modell fehlen. Entfernte Bausteine, geänderte Beziehungen und
veraltete Beschreibungen erkennen sie nicht. Dateien, die kein Baustein sind, stehen als Ausnahme in `dev`.

Pläne für neue Funktionen enthalten einen Schritt für die C4-Doku oder begründen, warum er entfällt.
