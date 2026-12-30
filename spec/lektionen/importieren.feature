# language: de
Funktionalität: Lektion importieren
  Lektionen entstehen als JSON, meist mit Hilfe von Claude. Vor dem Import zeigt eine Prüfung, was sich
  ändern würde und ob etwas nicht stimmt.

  Regel: Eine Lektion besteht aus einem Titel und Sätzen mit allen erlaubten Übersetzungen

    Szenario: Lektion anlegen
      Wenn ich dieses JSON importiere:
        """
        {
          "title": "Im Restaurant",
          "sentences": [
            {
              "de": "Hat es geschmeckt?",
              "nl": ["Heeft het gesmaakt?", "Was het lekker?"]
            },
            {
              "de": "Die Rechnung, bitte.",
              "nl": ["De rekening, alstublieft."]
            }
          ]
        }
        """
      Dann enthält die Lektion "Im Restaurant" diese Sätze:
        | Deutsch              | Niederländisch                        |
        | Hat es geschmeckt?   | Heeft het gesmaakt? / Was het lekker? |
        | Die Rechnung, bitte. | De rekening, alstublieft.             |

  Regel: Die Prüfung zeigt Titel und Satzzahl, bei einer vorhandenen Lektion auch das Neue, und speichert nichts

    Szenario: Neue Lektion prüfen
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen prüfe:
        | Deutsch              | Niederländisch            |
        | Hat es geschmeckt?   | Heeft het gesmaakt?       |
        | Die Rechnung, bitte. | De rekening, alstublieft. |
      Dann zeigt die Prüfung:
        | Titel         | Sätze |
        | Im Restaurant | 2     |
      Und es ist nichts gespeichert

    Szenario: Ergänzung einer vorhandenen Lektion prüfen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch            | Niederländisch      |
        | Hat es geschmeckt? | Heeft het gesmaakt? |
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen prüfe:
        | Deutsch              | Niederländisch                        |
        | Hat es geschmeckt?   | Heeft het gesmaakt? / Was het lekker? |
        | Die Rechnung, bitte. | De rekening, alstublieft.             |
      Dann zeigt die Prüfung:
        | Titel         | Sätze | neue Sätze | neue Übersetzungen |
        | Im Restaurant | 2     | 1          | 1                  |

  @browser
  Regel: Ein einzelner Satz steht in der Einzahl

    Szenario: Lektion mit einem Satz prüfen
      Angenommen ich habe das JSON der Lektion "Im Restaurant" mit 1 Satz eingefügt
      Wenn ich es prüfe
      Dann sehe ich "✓ „Im Restaurant“, 1 Satz, keine Fehler"

    Szenario: Lektion um einen Satz und eine Übersetzung ergänzen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch            | Niederländisch      |
        | Hat es geschmeckt? | Heeft het gesmaakt? |
      Und ich habe das JSON der Lektion "Im Restaurant" mit diesen Sätzen eingefügt:
        | Deutsch            | Niederländisch  |
        | Hat es geschmeckt? | Was het lekker? |
        | Ich will Tee.      | Ik wil thee.    |
      Wenn ich es prüfe
      Dann sehe ich "Lektion gibt es schon: 1 neuer Satz, 1 neue Übersetzung"

  @browser
  Regel: Importieren lässt sich nur, was unverändert und ohne Fehler geprüft ist

    Szenario: Vor der Prüfung
      Wenn ich das JSON einer Lektion einfüge
      Dann kann ich es noch nicht importieren

    Szenario: Nach einer Prüfung ohne Fehler
      Angenommen ich habe das JSON der Lektion "Im Restaurant" mit 2 Sätzen eingefügt
      Wenn ich es prüfe
      Dann sehe ich "✓ „Im Restaurant“, 2 Sätze, keine Fehler"
      Und ich kann es importieren

    Szenario: Nach einer Prüfung mit Fehlern
      Angenommen ich habe das JSON einer Lektion ohne Titel eingefügt
      Wenn ich es prüfe
      Dann kann ich es noch nicht importieren
      Und dabei steht "Der Titel fehlt."

    Szenario: JSON nach der Prüfung geändert
      Angenommen ich habe das JSON einer Lektion ohne Fehler geprüft
      Wenn ich es ändere
      Dann kann ich es noch nicht importieren

  @browser
  Regel: Nach dem Import ist das Feld leer und die Lektion steht in der Liste

    Szenario: Geprüfte Lektion importieren
      Angenommen ich habe das JSON der Lektion "Im Restaurant" mit 2 Sätzen eingefügt
      Wenn ich es prüfe
      Und ich es importiere
      Dann sehe ich "„Im Restaurant“ importiert"
      Und das Feld für das JSON ist leer
      Und die Lektion "Im Restaurant" steht in der Liste

  Regel: Fehler nennen die Ursache und die Nummer des Satzes

    Szenariogrundriss: JSON mit Fehler
      Wenn ich dieses JSON prüfe:
        """
        <JSON>
        """
      Dann erscheint der Fehler: <Fehler>

      Beispiele: Aufbau der Lektion
        | JSON                                                  | Fehler                                                |
        | Hier ist deine Lektion!                               | Das ist kein gültiges JSON.                           |
        | []                                                    | Erwartet wird ein Objekt mit "title" und "sentences". |
        | {"sentences": [{"de": "Danke!", "nl": ["Bedankt!"]}]} | Der Titel fehlt.                                      |
        | {"title": "Höflich", "sentences": []}                 | Die Lektion enthält keine Sätze.                      |

      Beispiele: Einzelne Sätze
        | JSON                                                                                                               | Fehler                                                              |
        | {"title": "Höflich", "sentences": ["Danke!"]}                                                                      | Satz 1: Erwartet wird ein Objekt mit "de" und "nl".                 |
        | {"title": "Höflich", "sentences": [{"de": " ", "nl": ["Bedankt!"]}]}                                               | Satz 1: Der deutsche Text fehlt.                                    |
        | {"title": "Höflich", "sentences": [{"de": "Danke!", "nl": ["Bedankt!"]}, {"de": "Bitte!", "nl": "Graag gedaan!"}]} | Satz 2: "nl" muss eine Liste mit mindestens einer Übersetzung sein. |
        | {"title": "Höflich", "sentences": [{"de": "Danke!", "nl": []}]}                                                    | Satz 1: "nl" muss eine Liste mit mindestens einer Übersetzung sein. |
        | {"title": "Höflich", "sentences": [{"de": "Danke!", "nl": ["?"]}]}                                                 | Satz 1: Eine Übersetzung ist leer.                                  |

    Szenariogrundriss: Zu langer Text
      Wenn ich eine Lektion prüfe, in der <Text> <Zeichen> Zeichen lang ist
      Dann erscheint der Fehler: <Fehler>

      Beispiele:
        | Text                    | Zeichen | Fehler                                       |
        | der Titel               | 201     | Der Titel ist länger als 200 Zeichen.        |
        | der erste deutsche Satz | 501     | Satz 1: Ein Text ist länger als 500 Zeichen. |
        | die erste Übersetzung   | 501     | Satz 1: Ein Text ist länger als 500 Zeichen. |

  Regel: Enthält das JSON einen Fehler, wird nichts davon importiert

    Szenario: Nur einer von zwei Sätzen ist fehlerhaft
      Wenn ich dieses JSON importiere:
        """
        {
          "title": "Höflich",
          "sentences": [
            { "de": "Danke!", "nl": ["Bedankt!"] },
            { "de": "", "nl": ["Graag gedaan!"] }
          ]
        }
        """
      Dann erscheint der Fehler: Satz 2: Der deutsche Text fehlt.
      Und es ist nichts gespeichert

  Regel: Hinweise verhindern den Import nicht

    Szenario: Weniger als 15 Sätze
      Wenn ich eine Lektion mit 14 Sätzen importiere
      Dann erscheint der Hinweis: Die Lektion hat weniger als 15 Sätze, Einheiten werden kürzer.
      Und die Lektion hat danach 14 Sätze

    Szenario: Eine kleine Lektion auf 15 Sätze ergänzen
      Angenommen ich habe eine Lektion mit 14 Sätzen importiert
      Wenn ich für sie 1 weiteren Satz importiere
      Dann erscheint kein Hinweis

    Szenario: Derselbe deutsche Satz kommt mehrfach vor
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen importiere:
        | Deutsch            | Niederländisch      |
        | Hat es geschmeckt? | Heeft het gesmaakt? |
        | Hat es geschmeckt? | Was het lekker?     |
      Dann erscheint der Hinweis: „Hat es geschmeckt?“ kommt mehrfach vor, die Übersetzungen wurden zusammengeführt.
      Und der Satz "Hat es geschmeckt?" hat die Übersetzungen "Heeft het gesmaakt?" und "Was het lekker?"

  Regel: Unterscheiden sich Übersetzungen eines Satzes nur in der Schreibweise, bleibt die erste
    Groß- und Kleinschreibung und Satzzeichen zählen dabei nicht.

    Szenario: Dieselbe Übersetzung zweimal im selben JSON
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen importiere:
        | Deutsch       | Niederländisch                                   |
        | Ich will Tee. | Ik wil thee. / ik wil thee! / Ik wil graag thee. |
      Dann enthält die Lektion "Im Restaurant" diese Sätze:
        | Deutsch       | Niederländisch                    |
        | Ich will Tee. | Ik wil thee. / Ik wil graag thee. |

  Regel: Ein Codeblock um das JSON und unbekannte Angaben darin stören nicht

    Szenario: Antwort von Claude unverändert einfügen
      Wenn ich dieses JSON importiere:
        """
        ```json
        {
          "title": "Höflich",
          "level": "B1",
          "sentences": [{ "de": "Danke!", "nl": ["Bedankt!"] }]
        }
        ```
        """
      Dann enthält die Lektion "Höflich" diese Sätze:
        | Deutsch | Niederländisch |
        | Danke!  | Bedankt!       |

  Regel: Gibt es den Titel schon, wird die Lektion nur ergänzt

    Szenario: Neue Sätze und Übersetzungen kommen hinten dazu
      Groß- und Kleinschreibung im Titel ist egal. Die Hauptlösung bleibt die erste Übersetzung, und
      Sätze, die im neuen JSON fehlen, bleiben erhalten.

      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch              | Niederländisch            |
        | Hat es geschmeckt?   | Heeft het gesmaakt?       |
        | Die Rechnung, bitte. | De rekening, alstublieft. |
      Wenn ich die Lektion "im restaurant" mit diesen Sätzen importiere:
        | Deutsch            | Niederländisch                        |
        | Ich will Tee.      | Ik wil thee.                          |
        | Hat es geschmeckt? | Was het lekker? / Heeft het gesmaakt? |
      Dann enthält die Lektion "Im Restaurant" diese Sätze:
        | Deutsch              | Niederländisch                        |
        | Hat es geschmeckt?   | Heeft het gesmaakt? / Was het lekker? |
        | Die Rechnung, bitte. | De rekening, alstublieft.             |
        | Ich will Tee.        | Ik wil thee.                          |
      Und es gibt nur diese eine Lektion

    Szenario: Schon geübte Sätze behalten ihre Fälligkeit
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch            | Niederländisch      |
        | Hat es geschmeckt? | Heeft het gesmaakt? |
      Und der Satz "Hat es geschmeckt?" ist in 5 Tagen wieder fällig
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen importiere:
        | Deutsch            | Niederländisch  |
        | Hat es geschmeckt? | Was het lekker? |
      Dann ist der Satz "Hat es geschmeckt?" weiterhin in 5 Tagen fällig

    Szenario: Schon geübte Sätze behalten auch ihren Abstand
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch            | Niederländisch      |
        | Hat es geschmeckt? | Heeft het gesmaakt? |
      Und der Satz "Hat es geschmeckt?" ist heute nach 14 Tagen wieder fällig
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen importiere:
        | Deutsch            | Niederländisch  |
        | Hat es geschmeckt? | Was het lekker? |
      Und ich den Satz "Hat es geschmeckt?" ohne Hilfe richtig beantworte
      Dann ist der Satz "Hat es geschmeckt?" in 30 Tagen wieder fällig

    Szenario: Dieselbe Übersetzung in anderer Schreibweise ist nicht neu
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen importiere:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | ik wil thee!   |
      Dann enthält die Lektion "Im Restaurant" diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |

  Regel: Deutsche Sätze sind nur gleich, wenn sie bis auf überzählige Leerzeichen Zeichen für Zeichen übereinstimmen

    Szenario: Fast gleiche Sätze
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
      Wenn ich die Lektion "Im Restaurant" mit diesen Sätzen importiere:
        | Deutsch        | Niederländisch |
        | Ich  will Tee. | Ik wil thee.   |
        | Ich will Tee   | Ik wil thee.   |
        | ich will Tee.  | Ik wil thee.   |
      Dann enthält die Lektion "Im Restaurant" diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
        | Ich will Tee  | Ik wil thee.   |
        | ich will Tee. | Ik wil thee.   |

  @browser
  Regel: Scheitert die Prüfung an der Verbindung, bleibt das JSON im Feld

    Szenario: Verbindung beim Prüfen des JSON unterbrochen
      Angenommen ich habe das JSON der Lektion "Im Restaurant" mit 2 Sätzen eingefügt
      Und die Verbindung ist unterbrochen
      Wenn ich es prüfe
      Dann sehe ich "Das JSON konnte nicht geprüft werden."
      Und das JSON steht noch im Feld

  @browser
  Regel: Scheitert der Import, bleibt das JSON im Feld

    Szenario: Verbindung beim Importieren unterbrochen
      Angenommen ich habe das JSON einer Lektion ohne Fehler geprüft
      Und die Verbindung ist unterbrochen
      Wenn ich es importiere
      Dann sehe ich "Die Lektion konnte nicht importiert werden."
      Und das JSON steht noch im Feld
