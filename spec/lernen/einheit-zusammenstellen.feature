# language: de
Funktionalität: Einheit zusammenstellen
  Eine Einheit ist kurz genug für zwischendurch und enthält zuerst das, was am dringendsten zu üben ist.

  Regel: Eine Einheit hat höchstens 15 Sätze, fällige vor neuen vor noch nicht fälligen

    Szenariogrundriss: Auswahl aus einer Lektion
      Angenommen die Lektion "Im Restaurant" enthält <fällige> fällige, <neue> neue und <spätere> noch nicht fällige Sätze
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann enthält die Einheit <gewählt fällig> fällige, <gewählt neu> neue und <gewählt später> noch nicht fällige Sätze

      Beispiele:
        | fällige | neue | spätere | gewählt fällig | gewählt neu | gewählt später |
        | 20      | 5    | 5       | 15             | 0           | 0              |
        | 5       | 20   | 5       | 5              | 10          | 0              |
        | 5       | 5    | 10      | 5              | 5           | 5              |

  Regel: Eine kleine Lektion ergibt eine kürzere Einheit

    Szenario: Nur 3 Sätze in der gewählten Lektion
      Angenommen die Lektion "Im Restaurant" enthält 1 fällige, 2 neue und 0 noch nicht fällige Sätze
      Und die Lektion "Auf Reisen" enthält 0 fällige, 20 neue und 0 noch nicht fällige Sätze
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann enthält die Einheit 1 fällige, 2 neue und 0 noch nicht fällige Sätze

  Regel: Am längsten überfällige Sätze gehen vor

    Szenario: Mehr fällige Sätze als Platz
      Angenommen die Lektion "Im Restaurant" enthält 20 Sätze, die seit 1 bis 20 Tagen fällig sind
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann enthält die Einheit genau die Sätze, die seit 6 bis 20 Tagen fällig sind

  Regel: Neue Sätze einer Lektion werden in der Reihenfolge des Imports ausgewählt

    Szenario: Mehr neue Sätze als Platz
      Angenommen die Lektion "Im Restaurant" enthält 0 fällige, 20 neue und 0 noch nicht fällige Sätze
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann enthält die Einheit genau die ersten 15 Sätze der Lektion

  Regel: Ist nichts mehr fällig oder neu, kommen die Sätze, die als Nächste fällig werden

    Szenario: Alle Sätze sind erst später fällig
      Angenommen die Lektion "Im Restaurant" enthält 20 Sätze, die in 1 bis 20 Tagen fällig werden
      Wenn ich eine Einheit der Lektion "Im Restaurant" beginne
      Dann enthält die Einheit genau die Sätze, die in 1 bis 15 Tagen fällig werden

  Regel: Innerhalb der Einheit sind die Sätze gemischt

    Szenario: Dieselbe Lektion mehrmals beginnen
      Angenommen die Lektion "Im Restaurant" enthält 0 fällige, 15 neue und 0 noch nicht fällige Sätze
      Wenn ich mehrmals eine Einheit der Lektion "Im Restaurant" beginne
      Dann wechselt die Reihenfolge der Sätze

  Regel: Eine zufällige Einheit schöpft aus allen Lektionen

    Szenario: Auch hier gehen fällige Sätze vor
      Angenommen die Lektion "Im Restaurant" enthält 10 fällige, 0 neue und 0 noch nicht fällige Sätze
      Und die Lektion "Auf Reisen" enthält 0 fällige, 20 neue und 0 noch nicht fällige Sätze
      Wenn ich eine zufällige Einheit beginne
      Dann enthält die Einheit 10 fällige, 5 neue und 0 noch nicht fällige Sätze

    Szenario: Neue Sätze werden zufällig ausgewählt
      Angenommen die Lektion "Im Restaurant" enthält 0 fällige, 12 neue und 0 noch nicht fällige Sätze
      Und die Lektion "Auf Reisen" enthält 0 fällige, 12 neue und 0 noch nicht fällige Sätze
      Wenn ich mehrmals eine zufällige Einheit beginne
      Dann wechselt die Auswahl der Sätze
