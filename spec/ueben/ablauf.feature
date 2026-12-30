# language: de
@browser
Funktionalität: Eine Einheit üben
  Ich übersetze Satz für Satz, sehe sofort das Ergebnis und wiederhole am Ende, was noch nicht saß.

  Regel: Nach dem Prüfen stehen meine Antwort, das Ergebnis und jede Abweichung da, bei einer falschen auch die Lösung

    Szenariogrundriss: Antwort mit Abweichung
      Angenommen ich übe den Satz "Ich hätte gern einen Tisch." mit der Lösung "Ik wil graag een tafel."
      Wenn ich "<Antwort>" antworte
      Dann sehe ich "<Ergebnis>"
      Und dabei steht "<Abweichung>"
      Und meine Antwort "<Antwort>" ist noch zu sehen

      Beispiele:
        | Antwort                    | Ergebnis             | Abweichung                     |
        | Ik wil graag een taffel.   | ✓ Richtig            | Tippfehler: „taffel“ → „tafel“ |
        | Ik wil graag een stoel.    | ✗ Noch nicht richtig | „stoel“ → „tafel“              |
        | Ik wil een tafel.          | ✗ Noch nicht richtig | fehlt: „graag“                 |
        | Ik wil nu graag een tafel. | ✗ Noch nicht richtig | zu viel: „nu“                  |

    Szenario: Die Lösung steht bei jeder falschen Antwort
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich "Ik wil koffie." antworte
      Dann sehe ich "✗ Noch nicht richtig"
      Und dabei steht "Ik wil thee."

    Szenario: Lösung nicht gewusst
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich „Weiß ich nicht“ wähle
      Dann sehe ich "✗ Die Lösung"
      Und dabei steht "Ik wil thee."

  Regel: Enter prüft die Antwort und führt danach zum nächsten Satz

    Szenario: Mit Enter prüfen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Und ich habe "Ik wil thee." getippt
      Wenn ich Enter drücke
      Dann sehe ich "✓ Richtig"

    Szenario: Mit Enter weitergehen
      Angenommen ich übe eine Einheit mit 2 Sätzen
      Und ich habe den ersten Satz beantwortet
      Wenn ich Enter drücke
      Dann sehe ich den nächsten Satz

  Regel: Gedrückt gehaltenes Enter überspringt das Ergebnis nicht

    Szenario: Enter zu lange gedrückt
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Und ich habe "Ik wil thee." getippt
      Wenn ich Enter gedrückt halte
      Dann sehe ich "✓ Richtig"

  Regel: Ohne ein Wort lässt sich nicht prüfen

    Szenariogrundriss: Eingabe ohne Wort
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich "<Eingabe>" tippe
      Dann kann ich die Antwort nicht prüfen

      Beispiele:
        | Eingabe | Bedeutung       |
        |         | nichts          |
        | ?!      | nur Satzzeichen |

  Regel: Der Zähler zeigt, der wievielte Satz der Einheit dran ist

    Szenario: Zweiter von drei Sätzen
      Angenommen ich übe eine Einheit mit 3 Sätzen
      Wenn ich den ersten Satz beantworte
      Und ich weitergehe
      Dann sehe ich "2 / 3"

  Regel: Falsche Sätze kommen am Ende der Einheit wieder, bis sie richtig sind

    Szenario: Ein Satz war falsch
      Angenommen ich übe eine Einheit mit diesen Sätzen:
        | Deutsch         | Niederländisch  |
        | Ich will Tee.   | Ik wil thee.    |
        | Wir essen Brot. | Wij eten brood. |
      Wenn ich im ersten Durchgang nur "Ich will Tee." falsch beantworte
      Dann sehe ich "Wiederholung, noch 1"
      Und der Satz "Ich will Tee." wird noch einmal abgefragt

    Szenario: Auch die Wiederholung ist falsch
      Angenommen als Wiederholung ist nur noch der Satz "Ich will Tee." offen
      Wenn ich ihn falsch beantworte
      Und ich weitergehe
      Dann sehe ich "Wiederholung, noch 1"
      Und der Satz "Ich will Tee." wird noch einmal abgefragt

    Szenario: Die letzte Wiederholung ist richtig
      Angenommen als Wiederholung ist nur noch der Satz "Ich will Tee." offen
      Wenn ich ihn richtig beantworte
      Und ich weitergehe
      Dann ist die Einheit zu Ende

  Regel: Am Ende steht, wie viele Sätze im ersten Versuch richtig waren und welche falsch

    Szenario: Zusammenfassung mit einem falschen Satz
      Angenommen ich übe eine Einheit mit diesen Sätzen:
        | Deutsch         | Niederländisch  |
        | Ich will Tee.   | Ik wil thee.    |
        | Wir essen Brot. | Wij eten brood. |
      Wenn ich im ersten Durchgang nur "Ich will Tee." falsch beantworte
      Und ich die Wiederholung richtig beantworte
      Dann sehe ich "1 von 2 im ersten Versuch richtig"
      Und unter "Diese Sätze waren noch nicht richtig" steht nur "Ich will Tee."

  Regel: Nach der Zusammenfassung lässt sich gleich eine neue Einheit beginnen

    Szenario: Gleich weiterüben
      Angenommen ich habe eine Einheit der Lektion "Im Restaurant" beendet
      Wenn ich „Noch eine Einheit“ wähle
      Dann beginnt eine neue Einheit der Lektion "Im Restaurant"

  Regel: Ein inzwischen gelöschter Satz wird übersprungen

    Szenario: Satz während der Einheit gelöscht
      Angenommen ich übe eine Einheit mit 2 Sätzen
      Und der angezeigte Satz wurde inzwischen gelöscht
      Wenn ich ihn beantworte
      Dann sehe ich "Dieser Satz wurde gelöscht."
      Und es geht mit dem anderen Satz weiter

  Regel: Bei einem Verbindungsfehler geht die Antwort nicht verloren

    Szenario: Verbindung beim Prüfen unterbrochen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Und die Verbindung ist unterbrochen
      Wenn ich "Ik wil thee." antworte
      Dann sehe ich "Die Antwort konnte nicht geprüft werden. Bitte noch einmal senden."
      Und meine Antwort "Ik wil thee." steht noch im Textfeld

    Szenario: Antwort noch einmal senden
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Und meine Antwort "Ik wil thee." kam wegen einer unterbrochenen Verbindung nicht an
      Wenn die Verbindung wieder steht und ich die Antwort noch einmal sende
      Dann sehe ich "✓ Richtig"

  Regel: Lässt sich eine Einheit nicht laden, kann ich es erneut versuchen

    Szenario: Verbindung beim Laden der Einheit unterbrochen
      Angenommen die Einheit der Lektion "Im Restaurant" lässt sich nicht laden
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann sehe ich "Die Einheit konnte nicht geladen werden."

    Szenario: Einheit noch einmal laden
      Angenommen eine Einheit der Lektion "Im Restaurant" konnte nicht geladen werden
      Wenn die Verbindung wieder steht und ich „Erneut versuchen“ wähle
      Dann beginnt eine neue Einheit der Lektion "Im Restaurant"

  Regel: Gibt es nichts zu üben, führt die Einheit zur Verwaltung

    Szenario: Alle Sätze einer Lektion gelöscht
      Angenommen die Lektion "Im Restaurant" enthält keine Sätze mehr
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann sehe ich "Hier gibt es noch keine Sätze."
      Und ich komme von dort zur Verwaltung

    Szenario: Zufällige Einheit ohne Lektionen
      Die Übersicht bietet dann keine Einheit an, ein Lesezeichen führt aber noch hierher.

      Angenommen es gibt noch keine Lektionen
      Wenn ich die zufällige Einheit über ein Lesezeichen öffne
      Dann sehe ich "Hier gibt es noch keine Sätze."
      Und ich komme von dort zur Verwaltung

  Regel: Nach dem Neuladen beginnt eine neue Einheit, der Lernstand bleibt

    Szenario: Seite mitten in der Einheit neu laden
      Angenommen ich übe eine Einheit mit 3 neuen Sätzen
      Und ich bin nach dem ersten Satz weitergegangen und sehe "2 / 3"
      Wenn ich die Seite neu lade
      Dann sehe ich "1 / 3"
      Und in der Übersicht sind nur noch 2 Sätze neu
