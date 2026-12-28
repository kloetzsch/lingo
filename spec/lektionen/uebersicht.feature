# language: de
Funktionalität: Übersicht der Lektionen
  Die Startseite zeigt, wo etwas zu üben ist. Von hier aus beginnt jede Einheit.

  Regel: Zu jeder Lektion stehen die Zahl aller, der fälligen und der neuen Sätze

    Szenario: Zwei Lektionen
      Angenommen die Lektion "Im Restaurant" enthält 12 fällige, 5 neue und 23 noch nicht fällige Sätze
      Und die Lektion "Auf Reisen" enthält 0 fällige, 20 neue und 0 noch nicht fällige Sätze
      Wenn ich die Übersicht öffne
      Dann zeigt sie:
        | Lektion       | Sätze | fällig | neu |
        | Im Restaurant | 40    | 12     | 5   |
        | Auf Reisen    | 20    | 0      | 20  |

  @browser
  Regel: Eine Einheit übt eine gewählte Lektion oder zufällige Sätze aus allen

    Szenario: Lektion wählen
      Angenommen es gibt die Lektionen "Im Restaurant" und "Auf Reisen"
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann heißt die Einheit "Im Restaurant"

    Szenario: Zufällig üben
      Angenommen es gibt die Lektionen "Im Restaurant" und "Auf Reisen"
      Wenn ich eine zufällige Einheit beginne
      Dann heißt die Einheit "Zufällige Einheit"

  @browser
  Regel: Ohne Lektionen führt die Übersicht zur Verwaltung

    Szenario: Noch nichts importiert
      Angenommen es gibt noch keine Lektionen
      Wenn ich die Übersicht öffne
      Dann sehe ich "Noch keine Lektionen vorhanden."
      Und ich komme von dort zur Verwaltung
