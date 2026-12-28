# language: de
@browser
Funktionalität: Vorlage für Claude kopieren
  Mit einer fertigen Vorlage erzeugt Claude Lektionen, die abwechslungsreich sind und sich ohne
  Nacharbeit importieren lassen.

  Regel: Die Vorlage lässt sich mit einem Klick kopieren

    Szenario: Prompt kopieren
      Wenn ich den Prompt kopiere
      Dann sehe ich "Prompt kopiert"
      Und die Vorlage liegt in der Zwischenablage

  Regel: Die Vorlage legt Umfang, Abwechslung und Form der Lektion fest

    Szenario: Vorgaben in der Vorlage
      Das Thema trage ich selbst an der Stelle [THEMA] ein.

      Wenn ich den Prompt kopiere
      Dann stehen in der Vorlage diese Vorgaben:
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
        | nur JSON                    | Antworte nur mit JSON in genau diesem Format                                                   |

  Regel: Das Beispiel in der Vorlage ist selbst eine gültige, abwechslungsreiche Lektion

    Szenario: Beispiel aus der Vorlage prüfen
      Angenommen ich habe das Beispiel aus der Vorlage als JSON eingefügt
      Wenn ich es prüfe
      Dann sehe ich "✓ „Im Restaurant“, 3 Sätze, keine Fehler"
      Und das Beispiel enthält einen kurzen, einen mittellangen und einen langen Satz
