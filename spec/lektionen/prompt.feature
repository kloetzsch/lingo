# language: de
@browser
Funktionalität: Prompt für Claude kopieren
  Mit einem fertigen Prompt erzeugt Claude Lektionen, die abwechslungsreich sind und sich ohne
  Nacharbeit importieren lassen.

  Regel: Der Prompt lässt sich mit einem Klick kopieren

    Szenario: Prompt kopieren
      Wenn ich den Prompt kopiere
      Dann sehe ich "Prompt kopiert"
      Und der Prompt liegt in der Zwischenablage

  Regel: Lässt sich der Prompt nicht kopieren, sagt das eine Meldung

    Szenario: Der Browser lässt das Kopieren nicht zu
      Angenommen der Browser lässt das Kopieren nicht zu
      Wenn ich den Prompt kopiere
      Dann sehe ich "Der Prompt konnte nicht kopiert werden."

  Regel: Der Prompt legt Umfang, Abwechslung und Form der Lektion fest

    Szenario: Vorgaben im Prompt
      Das Thema trage ich selbst an der Stelle [THEMA] ein.

      Wenn ich den Prompt kopiere
      Dann stehen im Prompt diese Vorgaben:
        | Vorgabe                     | Wortlaut                                                                                       |
        | Platz für das Thema         | Thema: [THEMA]                                                                                 |
        | Zahl der Sätze              | 40 abwechslungsreiche, alltagsnahe Sätze                                                       |
        | Niveau                      | auf fortgeschrittenem Niveau (B1 bis B2)                                                       |
        | kurze Sätze                 | etwa ein Drittel kurze Sätze (3 bis 6 Wörter)                                                  |
        | mittellange Sätze           | etwa die Hälfte mittellange (7 bis 12 Wörter)                                                  |
        | lange Sätze                 | der Rest lange (ab 13 Wörtern)                                                                 |
        | gemischte Reihenfolge       | Mische die Längen, statt sie zu gruppieren.                                                    |
        | wechselnder Satzbau         | einfache Hauptsätze, Fragen, Aufforderungen, Ausrufe und Sätze, die mit dem Nebensatz beginnen |
        | nicht immer dasselbe Muster | Höchstens ein Drittel der Sätze folgt dem Muster Hauptsatz + Nebensatz.                        |
        | Nutzen kurzer Sätze         | feste Wendungen oder trennbare Verben                                                          |
        | alle Übersetzungen          | alle natürlichen niederländischen Übersetzungen, die üblichste zuerst                          |
        | jeder Satz nur einmal       | Jeder Satz kommt nur einmal vor.                                                               |
        | Spielraum beim Übersetzen   | Berücksichtige andere Wortstellungen, Synonyme und je/jij, we/wij, ze/zij.                     |
        | eindeutige deutsche Sätze   | Der deutsche Satz muss eindeutig sein, zum Beispiel bei du/Sie.                                |
        | eigene Sätze                | Das Beispiel unten zeigt nur Format und Abwechslung. Übernimm seine Sätze nicht.               |
        | nur JSON                    | Antworte nur mit JSON in genau diesem Format                                                   |

  Regel: Das Beispiel im Prompt ist selbst eine gültige, abwechslungsreiche Lektion

    Szenario: Beispiel aus dem Prompt prüfen
      Angenommen ich habe das Beispiel aus dem Prompt als JSON eingefügt
      Wenn ich es prüfe
      Dann sehe ich "✓ „Im Restaurant“, 3 Sätze, keine Fehler"
      Und das Beispiel enthält einen kurzen, einen mittellangen und einen langen Satz
