workspace "Landschaft einer Sprachschule" "Erfundenes Beispiel: Lingo als ein System unter mehreren." {

    !include ../regeln.dsl

    configuration {
        scope landscape
    }

    model {
        !include ../gemeinsam.dsl

        kursleitung = person "Kursleitung" "Plant Kurse und betreut Teilnehmende." "Erfunden"

        group "Team Kurse" {
            kurse = softwareSystem "Kursverwaltung" "Verwaltet Kurse, Termine und Anmeldungen." "Erfunden"
        }
        group "Team Plattform" {
            konto = softwareSystem "Kundenkonto" "Verwaltet Benutzer und Anmeldung für alle Systeme." "Erfunden"
        }
        group "Team Finanzen" {
            rechnung = softwareSystem "Abrechnung" "Schreibt Rechnungen und überwacht Zahlungen." "Erfunden"
        }
        zahlung = softwareSystem "Zahlungsdienst" "Externer Anbieter; wickelt Kartenzahlungen ab." "Erfunden"

        lernender -> lingo "Übt Sätze mit"
        lernender -> claude "Lässt Lektionen erstellen mit"
        lernender -> kurse "Meldet sich zu Kursen an über"
        kursleitung -> kurse "Plant Kurse mit"
        kurse -> lingo "Übergibt Lektionen zum Kurs an" "JSON/HTTPS"
        kurse -> rechnung "Meldet Buchungen an" "Ereignis"
        lingo -> konto "Prüft Anmeldungen über" "OpenID Connect"
        kurse -> konto "Prüft Anmeldungen über" "OpenID Connect"
        rechnung -> zahlung "Zieht Beträge ein über" "JSON/HTTPS"
    }

    views {
        systemLandscape "Landschaft" "Erfunden: Systeme einer Sprachschule und die Teams dahinter." {
            title "System Landscape: erfundene Sprachschule"
            include *
            autoLayout lr
        }

        !include ../stile.dsl
    }
}
