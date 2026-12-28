# Architektur von Lingo nach C4

Diese Dokumentation beschreibt Lingo und dient zugleich als Beispiel, um das
[C4-Modell](https://c4model.com) kennenzulernen. Zu jedem Diagramm steht deshalb auch, welche Frage es
beantwortet, für wen es gedacht ist und welche Fehler dabei typisch sind.

## Das C4-Modell in Kürze

C4 beschreibt ein Softwaresystem auf vier Ebenen. Jede Ebene zoomt in einen Kasten der vorigen hinein:

| Ebene | Zeigt | Bei Lingo |
|---|---|---|
| 1. Context | das System, seine Nutzer und Nachbarsysteme | Lingo, die lernende Person, Claude |
| 2. Container | was einzeln läuft oder Daten speichert | Web-App, Webserver, Backend, Datenbank |
| 3. Component | die Bausteine eines Containers | z. B. Antwort-Prüfer und Lernplan |
| 4. Code | Klassen und Funktionen eines Bausteins | [bewusst weggelassen](#ebene-4-code) |

Dazu kommen ergänzende Diagramme: die [Systemlandschaft](#systemlandschaft) über mehrere Systeme,
[Abläufe](#ablauf-antwort-abgeben) und das [Deployment](#deployment).

Für die meisten Teams reichen laut [c4model.com](https://c4model.com/diagrams) Context und Container. Hier
sind mehr Diagramme enthalten, weil es ums Kennenlernen geht.

Zwei Begriffe führen leicht in die Irre:

- **Container** meint nicht Docker, sondern etwas, das laufen muss, damit das System funktioniert. Die Web-App
  im Browser ist ein Container, obwohl sie nicht in Docker läuft.
- **Component** meint eine zusammengehörige Funktion hinter einer klaren Schnittstelle, nicht jede einzelne
  Klasse und auch nicht nur Angular-Komponenten.

### Diagramme lesen

Jeder Kasten nennt Name, Art, Technik und Aufgabe. Jeder Pfeil lässt sich als Satz lesen: „Webserver – leitet
/api weiter an – Backend“. Er zeigt, wer die Beziehung auslöst, nicht unbedingt, wohin die Daten fließen.

C4 schreibt weder Farben noch Formen vor. Hier gilt:

| Farbe | Bedeutung |
|---|---|
| Dunkelblau | Person |
| Blau | Softwaresystem |
| Petrol | Container |
| Hellblau, schwarze Schrift | Component |
| Grau | externes System |
| Braun | erfunden, nur in der Systemlandschaft |

## Ebene 1: Context

**Frage:** Wer nutzt das System, und womit hängt es zusammen?
**Für:** alle, auch ohne technisches Vorwissen.

<!-- c4:Context -->
```mermaid
graph LR
  linkStyle default fill:#ffffff

  subgraph diagram ["Context: Lingo und seine Umgebung"]
    style diagram fill:#ffffff,stroke:#ffffff

    1["<div style='font-weight: bold'>Lernende Person</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Übt Übersetzungen vom<br />Deutschen ins Niederländische<br />und pflegt die Lektionen.</div>"]
    style 1 fill:#08427b,stroke:#052e56,color:#ffffff
    2["<div style='font-weight: bold'>Lingo</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>Übt eigene deutsche Sätze auf<br />Niederländisch, mit<br />Wiederholung in wachsenden<br />Abständen.</div>"]
    style 2 fill:#1168bd,stroke:#0b4884,color:#ffffff
    3["<div style='font-weight: bold'>Claude</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>KI-Assistent; erstellt aus<br />einem Prompt eine Lektion als<br />JSON.</div>"]
    style 3 fill:#6b6b6b,stroke:#4a4a4a,color:#ffffff

    1-. "<div>Übt Sätze und verwaltet<br />Lektionen mit</div><div style='font-size: 70%'></div>" .->2
    1-. "<div>Fügt den Prompt ein und<br />kopiert das JSON aus</div><div style='font-size: 70%'>[von Hand]</div>" .->3

  end
```
<!-- /c4 -->

Lingo hat eine einzige Nutzerrolle und keine Anmeldung. Wer übt, pflegt auch die Lektionen.

Zwischen Lingo und Claude gibt es absichtlich keinen Pfeil, denn die beiden Systeme sprechen nicht miteinander.
Der Prompt und das fertige JSON werden von Hand kopiert. Claude ist trotzdem eingezeichnet, weil neue Lektionen
normalerweise so entstehen.

**Typische Fehler:** Datenbanken oder Frameworks einzeichnen, die erst auf Ebene 2 gehören. Oder eine Verbindung
andeuten, die es technisch nicht gibt.

## Ebene 2: Container

**Frage:** Aus welchen laufenden Teilen besteht das System, und wie sprechen sie miteinander?
**Für:** Entwicklung, Betrieb und Architektur.

<!-- c4:Container -->
```mermaid
graph LR
  linkStyle default fill:#ffffff

  subgraph diagram ["Container: die laufenden Teile von Lingo"]
    style diagram fill:#ffffff,stroke:#ffffff

    1["<div style='font-weight: bold'>Lernende Person</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Übt Übersetzungen vom<br />Deutschen ins Niederländische<br />und pflegt die Lektionen.</div>"]
    style 1 fill:#08427b,stroke:#052e56,color:#ffffff

    subgraph 2 ["Lingo"]
      style 2 fill:#ffffff,stroke:#0b4884,color:#0b4884

      13["<div style='font-weight: bold'>Webserver</div><div style='font-size: 70%; margin-top: 0px'>[Container: nginx]</div><div style='font-size: 80%; margin-top:10px'>Liefert die Web-App aus und<br />leitet /api an das Backend<br />weiter.</div>"]
      style 13 fill:#2374ab,stroke:#185177,color:#ffffff
      14["<div style='font-weight: bold'>Backend</div><div style='font-size: 70%; margin-top: 0px'>[Container: ASP.NET Core 10]</div><div style='font-size: 80%; margin-top:10px'>REST-Schnittstelle,<br />Auswertung und Lernplan.</div>"]
      style 14 fill:#2374ab,stroke:#185177,color:#ffffff
      26[("<div style='font-weight: bold'>Datenbank</div><div style='font-size: 70%; margin-top: 0px'>[Container: PostgreSQL 18]</div><div style='font-size: 80%; margin-top:10px'>Lektionen, Übersetzungen,<br />Lernstand und Versuche.</div>")]
      style 26 fill:#2374ab,stroke:#185177,color:#ffffff
      4["<div style='font-weight: bold'>Web-App</div><div style='font-size: 70%; margin-top: 0px'>[Container: Angular 22, TypeScript]</div><div style='font-size: 80%; margin-top:10px'>Oberfläche zum Üben und<br />Verwalten; läuft im Browser.</div>"]
      style 4 fill:#2374ab,stroke:#185177,color:#ffffff
    end

    1-. "<div>Übt Sätze und verwaltet<br />Lektionen mit</div><div style='font-size: 70%'></div>" .->4
    13-. "<div>Liefert an den Browser aus</div><div style='font-size: 70%'>[HTTP]</div>" .->4
    13-. "<div>Leitet /api weiter an</div><div style='font-size: 70%'>[HTTP]</div>" .->14
    4-. "<div>Ruft /api auf über</div><div style='font-size: 70%'>[JSON/HTTP]</div>" .->13
    14-. "<div>Liest und schreibt</div><div style='font-size: 70%'>[SQL/TCP]</div>" .->26

  end
```
<!-- /c4 -->

- **Web-App:** Der Webserver liefert sie aus, danach läuft sie im Browser. Deshalb sind es zwei Container.
- **Webserver:** Er ist der einzige Zugang zur App. Weil Oberfläche und API dieselbe Adresse haben, braucht das
  Backend keine Sonderregeln für fremde Adressen (CORS).
- **Backend:** Hier liegt die Fachlogik, etwa das Bewerten von Antworten und der Lernplan.
- **Datenbank:** Nur das Backend greift darauf zu.

Web-App und Backend sind über die [openapi.json](../../openapi.json) gekoppelt, aus der die Web-App ihren
API-Client generiert. Das geschieht beim Bauen und steht deshalb in der
[README](../../README.md#architektur), nicht in diesem Laufzeit-Diagramm.

**Typische Fehler:** „Container“ mit Docker gleichsetzen. Oder Pfeile nur mit „nutzt“ beschriften und das
Protokoll weglassen.

## Ebene 3: Component

**Frage:** Welche Bausteine hat ein Container, und wer ist wofür zuständig?
**Für:** alle, die an diesem Container entwickeln.

Diese Ebene lohnt sich nur für Container mit nennenswertem Innenleben. Webserver und Datenbank haben hier kein
eigenes Diagramm.

### Backend

<!-- c4:Component-Backend -->
```mermaid
graph TB
  linkStyle default fill:#ffffff

  subgraph diagram ["Component: Backend (ohne Kalender und Wort-Zerleger)"]
    style diagram fill:#ffffff,stroke:#ffffff

    subgraph 2 ["Lingo"]
      style 2 fill:#ffffff,stroke:#0b4884,color:#0b4884

      subgraph 14 ["Backend"]
        style 14 fill:#ffffff,stroke:#185177,color:#185177

        15["<div style='font-weight: bold'>Lektions-Endpunkte</div><div style='font-size: 70%; margin-top: 0px'>[Component: LessonEndpoints]</div><div style='font-size: 80%; margin-top:10px'>Lektionen auflisten, prüfen,<br />importieren, löschen.</div>"]
        style 15 fill:#85bbf0,stroke:#5d82a8,color:#000000
        16["<div style='font-weight: bold'>Übungs-Endpunkte</div><div style='font-size: 70%; margin-top: 0px'>[Component: PracticeEndpoints]</div><div style='font-size: 80%; margin-top:10px'>Einheiten und Wortkacheln<br />abrufen.</div>"]
        style 16 fill:#85bbf0,stroke:#5d82a8,color:#000000
        17["<div style='font-weight: bold'>Antwort-Endpunkte</div><div style='font-size: 70%; margin-top: 0px'>[Component: AttemptEndpoints]</div><div style='font-size: 80%; margin-top:10px'>Antworten werten,<br />nachträglich anerkennen,<br />zurücknehmen.</div>"]
        style 17 fill:#85bbf0,stroke:#5d82a8,color:#000000
        18["<div style='font-weight: bold'>API-Vertrag</div><div style='font-size: 70%; margin-top: 0px'>[Component: OpenApi]</div><div style='font-size: 80%; margin-top:10px'>Stellt openapi.json und<br />Swagger bereit.</div>"]
        style 18 fill:#85bbf0,stroke:#5d82a8,color:#000000
        19["<div style='font-weight: bold'>Lektions-Import</div><div style='font-size: 70%; margin-top: 0px'>[Component: LessonImport]</div><div style='font-size: 80%; margin-top:10px'>Liest und prüft das JSON,<br />ergänzt Sätze und<br />Übersetzungen.</div>"]
        style 19 fill:#85bbf0,stroke:#5d82a8,color:#000000
        20["<div style='font-weight: bold'>Einheiten-Planer</div><div style='font-size: 70%; margin-top: 0px'>[Component: UnitComposer]</div><div style='font-size: 80%; margin-top:10px'>Wählt 15 Sätze aus und mischt<br />Wortkacheln.</div>"]
        style 20 fill:#85bbf0,stroke:#5d82a8,color:#000000
        21["<div style='font-weight: bold'>Antwort-Prüfer</div><div style='font-size: 70%; margin-top: 0px'>[Component: AnswerChecker]</div><div style='font-size: 80%; margin-top:10px'>Vergleicht wortweise und<br />verzeiht Tippfehler.</div>"]
        style 21 fill:#85bbf0,stroke:#5d82a8,color:#000000
        22["<div style='font-weight: bold'>Lernplan</div><div style='font-size: 70%; margin-top: 0px'>[Component: LearningSchedule]</div><div style='font-size: 80%; margin-top:10px'>Berechnet Stufe und nächste<br />Fälligkeit.</div>"]
        style 22 fill:#85bbf0,stroke:#5d82a8,color:#000000
        25["<div style='font-weight: bold'>Datenzugriff</div><div style='font-size: 70%; margin-top: 0px'>[Component: LingoDbContext, EF Core]</div><div style='font-size: 80%; margin-top:10px'>Bildet Lektionen, Sätze,<br />Lernstand und Versuche auf<br />Tabellen ab.</div>"]
        style 25 fill:#85bbf0,stroke:#5d82a8,color:#000000
      end

      13["<div style='font-weight: bold'>Webserver</div><div style='font-size: 70%; margin-top: 0px'>[Container: nginx]</div><div style='font-size: 80%; margin-top:10px'>Liefert die Web-App aus und<br />leitet /api an das Backend<br />weiter.</div>"]
      style 13 fill:#2374ab,stroke:#185177,color:#ffffff
      26[("<div style='font-weight: bold'>Datenbank</div><div style='font-size: 70%; margin-top: 0px'>[Container: PostgreSQL 18]</div><div style='font-size: 80%; margin-top:10px'>Lektionen, Übersetzungen,<br />Lernstand und Versuche.</div>")]
      style 26 fill:#2374ab,stroke:#185177,color:#ffffff
    end

    13-. "<div>Leitet /api/lessons weiter an</div><div style='font-size: 70%'>[HTTP]</div>" .->15
    13-. "<div>Leitet /api/units und<br />Kachel-Abrufe weiter an</div><div style='font-size: 70%'>[HTTP]</div>" .->16
    13-. "<div>Leitet /api/attempts weiter<br />an</div><div style='font-size: 70%'>[HTTP]</div>" .->17
    13-. "<div>Leitet /api/docs weiter an</div><div style='font-size: 70%'>[HTTP]</div>" .->18
    15-. "<div>Prüft und übernimmt JSON mit</div><div style='font-size: 70%'></div>" .->19
    15-. "<div>Liest und löscht über</div><div style='font-size: 70%'></div>" .->25
    16-. "<div>Stellt Einheiten zusammen mit</div><div style='font-size: 70%'></div>" .->20
    16-. "<div>Liest Sätze über</div><div style='font-size: 70%'></div>" .->25
    17-. "<div>Wertet Antworten mit</div><div style='font-size: 70%'></div>" .->21
    17-. "<div>Berechnet die Fälligkeit mit</div><div style='font-size: 70%'></div>" .->22
    17-. "<div>Bereinigt Antworten und<br />ergänzt Übersetzungen mit</div><div style='font-size: 70%'></div>" .->19
    17-. "<div>Liest und speichert Versuche<br />über</div><div style='font-size: 70%'></div>" .->25
    19-. "<div>Ergänzt Lektionen über</div><div style='font-size: 70%'></div>" .->25
    25-. "<div>Liest und schreibt</div><div style='font-size: 70%'>[SQL/TCP]</div>" .->26

  end
```
<!-- /c4 -->

Oben stehen die Endpunkte, darunter die Fachlogik, unten der Datenzugriff. Antwort-Prüfer, Lernplan und
Einheiten-Planer kennen die Datenbank nicht. Sie bekommen alles übergeben und lassen sich deshalb ohne Datenbank
testen.

Der Lektions-Import wird auch von den Antwort-Endpunkten genutzt: „Meine Antwort war auch richtig“ fügt eine
Übersetzung auf demselben Weg hinzu wie ein Import.

Zwei Hilfsbausteine fehlen im Bild, stehen aber im Modell: Der **Kalender** (`LocalCalendar`) liefert allen
Endpunkten den Tag in der eingestellten Zeitzone. Der **Wort-Zerleger** (`WordSplitter`) macht Wörter
vergleichbar. Ein Diagramm muss nicht vollständig sein, es soll dann aber sagen, was fehlt.

### Web-App

<!-- c4:Component-Web-App -->
```mermaid
graph TB
  linkStyle default fill:#ffffff

  subgraph diagram ["Component: Web-App"]
    style diagram fill:#ffffff,stroke:#ffffff

    1["<div style='font-weight: bold'>Lernende Person</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Übt Übersetzungen vom<br />Deutschen ins Niederländische<br />und pflegt die Lektionen.</div>"]
    style 1 fill:#08427b,stroke:#052e56,color:#ffffff

    subgraph 2 ["Lingo"]
      style 2 fill:#ffffff,stroke:#0b4884,color:#0b4884

      subgraph 4 ["Web-App"]
        style 4 fill:#ffffff,stroke:#185177,color:#185177

        10["<div style='font-weight: bold'>Kachel-Eingabe</div><div style='font-size: 70%; margin-top: 0px'>[Component: TileAnswer]</div><div style='font-size: 80%; margin-top:10px'>Antwort aus Wortkacheln<br />zusammensetzen.</div>"]
        style 10 fill:#85bbf0,stroke:#5d82a8,color:#000000
        11["<div style='font-weight: bold'>Prompt-Vorlage</div><div style='font-size: 70%; margin-top: 0px'>[Component: LESSON_PROMPT]</div><div style='font-size: 80%; margin-top:10px'>Text, mit dem Claude eine<br />Lektion erstellt.</div>"]
        style 11 fill:#85bbf0,stroke:#5d82a8,color:#000000
        12["<div style='font-weight: bold'>API-Client</div><div style='font-size: 70%; margin-top: 0px'>[Component: ng-openapi-gen]</div><div style='font-size: 80%; margin-top:10px'>Typen und Aufrufe, aus der<br />openapi.json generiert.</div>"]
        style 12 fill:#85bbf0,stroke:#5d82a8,color:#000000
        5["<div style='font-weight: bold'>App-Rahmen</div><div style='font-size: 70%; margin-top: 0px'>[Component: App, Angular Router]</div><div style='font-size: 80%; margin-top:10px'>Kopfzeile und Navigation<br />zwischen den Seiten.</div>"]
        style 5 fill:#85bbf0,stroke:#5d82a8,color:#000000
        6["<div style='font-weight: bold'>Startseite</div><div style='font-size: 70%; margin-top: 0px'>[Component: StartPage]</div><div style='font-size: 80%; margin-top:10px'>Listet Lektionen mit fälligen<br />und neuen Sätzen.</div>"]
        style 6 fill:#85bbf0,stroke:#5d82a8,color:#000000
        7["<div style='font-weight: bold'>Übungsseite</div><div style='font-size: 70%; margin-top: 0px'>[Component: PracticePage]</div><div style='font-size: 80%; margin-top:10px'>Führt durch eine Einheit und<br />zeigt die Auswertung.</div>"]
        style 7 fill:#85bbf0,stroke:#5d82a8,color:#000000
        8["<div style='font-weight: bold'>Verwaltung</div><div style='font-size: 70%; margin-top: 0px'>[Component: AdminPage]</div><div style='font-size: 80%; margin-top:10px'>Prüft, importiert und löscht<br />Lektionen; kopiert den<br />Prompt.</div>"]
        style 8 fill:#85bbf0,stroke:#5d82a8,color:#000000
        9["<div style='font-weight: bold'>Übungsablauf</div><div style='font-size: 70%; margin-top: 0px'>[Component: PracticeSession]</div><div style='font-size: 80%; margin-top:10px'>Bestimmt den nächsten Satz<br />und wiederholt falsche.</div>"]
        style 9 fill:#85bbf0,stroke:#5d82a8,color:#000000
      end

      13["<div style='font-weight: bold'>Webserver</div><div style='font-size: 70%; margin-top: 0px'>[Container: nginx]</div><div style='font-size: 80%; margin-top:10px'>Liefert die Web-App aus und<br />leitet /api an das Backend<br />weiter.</div>"]
      style 13 fill:#2374ab,stroke:#185177,color:#ffffff
    end

    1-. "<div>Navigiert mit</div><div style='font-size: 70%'></div>" .->5
    1-. "<div>Wählt eine Lektion auf</div><div style='font-size: 70%'></div>" .->6
    1-. "<div>Übersetzt Sätze auf</div><div style='font-size: 70%'></div>" .->7
    1-. "<div>Pflegt Lektionen auf</div><div style='font-size: 70%'></div>" .->8
    5-. "<div>Zeigt</div><div style='font-size: 70%'></div>" .->6
    5-. "<div>Zeigt</div><div style='font-size: 70%'></div>" .->7
    5-. "<div>Zeigt</div><div style='font-size: 70%'></div>" .->8
    6-. "<div>Lädt Lektionen über</div><div style='font-size: 70%'></div>" .->12
    7-. "<div>Steuert den Ablauf mit</div><div style='font-size: 70%'></div>" .->9
    7-. "<div>Nimmt Antworten entgegen über</div><div style='font-size: 70%'></div>" .->10
    7-. "<div>Lädt Einheiten und sendet<br />Antworten über</div><div style='font-size: 70%'></div>" .->12
    8-. "<div>Kopiert</div><div style='font-size: 70%'></div>" .->11
    8-. "<div>Importiert und löscht über</div><div style='font-size: 70%'></div>" .->12
    12-. "<div>Ruft /api auf über</div><div style='font-size: 70%'>[JSON/HTTP]</div>" .->13

  end
```
<!-- /c4 -->

Die drei Seiten sprechen nur über den generierten API-Client mit dem Backend. Der Übungsablauf entscheidet, welcher
Satz als Nächstes kommt, und enthält selbst keine Oberfläche und keine Aufrufe.

**Typische Fehler:** Jede Klasse einzeichnen. Oder dieses Diagramm von Hand pflegen, obwohl sich der Code
wöchentlich ändert. Von den Ebenen 1 bis 3 veraltet diese am schnellsten.

## Ebene 4: Code

Diese Ebene zeigt Klassen und ihre Beziehungen, etwa als UML. Sie fehlt hier absichtlich: Der Code ist
selbst die genaueste Quelle, und eine Entwicklungsumgebung kann solche Bilder bei Bedarf erzeugen. Sinnvoll ist
die Ebene höchstens für besonders wichtige oder schwierige Stellen.

Wer bei Lingo so tief einsteigen will, beginnt am besten mit [Entities.cs](../../backend/Entities.cs)
(Datenmodell) und [AnswerChecker.cs](../../backend/AnswerChecker.cs) (Bewertung).

## Ablauf: Antwort abgeben

**Frage:** Wie arbeiten die Teile in einem bestimmten Fall zusammen?
**Für:** Entwicklung, vor allem bei Abläufen, die man dem Code schwer ansieht.

<!-- c4:Antwort-abgeben -->
```mermaid
graph LR
  linkStyle default fill:#ffffff

  subgraph diagram ["Ablauf: Antwort abgeben"]
    style diagram fill:#ffffff,stroke:#ffffff

    1["<div style='font-weight: bold'>Lernende Person</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Übt Übersetzungen vom<br />Deutschen ins Niederländische<br />und pflegt die Lektionen.</div>"]
    style 1 fill:#08427b,stroke:#052e56,color:#ffffff

    subgraph 2 ["Lingo"]
      style 2 fill:#ffffff,stroke:#0b4884,color:#0b4884

      subgraph 14 ["Backend"]
        style 14 fill:#ffffff,stroke:#185177,color:#185177

        17["<div style='font-weight: bold'>Antwort-Endpunkte</div><div style='font-size: 70%; margin-top: 0px'>[Component: AttemptEndpoints]</div><div style='font-size: 80%; margin-top:10px'>Antworten werten,<br />nachträglich anerkennen,<br />zurücknehmen.</div>"]
        style 17 fill:#85bbf0,stroke:#5d82a8,color:#000000
        21["<div style='font-weight: bold'>Antwort-Prüfer</div><div style='font-size: 70%; margin-top: 0px'>[Component: AnswerChecker]</div><div style='font-size: 80%; margin-top:10px'>Vergleicht wortweise und<br />verzeiht Tippfehler.</div>"]
        style 21 fill:#85bbf0,stroke:#5d82a8,color:#000000
        22["<div style='font-weight: bold'>Lernplan</div><div style='font-size: 70%; margin-top: 0px'>[Component: LearningSchedule]</div><div style='font-size: 80%; margin-top:10px'>Berechnet Stufe und nächste<br />Fälligkeit.</div>"]
        style 22 fill:#85bbf0,stroke:#5d82a8,color:#000000
        25["<div style='font-weight: bold'>Datenzugriff</div><div style='font-size: 70%; margin-top: 0px'>[Component: LingoDbContext, EF Core]</div><div style='font-size: 80%; margin-top:10px'>Bildet Lektionen, Sätze,<br />Lernstand und Versuche auf<br />Tabellen ab.</div>"]
        style 25 fill:#85bbf0,stroke:#5d82a8,color:#000000
      end

      13["<div style='font-weight: bold'>Webserver</div><div style='font-size: 70%; margin-top: 0px'>[Container: nginx]</div><div style='font-size: 80%; margin-top:10px'>Liefert die Web-App aus und<br />leitet /api an das Backend<br />weiter.</div>"]
      style 13 fill:#2374ab,stroke:#185177,color:#ffffff
      4["<div style='font-weight: bold'>Web-App</div><div style='font-size: 70%; margin-top: 0px'>[Container: Angular 22, TypeScript]</div><div style='font-size: 80%; margin-top:10px'>Oberfläche zum Üben und<br />Verwalten; läuft im Browser.</div>"]
      style 4 fill:#2374ab,stroke:#185177,color:#ffffff
    end

    1["<div style='font-weight: bold'>Lernende Person</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Übt Übersetzungen vom<br />Deutschen ins Niederländische<br />und pflegt die Lektionen.</div>"]
    style 1 fill:#08427b,stroke:#052e56,color:#ffffff
    4["<div style='font-weight: bold'>Web-App</div><div style='font-size: 70%; margin-top: 0px'>[Container: Angular 22, TypeScript]</div><div style='font-size: 80%; margin-top:10px'>Oberfläche zum Üben und<br />Verwalten; läuft im Browser.</div>"]
    style 4 fill:#2374ab,stroke:#185177,color:#ffffff
    13["<div style='font-weight: bold'>Webserver</div><div style='font-size: 70%; margin-top: 0px'>[Container: nginx]</div><div style='font-size: 80%; margin-top:10px'>Liefert die Web-App aus und<br />leitet /api an das Backend<br />weiter.</div>"]
    style 13 fill:#2374ab,stroke:#185177,color:#ffffff

    1-. "<div>1. Gibt eine Übersetzung ein</div><div style='font-size: 70%'></div>" .->4
    4-. "<div>2. POST /api/attempts</div><div style='font-size: 70%'>[JSON/HTTP]</div>" .->13
    13-. "<div>3. Leitet die Anfrage weiter</div><div style='font-size: 70%'>[HTTP]</div>" .->17
    17-. "<div>4. Lädt Satz, Übersetzungen<br />und Lernstand</div><div style='font-size: 70%'></div>" .->25
    17-. "<div>5. Vergleicht die Antwort mit<br />allen Übersetzungen</div><div style='font-size: 70%'></div>" .->21
    17-. "<div>6. Berechnet Stufe und<br />Fälligkeit</div><div style='font-size: 70%'></div>" .->22
    17-. "<div>7. Speichert Versuch und<br />Lernstand</div><div style='font-size: 70%'></div>" .->25

  end
```
<!-- /c4 -->

Die Zahlen geben die Reihenfolge an. Drei Regeln stecken in diesem Ablauf:

- Die Web-App vergibt die Id des Versuchs. Geht die Antwort des Servers verloren, kann sie dieselbe Anfrage
  noch einmal senden, ohne dass der Versuch doppelt zählt.
- Der Versuch merkt sich den Lernstand davor. So lässt sich die Wertung nachträglich ändern.
- Wiederholungen innerhalb derselben Einheit ändern den Lernstand nicht. Schritt 6 entfällt dann.

**Typische Fehler:** Jeden Ablauf zeichnen. Es genügen die wenigen, die wichtig oder überraschend sind.

## Deployment

**Frage:** Wo läuft was?
**Für:** Betrieb und Entwicklung.

<!-- c4:Deployment -->
```mermaid
graph LR
  linkStyle default fill:#ffffff

  subgraph diagram ["Deployment: Docker Compose auf dem eigenen Rechner"]
    style diagram fill:#ffffff,stroke:#ffffff

    subgraph 69 ["Eigener Rechner"]
      style 69 fill:#ffffff,stroke:#444444,color:#000000

      subgraph 70 ["Browser"]
        style 70 fill:#ffffff,stroke:#444444,color:#000000

        71["<div style='font-weight: bold'>Web-App</div><div style='font-size: 70%; margin-top: 0px'>[Container: Angular 22, TypeScript]</div><div style='font-size: 80%; margin-top:10px'>Oberfläche zum Üben und<br />Verwalten; läuft im Browser.</div>"]
        style 71 fill:#2374ab,stroke:#185177,color:#ffffff
      end

      subgraph 72 ["frontend"]
        style 72 fill:#ffffff,stroke:#444444,color:#000000

        73["<div style='font-weight: bold'>Webserver</div><div style='font-size: 70%; margin-top: 0px'>[Container: nginx]</div><div style='font-size: 80%; margin-top:10px'>Liefert die Web-App aus und<br />leitet /api an das Backend<br />weiter.</div>"]
        style 73 fill:#2374ab,stroke:#185177,color:#ffffff
      end

      subgraph 76 ["backend"]
        style 76 fill:#ffffff,stroke:#444444,color:#000000

        77["<div style='font-weight: bold'>Backend</div><div style='font-size: 70%; margin-top: 0px'>[Container: ASP.NET Core 10]</div><div style='font-size: 80%; margin-top:10px'>REST-Schnittstelle,<br />Auswertung und Lernplan.</div>"]
        style 77 fill:#2374ab,stroke:#185177,color:#ffffff
      end

      subgraph 79 ["db"]
        style 79 fill:#ffffff,stroke:#444444,color:#000000

        80[("<div style='font-weight: bold'>Datenbank</div><div style='font-size: 70%; margin-top: 0px'>[Container: PostgreSQL 18]</div><div style='font-size: 80%; margin-top:10px'>Lektionen, Übersetzungen,<br />Lernstand und Versuche.</div>")]
        style 80 fill:#2374ab,stroke:#185177,color:#ffffff
      end

      82["<div style='font-weight: bold'>db-data</div><div style='font-size: 70%; margin-top: 0px'>[Infrastructure Node: Docker-Volume]</div><div style='font-size: 80%; margin-top:10px'>Bleibt bei docker compose<br />down erhalten.</div>"]
      style 82 fill:#ffffff,stroke:#b2b2b2,color:#000000
    end

    73-. "<div>Liefert an den Browser aus</div><div style='font-size: 70%'>[HTTP]</div>" .->71
    71-. "<div>Ruft /api auf über</div><div style='font-size: 70%'>[JSON/HTTP]</div>" .->73
    73-. "<div>Leitet /api weiter an</div><div style='font-size: 70%'>[HTTP]</div>" .->77
    77-. "<div>Liest und schreibt</div><div style='font-size: 70%'>[SQL/TCP]</div>" .->80
    80-. "<div>Speichert Dateien in</div><div style='font-size: 70%'>[Dateisystem]</div>" .->82

  end
```
<!-- /c4 -->

Die Container aus Ebene 2 tauchen hier wieder auf, diesmal an ihrem Laufzeitort. Pro Umgebung gibt es ein eigenes
Diagramm. Lingo hat nur eine, bei einem Produkt wären es zum Beispiel Test und Produktion.

- App und Datenbank sind nur vom eigenen Rechner aus erreichbar, das Backend nur über den Webserver.
- Beim Start spielt das Backend ausstehende Datenbank-Migrationen ein. Das passt zu genau einer Backend-Instanz.
- Die Daten liegen im Volume `db-data`. `docker compose down -v` löscht sie.

## Systemlandschaft

**Frage:** Welche Systeme gibt es, wem gehören sie, und wie hängen sie zusammen?
**Für:** alle Teams, dazu Architektur und Management.

> **Alles Braune ist erfunden**, ebenso jeder Pfeil zwischen Lingo und einem anderen System. In Wirklichkeit steht
> Lingo für sich allein. Das Beispiel zeigt, wie ein kleines System in einer größeren Landschaft aussähe.

<!-- c4:Landschaft -->
```mermaid
graph LR
  linkStyle default fill:#ffffff

  subgraph diagram ["System Landscape: erfundene Sprachschule"]
    style diagram fill:#ffffff,stroke:#ffffff

    subgraph group1 ["Team Finanzen"]
      style group1 fill:#ffffff,stroke:#444444,color:#444444,stroke-dasharray:5

      7["<div style='font-weight: bold'>Abrechnung</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>Schreibt Rechnungen und<br />überwacht Zahlungen.</div>"]
      style 7 fill:#8a5a00,stroke:#603e00,color:#ffffff
    end

    subgraph group2 ["Team Kurse"]
      style group2 fill:#ffffff,stroke:#444444,color:#444444,stroke-dasharray:5

      5["<div style='font-weight: bold'>Kursverwaltung</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>Verwaltet Kurse, Termine und<br />Anmeldungen.</div>"]
      style 5 fill:#8a5a00,stroke:#603e00,color:#ffffff
    end

    subgraph group3 ["Team Plattform"]
      style group3 fill:#ffffff,stroke:#444444,color:#444444,stroke-dasharray:5

      6["<div style='font-weight: bold'>Kundenkonto</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>Verwaltet Benutzer und<br />Anmeldung für alle Systeme.</div>"]
      style 6 fill:#8a5a00,stroke:#603e00,color:#ffffff
    end

    1["<div style='font-weight: bold'>Lernende Person</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Übt Übersetzungen vom<br />Deutschen ins Niederländische<br />und pflegt die Lektionen.</div>"]
    style 1 fill:#08427b,stroke:#052e56,color:#ffffff
    2["<div style='font-weight: bold'>Lingo</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>Übt eigene deutsche Sätze auf<br />Niederländisch, mit<br />Wiederholung in wachsenden<br />Abständen.</div>"]
    style 2 fill:#1168bd,stroke:#0b4884,color:#ffffff
    3["<div style='font-weight: bold'>Claude</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>KI-Assistent; erstellt aus<br />einem Prompt eine Lektion als<br />JSON.</div>"]
    style 3 fill:#6b6b6b,stroke:#4a4a4a,color:#ffffff
    4["<div style='font-weight: bold'>Kursleitung</div><div style='font-size: 70%; margin-top: 0px'>[Person]</div><div style='font-size: 80%; margin-top:10px'>Plant Kurse und betreut<br />Teilnehmende.</div>"]
    style 4 fill:#8a5a00,stroke:#603e00,color:#ffffff
    8["<div style='font-weight: bold'>Zahlungsdienst</div><div style='font-size: 70%; margin-top: 0px'>[Software System]</div><div style='font-size: 80%; margin-top:10px'>Externer Anbieter; wickelt<br />Kartenzahlungen ab.</div>"]
    style 8 fill:#8a5a00,stroke:#603e00,color:#ffffff

    1-. "<div>Lässt Lektionen erstellen mit</div><div style='font-size: 70%'></div>" .->3
    1-. "<div>Meldet sich zu Kursen an über</div><div style='font-size: 70%'></div>" .->5
    4-. "<div>Plant Kurse mit</div><div style='font-size: 70%'></div>" .->5
    5-. "<div>Übergibt Lektionen zum Kurs<br />an</div><div style='font-size: 70%'>[JSON/HTTPS]</div>" .->2
    5-. "<div>Meldet Buchungen an</div><div style='font-size: 70%'>[Ereignis]</div>" .->7
    2-. "<div>Prüft Anmeldungen über</div><div style='font-size: 70%'>[OpenID Connect]</div>" .->6
    5-. "<div>Prüft Anmeldungen über</div><div style='font-size: 70%'>[OpenID Connect]</div>" .->6
    7-. "<div>Zieht Beträge ein über</div><div style='font-size: 70%'>[JSON/HTTPS]</div>" .->8
    1-. "<div>Übt Sätze mit</div><div style='font-size: 70%'></div>" .->2

  end
```
<!-- /c4 -->

Die Landschaft ist ein Context-Diagramm ohne ein System im Mittelpunkt. Sie gehört nicht zu den vier Ebenen, ist
über Teamgrenzen hinweg aber oft das nützlichste Bild. Hier lässt sich zum Beispiel ablesen:

- Fällt das Kundenkonto aus, sind Kursverwaltung und Lingo betroffen.
- Ändert Team Kurse das Format der Lektionen, muss es sich mit den Zuständigen für Lingo abstimmen.
- Claude, Zahlungsdienst und Lingo haben kein Team. Bei den ersten beiden ist das richtig, weil sie extern sind.
  Bei Lingo wäre es eine Lücke, die man klären müsste.

**Typische Fehler:** Das Innere der Systeme zeigen. Dafür hat jedes System sein eigenes Container-Diagramm.

## Übertragen auf viele Teams

### Modell statt Bilder

Die Diagramme sind nicht gezeichnet, sondern aus einem Textmodell in der
[Structurizr DSL](https://docs.structurizr.com/dsl) erzeugt. Namen und Beziehungen stehen darin nur einmal. Wird
ein System umbenannt, ändern sich beim nächsten Export alle Diagramme mit.

Die Dateien sind so aufgeteilt, wie es auch mit mehreren Teams ginge:

| Datei | Inhalt | Zuständig wäre |
|---|---|---|
| [gemeinsam.dsl](gemeinsam.dsl) | Systeme und Personen, die mehrere Modelle verwenden | alle gemeinsam |
| [stile.dsl](stile.dsl) | Farben und Formen | alle gemeinsam |
| [regeln.dsl](regeln.dsl) | welche Angaben Structurizr als fehlend meldet | alle gemeinsam |
| [lingo/workspace.dsl](lingo/workspace.dsl) | ein System mit Containern und Bausteinen | das Team des Systems |
| [landschaft/workspace.dsl](landschaft/workspace.dsl) | die Systeme und ihre Beziehungen, ohne Innenleben | z. B. eine Architekturrunde |

Structurizr [empfiehlt](https://docs.structurizr.com/workspaces/scope) ein Modell pro System und daneben eines
oder mehrere für die Landschaft.

### Vorher klären

- **Was ist ein System?** Das ist meist die schwierigste Frage. Eine brauchbare Faustregel: Was ein Team
  verantwortet und als Ganzes weiterentwickelt, ist ein System.
- **Wem gehört es?** Jedes System braucht genau ein zuständiges Team. Lücken sind selbst eine wichtige Erkenntnis.
- **Wie heißen die Dinge?** Ohne gemeinsame Namen taucht dasselbe System mehrfach auf.
- **Wer beschreibt eine Verbindung?** Zum Beispiel immer das Team, das die andere Seite aufruft.
- **Wie tief geht es?** Vorschlag: Context und Container für alle verpflichtend, Component freiwillig.
- **Wie bleibt es aktuell?** Am besten liegt das Modell beim Code und wird im selben Pull Request geändert.

### Klein anfangen

1. Zwei oder drei Teams, deren Systeme miteinander sprechen, zeichnen je ein Context- und ein Container-Diagramm.
2. Gemeinsam vergleichen: Passen Namen und Verbindungen auf beiden Seiten zusammen?
3. Daraus die erste Landschaft bauen und Regeln festlegen, erst danach weitere Teams dazunehmen.

### Was C4 nicht leistet

C4 beschreibt den Aufbau. Nicht enthalten sind die Gründe für Entscheidungen (dafür eignen sich kurze
Entscheidungsprotokolle, „ADRs“), Geschäftsprozesse, Datenmodelle und Qualitätsziele. Es zeigt auch nur, was
jemand eingetragen hat. Bei Lingo meldet `./dev c4` zwar Bausteine, die im Modell fehlen. Ob Beziehungen und
Beschreibungen stimmen, prüft aber niemand automatisch.

## Diagramme ändern

Wann eine Anpassung nötig ist, steht in der [AGENTS.md](../../AGENTS.md).

1. Das Modell in den `.dsl`-Dateien ändern, nicht die Mermaid-Blöcke in dieser Datei. Die werden überschrieben.
2. `./dev c4` prüft das Modell, meldet fehlende Bausteine und erneuert die Diagramme hier.
3. Modell und Dokumentation zusammen einchecken.

`./dev c4-ansehen lingo` oder `./dev c4-ansehen landschaft` zeigt die Diagramme unter http://localhost:8081 in
Structurizr. Dort kann man auch von Ebene zu Ebene klicken. Benötigt wird nur Docker.
