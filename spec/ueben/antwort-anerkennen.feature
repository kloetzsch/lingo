# language: de
Funktionalität: Eigene Antwort anerkennen
  Keine Lektion kennt jede richtige Übersetzung. Mit „Meine Antwort war auch richtig“ ergänze ich sie
  beim Üben selbst.

  @browser
  Regel: Anerkennen lässt sich nur eine falsch gewertete Antwort

    Szenariogrundriss: Angebot nach dem Prüfen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich <Antwort>
      Dann wird „Meine Antwort war auch richtig“ <angeboten>

      Beispiele:
        | Antwort                | angeboten       |
        | ihn falsch beantworte  | angeboten       |
        | ihn richtig beantworte | nicht angeboten |
        | „Weiß ich nicht“ wähle | nicht angeboten |

  Regel: Eine anerkannte Antwort gilt künftig als richtig

    Szenario: Dieselbe Antwort noch einmal geben
      Angenommen die Übersetzung ist "Ik wil thee."
      Wenn ich "Ik zou graag thee willen." antworte
      Und ich meine Antwort anerkenne
      Und ich "Ik zou graag thee willen." antworte
      Dann ist die Antwort richtig

  Regel: Der Satz ist danach so fällig, als wäre die Antwort sofort richtig gewesen

    Szenariogrundriss: Fälligen Satz anerkennen
      Angenommen ein Satz ist heute nach 7 Tagen wieder fällig
      Wenn ich ihn <wie> beantworte
      Und ich meine Antwort anerkenne
      Dann ist er in <neu> Tagen wieder fällig

      Beispiele:
        | wie                | neu |
        | falsch             | 14  |
        | mit Kacheln falsch | 7   |

    Szenario: Nach Mitternacht zählt der Tag der Antwort
      Der neue Abstand ist 14 Tage. Einer davon ist beim Anerkennen schon vorbei.

      Angenommen in Deutschland ist es 23:59 Uhr
      Und ein Satz ist heute nach 7 Tagen wieder fällig
      Wenn ich ihn falsch beantworte
      Und 2 Minuten vergehen
      Und ich meine Antwort anerkenne
      Dann ist er in 13 Tagen wieder fällig

  Regel: Bei einer Wiederholung in derselben Einheit ändert das Anerkennen die Fälligkeit nicht

    Szenario: Antwort erst bei der Wiederholung anerkennen
      Angenommen ein Satz ist heute nach 7 Tagen wieder fällig
      Wenn ich ihn falsch beantworte
      Und ich ihn bei der Wiederholung am Ende der Einheit falsch beantworte
      Und ich meine Antwort anerkenne
      Dann ist er in 3 Tagen wieder fällig
      Und meine Antwort gilt künftig als richtig

    Szenario: Anerkennen bei der Wiederholung zurücknehmen
      Angenommen ein Satz ist heute nach 7 Tagen wieder fällig
      Wenn ich ihn falsch beantworte
      Und ich ihn bei der Wiederholung am Ende der Einheit falsch beantworte
      Und ich meine Antwort anerkenne
      Und ich das Anerkennen rückgängig mache
      Dann ist er in 3 Tagen wieder fällig
      Und meine Antwort gilt künftig als falsch

  Regel: Rückgängig stellt Übersetzungen und Fälligkeit wieder her

    Szenario: Anerkennen zurücknehmen
      Angenommen ein Satz ist heute nach 7 Tagen wieder fällig
      Wenn ich ihn falsch beantworte
      Und ich meine Antwort anerkenne
      Und ich das Anerkennen rückgängig mache
      Dann ist er in 3 Tagen wieder fällig
      Und meine Antwort gilt künftig als falsch

  @browser
  Regel: Nach dem Rückgängigmachen steht wieder das falsche Ergebnis mit der Lösung da

    Szenario: Anzeige nach dem Rückgängigmachen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich ihn falsch beantworte
      Und ich meine Antwort anerkenne
      Und ich das Anerkennen rückgängig mache
      Dann sehe ich "✗ Noch nicht richtig"
      Und dabei steht "Ik wil thee."

  @browser
  Regel: Rückgängig machen lässt sich das Anerkennen nur bis zum Weitergehen

    Szenario: Schon weitergegangen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich ihn falsch beantworte
      Und ich meine Antwort anerkenne
      Und ich weitergehe
      Dann kann ich das Anerkennen nicht mehr rückgängig machen

  @browser
  Regel: Ein anerkannter Satz kommt in der Einheit nicht wieder, nach dem Rückgängigmachen schon

    Szenario: Anerkennen und weitergehen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich ihn falsch beantworte
      Und ich meine Antwort anerkenne
      Und ich weitergehe
      Dann sehe ich "1 von 1 im ersten Versuch richtig"

    Szenario: Rückgängig machen und weitergehen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich ihn falsch beantworte
      Und ich meine Antwort anerkenne
      Und ich das Anerkennen rückgängig mache
      Und ich weitergehe
      Dann sehe ich "Wiederholung, noch 1"
      Und der Satz "Ich will Tee." wird noch einmal abgefragt

  @browser
  Regel: Nach dem Anerkennen steht da, dass die Antwort als richtig gespeichert ist

    Szenario: Bestätigung
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Wenn ich ihn falsch beantworte
      Und ich meine Antwort anerkenne
      Dann sehe ich "✓ Als richtig gespeichert"

  @browser
  Regel: Scheitert das Anerkennen oder Rückgängigmachen, bleibt das angezeigte Ergebnis stehen

    Szenariogrundriss: Verbindung unterbrochen
      Angenommen ich übe den Satz "Ich will Tee." mit der Lösung "Ik wil thee."
      Und ich habe <bisher>
      Und die Verbindung ist unterbrochen
      Wenn ich <Schritt>
      Dann sehe ich "<Meldung>"
      Und dabei steht "<Ergebnis>"

      Beispiele:
        | bisher                                           | Schritt                         | Meldung                                      | Ergebnis                  |
        | ihn falsch beantwortet                           | meine Antwort anerkenne         | Die Antwort konnte nicht gespeichert werden. | ✗ Noch nicht richtig      |
        | ihn falsch beantwortet und die Antwort anerkannt | das Anerkennen rückgängig mache | Das konnte nicht rückgängig gemacht werden.  | ✓ Als richtig gespeichert |
