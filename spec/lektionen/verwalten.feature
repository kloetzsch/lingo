# language: de
@browser
Funktionalität: Lektionen verwalten
  In der Verwaltung sehe ich, was in meinen Lektionen steht, und lösche, was ich nicht mehr üben will.

  Regel: Jede Lektion zeigt die Zahl ihrer Sätze und der fälligen, aufgeklappt auch alle Sätze mit allen Übersetzungen

    Szenario: Lektion ansehen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch              | Niederländisch                        |
        | Hat es geschmeckt?   | Heeft het gesmaakt? / Was het lekker? |
        | Die Rechnung, bitte. | De rekening, alstublieft.             |
      Wenn ich die Lektion "Im Restaurant" in der Verwaltung aufklappe
      Dann sehe ich "2 Sätze · 0 fällig"
      Und die Lektion zeigt diese Sätze:
        | Deutsch              | Niederländisch                        |
        | Hat es geschmeckt?   | Heeft het gesmaakt? / Was het lekker? |
        | Die Rechnung, bitte. | De rekening, alstublieft.             |

  Regel: Ein einzelner Satz steht in der Einzahl

    Szenario: Lektion mit einem Satz ansehen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
      Wenn ich die Lektion "Im Restaurant" in der Verwaltung aufklappe
      Dann sehe ich "1 Satz · 0 fällig"

  Regel: Ein Satz wird erst nach einer Rückfrage gelöscht

    Szenario: Satz löschen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch         | Niederländisch  |
        | Ich will Tee.   | Ik wil thee.    |
        | Wir essen Brot. | Wij eten brood. |
      Wenn ich den Satz "Ich will Tee." lösche und die Rückfrage "Diesen Satz mit seinem Lernstand löschen?" bestätige
      Dann gibt es nur noch den Satz "Wir essen Brot."

    Szenario: Satz doch behalten
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
      Wenn ich den Satz "Ich will Tee." lösche, aber die Rückfrage ablehne
      Dann gibt es den Satz "Ich will Tee." noch

  Regel: Nach dem Löschen eines Satzes stimmt die Satzzahl sofort

    Szenario: Einen von zwei Sätzen löschen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch         | Niederländisch  |
        | Ich will Tee.   | Ik wil thee.    |
        | Wir essen Brot. | Wij eten brood. |
      Wenn ich den Satz "Ich will Tee." lösche und die Rückfrage "Diesen Satz mit seinem Lernstand löschen?" bestätige
      Dann sehe ich "1 Satz · 0 fällig"

  Regel: Eine Lektion wird erst nach einer Rückfrage gelöscht

    Szenario: Lektion löschen
      Angenommen es gibt die Lektionen "Im Restaurant" und "Auf Reisen"
      Wenn ich die Lektion "Im Restaurant" lösche und die Rückfrage "„Im Restaurant“ mit allen Sätzen und dem Lernstand löschen?" bestätige
      Dann gibt es nur noch die Lektion "Auf Reisen"

    Szenario: Lektion doch behalten
      Angenommen es gibt die Lektionen "Im Restaurant" und "Auf Reisen"
      Wenn ich die Lektion "Im Restaurant" lösche, aber die Rückfrage ablehne
      Dann gibt es die Lektion "Im Restaurant" noch

  Regel: Ein gelöschter Satz ist nach einem erneuten Import wieder neu

    Szenario: Geübten Satz löschen und noch einmal importieren
      Angenommen der Satz "Ich will Tee." wurde schon geübt
      Und ich habe ihn danach gelöscht
      Wenn ich seine Lektion noch einmal importiere
      Dann ist der Satz "Ich will Tee." wieder neu

  Regel: Scheitert das Löschen, bleibt der Eintrag in der Liste stehen

    Szenariogrundriss: Verbindung beim Löschen unterbrochen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
      Und ich habe die Lektion "Im Restaurant" in der Verwaltung aufgeklappt
      Und die Verbindung ist unterbrochen
      Wenn ich <Eintrag> lösche und die Rückfrage "<Rückfrage>" bestätige
      Dann zeigt die Liste <Eintrag> noch
      Und dabei steht "<Meldung>"

      Beispiele:
        | Eintrag                     | Rückfrage                                                   | Meldung                                   |
        | den Satz "Ich will Tee."    | Diesen Satz mit seinem Lernstand löschen?                   | Der Satz konnte nicht gelöscht werden.    |
        | die Lektion "Im Restaurant" | „Im Restaurant“ mit allen Sätzen und dem Lernstand löschen? | Die Lektion konnte nicht gelöscht werden. |

  Regel: Ohne Lektionen sagt die Verwaltung, dass es noch keine gibt

    Szenario: Leere Verwaltung
      Angenommen es gibt noch keine Lektionen
      Wenn ich die Verwaltung öffne
      Dann sehe ich "Noch keine Lektionen vorhanden."

  Regel: Lassen sich die Lektionen nicht laden, sagt das eine Meldung

    Szenario: Fehler beim Laden der Verwaltung
      Angenommen die Lektionen lassen sich nicht laden
      Wenn ich die Verwaltung öffne
      Dann sehe ich "Die Lektionen konnten nicht geladen werden."
      Und ich sehe nicht "Noch keine Lektionen vorhanden."

  Regel: Lassen sich die Sätze einer Lektion nicht laden, sagt das eine Meldung

    Szenario: Verbindung beim Aufklappen unterbrochen
      Angenommen die Lektion "Im Restaurant" enthält diese Sätze:
        | Deutsch       | Niederländisch |
        | Ich will Tee. | Ik wil thee.   |
      Und die Sätze der Lektion lassen sich nicht laden
      Wenn ich die Lektion "Im Restaurant" in der Verwaltung aufklappe
      Dann sehe ich "Die Sätze konnten nicht geladen werden."
