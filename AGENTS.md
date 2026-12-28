# Hinweise für die Arbeit an Lingo

Überblick, Befehle und der Weg für Änderungen an der REST-Schnittstelle stehen in der [README](README.md).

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
