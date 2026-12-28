# language: de
Funktionalität: Sätze wiederholen
  Sätze kommen in wachsenden Abständen wieder, damit sie im Gedächtnis bleiben.

  Regel: Ein neuer Satz kommt in der Regel nach 1 Tag wieder
    Neue Sätze beginnen mit Kacheln, deshalb zählt auch eine richtige Antwort als Antwort mit Kacheln.

    Szenariogrundriss: Neuen Satz beantworten
      Angenommen ein Satz wurde noch nie geübt
      Wenn ich ihn <wie> beantworte
      Dann ist er in 1 Tag wieder fällig

      Beispiele:
        | wie                 |
        | mit Kacheln richtig |
        | falsch              |

  Regel: Nur wenn ein neuer Satz ohne Kacheln richtig beantwortet wird, kommt er erst nach 3 Tagen wieder
    Das ist die Ausnahme: Sie tritt nur ein, wenn sich die Kacheln nicht laden ließen.

    Szenario: Neuen Satz ohne Kacheln beantworten
      Angenommen ein Satz wurde noch nie geübt
      Wenn ich ihn ohne Hilfe richtig beantworte
      Dann ist er in 3 Tagen wieder fällig

  Regel: Eine frei getippte richtige Antwort verlängert den Abstand

    Szenariogrundriss: Fälligen Satz richtig beantworten
      Angenommen ein Satz ist heute nach <bisher> Tagen wieder fällig
      Wenn ich ihn ohne Hilfe richtig beantworte
      Dann ist er in <neu> Tagen wieder fällig

      Beispiele:
        | bisher | neu |
        | 1      | 3   |
        | 3      | 7   |
        | 7      | 14  |
        | 14     | 30  |
        | 30     | 30  |

    Szenario: Der neue Abstand zählt ab heute, auch wenn der Satz überfällig war
      Angenommen ein Satz mit 7 Tagen Abstand ist seit 5 Tagen fällig
      Wenn ich ihn ohne Hilfe richtig beantworte
      Dann ist er in 14 Tagen wieder fällig

  Regel: Eine richtige Antwort mit Kacheln lässt den Abstand gleich

    Szenariogrundriss: Fälligen Satz mit Kacheln richtig beantworten
      Angenommen ein Satz ist heute nach <Abstand> Tagen wieder fällig
      Wenn ich ihn mit Kacheln richtig beantworte
      Dann ist er in <Abstand> Tagen wieder fällig

      Beispiele:
        | Abstand |
        | 3       |
        | 30      |

  Regel: Nach einer falschen Antwort beginnt der Satz wieder mit 1 Tag

    Szenario: Fälligen Satz falsch beantworten
      Angenommen ein Satz ist heute nach 30 Tagen wieder fällig
      Wenn ich ihn falsch beantworte
      Dann ist er in 1 Tag wieder fällig

    Szenario: Lösung nicht gewusst
      Angenommen ein Satz ist heute nach 30 Tagen wieder fällig
      Wenn ich „Weiß ich nicht“ wähle
      Dann ist er in 1 Tag wieder fällig

  Regel: Zu frühes Üben verlängert den Abstand nicht, ein Fehler zählt trotzdem

    Szenariogrundriss: Satz vor seiner Fälligkeit üben
      Angenommen ein Satz mit 7 Tagen Abstand ist erst in 2 Tagen wieder fällig
      Wenn ich ihn <wie> beantworte
      Dann ist er in <neu> Tagen wieder fällig

      Beispiele:
        | wie                 | neu |
        | ohne Hilfe richtig  | 2   |
        | mit Kacheln richtig | 2   |
        | falsch              | 1   |

    Szenario: Erst am fälligen Tag wächst der Abstand
      Angenommen ein Satz mit 7 Tagen Abstand ist erst in 2 Tagen wieder fällig
      Wenn ich ihn ohne Hilfe richtig beantworte
      Und ich ihn 2 Tage später ohne Hilfe richtig beantworte
      Dann ist er in 14 Tagen wieder fällig

  Regel: Nur der erste Versuch in einer Einheit zählt

    Szenario: Falschen Satz am Ende der Einheit richtig beantworten
      Angenommen ein Satz ist heute nach 7 Tagen wieder fällig
      Wenn ich ihn falsch beantworte
      Und ich ihn bei der Wiederholung am Ende der Einheit richtig beantworte
      Dann ist er in 1 Tag wieder fällig

  Regel: Ein neuer Tag beginnt um Mitternacht deutscher Zeit

    Szenario: Kurz nach Mitternacht
      Angenommen in Deutschland ist es 23:59 Uhr
      Und ein Satz mit 3 Tagen Abstand ist erst in 1 Tag wieder fällig
      Wenn 2 Minuten vergehen
      Dann ist er heute fällig
