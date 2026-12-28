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
