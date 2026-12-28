workspace "Lingo" "Architektur von Lingo nach dem C4-Modell." {

    !include ../regeln.dsl

    configuration {
        scope softwaresystem
    }

    model {
        !include ../gemeinsam.dsl

        !element lingo {
            spa = container "Web-App" "Oberfläche zum Üben und Verwalten; läuft im Browser." "Angular 22, TypeScript" {
                shell = component "App-Rahmen" "Kopfzeile und Navigation zwischen den Seiten." "App, Angular Router"
                startPage = component "Startseite" "Listet Lektionen mit fälligen und neuen Sätzen." "StartPage"
                practicePage = component "Übungsseite" "Führt durch eine Einheit und zeigt die Auswertung." "PracticePage"
                adminPage = component "Verwaltung" "Prüft, importiert und löscht Lektionen; kopiert den Prompt." "AdminPage"
                session = component "Übungsablauf" "Bestimmt den nächsten Satz und wiederholt falsche." "PracticeSession"
                tileAnswer = component "Kachel-Eingabe" "Antwort aus Wortkacheln zusammensetzen." "TileAnswer"
                prompt = component "Prompt-Vorlage" "Text, mit dem Claude eine Lektion erstellt." "LESSON_PROMPT"
                apiClient = component "API-Client" "Typen und Aufrufe, aus der openapi.json generiert." "ng-openapi-gen"
            }
            web = container "Webserver" "Liefert die Web-App aus und leitet /api an das Backend weiter." "nginx"
            backend = container "Backend" "REST-Schnittstelle, Auswertung und Lernplan." "ASP.NET Core 10" {
                lessonEndpoints = component "Lektions-Endpunkte" "Lektionen auflisten, prüfen, importieren, löschen." "LessonEndpoints"
                practiceEndpoints = component "Übungs-Endpunkte" "Einheiten und Wortkacheln abrufen." "PracticeEndpoints"
                attemptEndpoints = component "Antwort-Endpunkte" "Antworten werten, nachträglich anerkennen, zurücknehmen." "AttemptEndpoints"
                contract = component "API-Vertrag" "Stellt openapi.json und Swagger bereit." "OpenApi"
                lessonImport = component "Lektions-Import" "Liest und prüft das JSON, ergänzt Sätze und Übersetzungen." "LessonImport"
                unitComposer = component "Einheiten-Planer" "Wählt 15 Sätze aus und mischt Wortkacheln." "UnitComposer"
                answerChecker = component "Antwort-Prüfer" "Vergleicht wortweise und verzeiht Tippfehler." "AnswerChecker"
                learningSchedule = component "Lernplan" "Berechnet Stufe und nächste Fälligkeit." "LearningSchedule"
                calendar = component "Kalender" "Bestimmt den heutigen Tag in der eingestellten Zeitzone." "LocalCalendar"
                wordSplitter = component "Wort-Zerleger" "Zerlegt Sätze und macht Wörter vergleichbar." "WordSplitter"
                dbContext = component "Datenzugriff" "Bildet Lektionen, Sätze, Lernstand und Versuche auf Tabellen ab." "LingoDbContext, EF Core"
            }
            db = container "Datenbank" "Lektionen, Übersetzungen, Lernstand und Versuche." "PostgreSQL 18" "Datenbank"
        }

        // Kontext
        lernender -> lingo "Übt Sätze und verwaltet Lektionen mit"
        lernender -> claude "Fügt den Prompt ein und kopiert das JSON aus" "von Hand"

        // Container
        lernender -> spa "Übt Sätze und verwaltet Lektionen mit"
        web -> spa "Liefert an den Browser aus" "HTTP"
        web -> backend "Leitet /api weiter an" "HTTP"

        // Komponenten der Web-App
        lernender -> shell "Navigiert mit"
        lernender -> startPage "Wählt eine Lektion auf"
        lernender -> practicePage "Übersetzt Sätze auf"
        lernender -> adminPage "Pflegt Lektionen auf"
        shell -> startPage "Zeigt"
        shell -> practicePage "Zeigt"
        shell -> adminPage "Zeigt"
        startPage -> apiClient "Lädt Lektionen über"
        practicePage -> session "Steuert den Ablauf mit"
        practicePage -> tileAnswer "Nimmt Antworten entgegen über"
        practicePage -> apiClient "Lädt Einheiten und sendet Antworten über"
        adminPage -> prompt "Kopiert"
        adminPage -> apiClient "Importiert und löscht über"
        apiClient -> web "Ruft /api auf über" "JSON/HTTP"

        // Komponenten des Backends
        web -> lessonEndpoints "Leitet /api/lessons weiter an" "HTTP"
        web -> practiceEndpoints "Leitet /api/units und Kachel-Abrufe weiter an" "HTTP"
        web -> attemptEndpoints "Leitet /api/attempts weiter an" "HTTP"
        web -> contract "Leitet /api/docs weiter an" "HTTP"
        lessonEndpoints -> lessonImport "Prüft und übernimmt JSON mit"
        lessonEndpoints -> calendar "Fragt den heutigen Tag ab bei"
        lessonEndpoints -> dbContext "Liest und löscht über"
        practiceEndpoints -> unitComposer "Stellt Einheiten zusammen mit"
        practiceEndpoints -> calendar "Fragt den heutigen Tag ab bei"
        practiceEndpoints -> dbContext "Liest Sätze über"
        attemptEndpoints -> answerChecker "Wertet Antworten mit"
        attemptEndpoints -> learningSchedule "Berechnet die Fälligkeit mit"
        attemptEndpoints -> lessonImport "Bereinigt Antworten und ergänzt Übersetzungen mit"
        attemptEndpoints -> wordSplitter "Zerlegt Antworten mit"
        attemptEndpoints -> calendar "Bestimmt den Tag des Versuchs mit"
        attemptEndpoints -> dbContext "Liest und speichert Versuche über"
        lessonImport -> wordSplitter "Zerlegt Übersetzungen mit"
        lessonImport -> dbContext "Ergänzt Lektionen über"
        unitComposer -> wordSplitter "Vergleicht Wörter mit"
        answerChecker -> wordSplitter "Zerlegt und vergleicht mit"
        dbContext -> db "Liest und schreibt" "SQL/TCP"

        deploymentEnvironment "Docker Compose" {
            deploymentNode "Eigener Rechner" "Ports sind nur über localhost erreichbar." "Docker-Host" {
                deploymentNode "Browser" "Lädt die Web-App von localhost:8080." "Webbrowser" {
                    containerInstance spa
                }
                deploymentNode "frontend" "localhost:8080, im Container Port 80" "Docker-Container, nginx" {
                    containerInstance web
                }
                deploymentNode "backend" "Port 8080, nur im Docker-Netz" "Docker-Container, .NET 10" {
                    containerInstance backend
                }
                deploymentNode "db" "localhost:5432" "Docker-Container, postgres:18-alpine" {
                    dbInstance = containerInstance db
                }
                volume = infrastructureNode "db-data" "Bleibt bei docker compose down erhalten." "Docker-Volume"
                dbInstance -> volume "Speichert Dateien in" "Dateisystem"
            }
        }
    }

    views {
        systemContext lingo "Context" "Ebene 1: Lingo und seine Umgebung." {
            title "Context: Lingo und seine Umgebung"
            // Claude ist nur über die Person verbunden, "*" nimmt es deshalb nicht mit auf.
            include * claude
            autoLayout lr
        }

        container lingo "Container" "Ebene 2: die laufenden Teile von Lingo." {
            title "Container: die laufenden Teile von Lingo"
            include *
            autoLayout lr
        }

        component spa "Component-Web-App" "Ebene 3: Bausteine der Web-App." {
            title "Component: Web-App"
            include *
            autoLayout tb
        }

        component backend "Component-Backend" "Ebene 3: Bausteine des Backends." {
            title "Component: Backend (ohne Kalender und Wort-Zerleger)"
            include *
            // Hilfsbausteine, die fast alle nutzen; ihre Pfeile würden das Bild nur füllen.
            exclude calendar wordSplitter
            autoLayout tb
        }

        dynamic backend "Antwort-abgeben" "Ablauf: Eine Antwort wird gewertet." {
            title "Ablauf: Antwort abgeben"
            lernender -> spa "Gibt eine Übersetzung ein"
            spa -> web "POST /api/attempts"
            web -> attemptEndpoints "Leitet die Anfrage weiter"
            attemptEndpoints -> dbContext "Lädt Satz, Übersetzungen und Lernstand"
            attemptEndpoints -> answerChecker "Vergleicht die Antwort mit allen Übersetzungen"
            attemptEndpoints -> learningSchedule "Berechnet Stufe und Fälligkeit"
            attemptEndpoints -> dbContext "Speichert Versuch und Lernstand"
            autoLayout lr
        }

        deployment lingo "Docker Compose" "Deployment" "Betrieb: wo die Container laufen." {
            title "Deployment: Docker Compose auf dem eigenen Rechner"
            include *
            autoLayout lr
        }

        !include ../stile.dsl
    }
}
