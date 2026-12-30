# language: de
Funktionalität: Mit Wortkacheln antworten
  Kacheln helfen bei Sätzen, die noch nicht frei von der Hand gehen.

  @browser
  Regel: Ein neuer Satz beginnt mit Kacheln, ein geübter mit dem Textfeld

    Szenario: Satz zum ersten Mal üben
      Angenommen der Satz "Ich will Tee." wurde noch nie geübt
      Wenn ich ihn übe
      Dann beantworte ich ihn mit Kacheln

    Szenario: Schon geübten Satz üben
      Angenommen der Satz "Ich will Tee." wurde schon geübt
      Wenn ich ihn übe
      Dann beantworte ich ihn mit dem Textfeld

    Szenario: Neuer Satz kommt am Ende der Einheit wieder
      Angenommen der Satz "Ich will Tee." wurde noch nie geübt
      Wenn ich ihn übe
      Und ich ihn falsch beantworte
      Und ich weitergehe
      Dann beantworte ich ihn mit dem Textfeld

  @browser
  Regel: Bis zum Prüfen lässt sich zwischen Kacheln und Tippen wechseln

    Szenario: Kacheln zu Hilfe nehmen
      Angenommen der Satz "Ich will Tee." wurde schon geübt
      Wenn ich ihn übe
      Und ich mir die Kacheln zeigen lasse
      Dann beantworte ich ihn mit Kacheln

    Szenario: Lieber selbst tippen
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Und im Satz steht "ik wil"
      Wenn ich zum Tippen wechsle
      Dann beantworte ich ihn mit dem Textfeld
      Und das Textfeld ist leer

    Szenario: Zurück zu denselben Kacheln
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Und im Satz steht "ik wil"
      Wenn ich zum Tippen wechsle
      Und ich mir die Kacheln zeigen lasse
      Dann steht im Satz "ik wil"

  @browser
  Regel: Sobald Kacheln zu sehen waren, zählt auch eine getippte Antwort als Antwort mit Kacheln
    Was das für die Fälligkeit heißt, steht in „Sätze wiederholen“.

    Szenario: Nach den Kacheln selbst getippt
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Wenn ich zum Tippen wechsle
      Und ich "Ik wil thee." antworte
      Dann zählt das als Antwort mit Kacheln

  Regel: Die Kacheln enthalten jedes Wort der Hauptlösung so oft, wie es vorkommt

    Szenario: Ein Wort kommt zweimal vor
      Angenommen die Übersetzung ist "De man en de vrouw."
      Wenn ich mir die Kacheln zeigen lasse
      Dann liegen dort die Wörter "de", "de", "en", "man" und "vrouw"

  Regel: Das erste Wort ist kleingeschrieben, damit es den Satzanfang nicht verrät

    Szenario: Satzanfang
      Angenommen die Übersetzung ist "Wij drinken thee."
      Wenn ich mir die Kacheln zeigen lasse
      Dann liegen dort die Wörter "drinken", "thee" und "wij"

    Szenario: Falsches Wort vom Anfang eines anderen Satzes
      Angenommen die Übersetzung ist "Ik wil thee."
      Und dieselbe Lektion enthält auch "Een heer ziet veel kleine vogels."
      Wenn ich mir die Kacheln immer wieder zeigen lasse
      Dann ist "een" manchmal dabei, aber nie "Een"

  Regel: Die Kacheln enthalten außerdem 0 bis 4 falsche Wörter aus derselben Lektion, die in keiner Übersetzung des Satzes vorkommen
    Ihre Zahl schwankt, damit die übrigen Kacheln nicht verraten, ob noch ein Wort fehlt.

    Szenario: Falsche Wörter stammen aus derselben Lektion
      Angenommen die Übersetzung ist "Ik wil thee."
      Und dieselbe Lektion enthält auch "Een heer ziet veel kleine vogels."
      Und das Wort "kopen" kommt in einer anderen Lektion vor
      Wenn ich mir die Kacheln immer wieder zeigen lasse
      Dann schwankt die Zahl der falschen Wörter zwischen 0 und 4
      Und "kopen" ist nie dabei

    Szenario: Kein falsches Wort passt zu einer anderen Übersetzung des Satzes
      Angenommen die Übersetzungen sind "De man en de vrouw." und "De heer en de vrouw."
      Und dieselbe Lektion enthält auch "Een heer ziet veel kleine vogels."
      Wenn ich mir die Kacheln immer wieder zeigen lasse
      Dann schwankt die Zahl der falschen Wörter zwischen 0 und 4
      Und "heer" ist nie dabei

  @browser
  Regel: Antippen legt ein Wort ans Ende des Satzes, erneutes Antippen legt es zurück

    Szenario: Wörter in den Satz legen
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Wenn ich nacheinander "ik" und "thee" antippe
      Dann steht im Satz "ik thee"
      Und im Vorrat bleiben an ihrer Stelle Lücken

    Szenario: Wort zurücklegen
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Und im Satz steht "ik thee"
      Wenn ich im Satz "ik" antippe
      Dann steht im Satz "thee"
      Und "ik" liegt wieder an seinem Platz im Vorrat

    Szenario: Dasselbe Wort liegt zweimal da
      Angenommen ich soll "De man en de vrouw." aus Kacheln legen
      Wenn ich eine der beiden Kacheln "de" antippe
      Dann steht im Satz "de"
      Und die andere Kachel "de" liegt noch im Vorrat

  @browser
  Regel: Ziehen verschiebt ein Wort im Satz

    Szenario: Reihenfolge ändern
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Und im Satz steht "wil ik thee"
      Wenn ich "ik" vor "wil" ziehe
      Dann steht im Satz "ik wil thee"

    Szenario: In eine andere Zeile ziehen
      Angenommen ich soll "Morgen gaan wij samen met de trein naar Amsterdam." aus Kacheln legen
      Und im Satz steht über mehrere Zeilen "gaan wij samen met de trein naar Amsterdam morgen"
      Wenn ich "morgen" vor "gaan" ziehe
      Dann steht im Satz "morgen gaan wij samen met de trein naar Amsterdam"

  @browser
  Regel: Der gelegte Satz lässt sich mit „Prüfen“ abgeben

    Szenario: Kacheln mit dem Knopf prüfen
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Und im Satz steht "ik wil thee"
      Wenn ich „Prüfen“ wähle
      Dann sehe ich "✓ Richtig"

  @browser
  Regel: Kacheln lassen sich auch mit der Tastatur bedienen

    Szenario: Leertaste tippt die ausgewählte Kachel an
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Wenn ich die Leertaste drücke, bis der Vorrat leer ist
      Dann stehen alle Kacheln im Satz

    Szenario: Enter prüft
      Angenommen ich soll "Ik wil thee." aus Kacheln legen
      Und im Satz steht "ik wil thee"
      Wenn ich Enter drücke
      Dann sehe ich "✓ Richtig"

  @browser
  Regel: Lassen sich die Kacheln nicht laden, geht es mit dem Textfeld weiter

    Szenario: Fehler beim Laden
      Angenommen der Satz "Ich will Tee." wurde noch nie geübt
      Und seine Kacheln lassen sich nicht laden
      Wenn ich ihn übe
      Dann beantworte ich ihn mit dem Textfeld
      Und dabei steht "Die Kacheln konnten nicht geladen werden."

  @browser
  Regel: Solange die Kacheln eines neuen Satzes laden, erscheint kein Textfeld, damit nichts umspringt

    Szenario: Kacheln laden noch
      Angenommen der Satz "Ich will Tee." wurde noch nie geübt
      Und seine Kacheln laden noch
      Wenn ich ihn übe
      Dann sehe ich noch kein Textfeld
