# language: de
Funktionalität: Antwort auswerten
  Kleine Vertipper sollen nicht stören, Grammatikfehler aber auffallen. Zu einem Satz kann es mehrere
  richtige Übersetzungen geben; die erste davon ist die Hauptlösung.

  Regel: Groß- und Kleinschreibung, Satzzeichen und die Art des Apostrophs zählen nicht

    Szenariogrundriss: Andere Schreibweise
      Angenommen die Übersetzung ist "<Übersetzung>"
      Wenn ich "<Antwort>" antworte
      Dann ist die Antwort richtig
      Und es wird keine Abweichung genannt

      Beispiele:
        | Übersetzung                 | Antwort                    |
        | Ik wil een tafel.           | ik wil een tafel           |
        | Ik wil een tafel.           | Ik wil – een tafel!        |
        | Heb je foto's gemaakt?      | heb je foto’s gemaakt      |
        | 's Avonds drinken wij thee. | ’s avonds drinken wij thee |

  Regel: Ein einzelner Vertipper in einem Wort ab 5 Buchstaben wird verziehen, außer in den letzten 2 Buchstaben

    Szenariogrundriss: Verzeihlicher Vertipper
      Angenommen in der Übersetzung kommt das Wort "<Wort>" vor
      Wenn ich stattdessen "<getippt>" schreibe
      Dann ist die Antwort richtig
      Und "<getippt>" wird als Tippfehler für "<Wort>" angezeigt

      Beispiele:
        | Wort       | getippt    | Vertipper                  |
        | restaurant | restuarant | zwei Buchstaben vertauscht |
        | verhaal    | verhal     | ein Buchstabe fehlt        |
        | tafel      | taffel     | ein Buchstabe zu viel      |
        | drinken    | drimken    | ein Buchstabe falsch       |
        | e-mail     | email      | Bindestrich fehlt          |

    Szenariogrundriss: Kein verzeihlicher Vertipper
      Angenommen in der Übersetzung kommt das Wort "<Wort>" vor
      Wenn ich stattdessen "<getippt>" schreibe
      Dann ist die Antwort falsch

      Beispiele:
        | Wort       | getippt    | Grund                           |
        | raam       | ram        | weniger als 5 Buchstaben        |
        | restaurant | rastuarant | zwei Vertipper                  |
        | tafel      | tafle      | in den letzten 2 Buchstaben     |
        | foto's     | fotos      | Apostroph vor dem Endbuchstaben |

  Regel: Was nach einem Grammatikfehler aussieht, ist kein Tippfehler
    Bei Wörtern auf -e oder -en sind deshalb ein anderer Vokal, ein s zu viel oder zu wenig und jede
    Abweichung bei t oder d immer Fehler.

    Szenariogrundriss: Andere Form des Wortes
      Angenommen in der Übersetzung kommt das Wort "<Wort>" vor
      Wenn ich stattdessen "<getippt>" schreibe
      Dann ist die Antwort falsch

      Beispiele: Andere Endung
        | Wort  | getippt |
        | wordt | word    |
        | werkt | werk    |

      Beispiele: Andere Zeitform
        | Wort        | getippt    |
        | werkten     | werken     |
        | pakten      | pakken     |
        | antwoordden | antwoorden |
        | antwoordde  | antwoorde  |
        | gaven       | geven      |
        | spraken     | spreken    |
        | moesten     | moeten     |
        | moeten      | moesten    |

      Beispiele: Anderes Verb
        | Wort   | getippt |
        | liggen | leggen  |
        | kunnen | kennen  |

  Regel: Ein anderes Wort aus meinen Lektionen ist kein Tippfehler

    Szenario: Bekanntes Wort statt des richtigen
      Angenommen in der Übersetzung kommt das Wort "lopen" vor
      Und das Wort "kopen" kommt in einer anderen Lektion vor
      Wenn ich stattdessen "kopen" schreibe
      Dann ist die Antwort falsch

  Regel: Fehlende oder falsche Akzente gelten in jedem Wort nur als Tippfehler

    Szenariogrundriss: Akzent vergessen oder verwechselt
      Angenommen in der Übersetzung kommt das Wort "<Wort>" vor
      Wenn ich stattdessen "<getippt>" schreibe
      Dann ist die Antwort richtig
      Und "<getippt>" wird als Tippfehler für "<Wort>" angezeigt

      Beispiele:
        | Wort | getippt |
        | één  | een     |
        | hè   | hé      |

  Regel: Ein falsches, fehlendes oder überzähliges Wort macht die Antwort falsch und wird benannt

    Szenariogrundriss: Abweichung im Satz
      Angenommen die Übersetzung ist "Ik wil graag een tafel bij het raam."
      Wenn ich "<Antwort>" antworte
      Dann ist die Antwort falsch
      Und als Abweichung wird genannt: <Abweichung>

      Beispiele:
        | Antwort                                 | Abweichung       |
        | Ik wil graag een tafel bij de raam.     | "de" statt "het" |
        | Ik wil een tafel bij het raam.          | "graag" fehlt    |
        | Ik wil nu graag een tafel bij het raam. | "nu" ist zu viel |

  Regel: Jede Übersetzung gilt, verglichen wird mit der nächstliegenden

    Szenario: Eine andere als die Hauptlösung
      Angenommen die Übersetzungen sind "Ik wil graag thee." und "Ik zou graag thee willen."
      Wenn ich "Ik zou graag thee willen." antworte
      Dann ist die Antwort richtig

    Szenariogrundriss: Gezeigte Lösung bei einer falschen Antwort
      Angenommen die Übersetzungen sind "<erste>" und "<zweite>"
      Wenn ich "<Antwort>" antworte
      Dann ist die Antwort falsch
      Und als Lösung wird "<gezeigt>" gezeigt

      Beispiele:
        | erste                   | zweite                   | Antwort                  | gezeigt                  | Grund                                           |
        | Ik wil graag een tafel. | Ik zou een tafel willen. | Ik zou een stoel willen. | Ik zou een tafel willen. | weniger falsche Wörter                          |
        | Wij drinken koffie.     | Wij nemen thee.          | Wij drimken thee.        | Wij nemen thee.          | gleich viele falsche Wörter, weniger Tippfehler |
        | Ik wil koffie.          | Ik wil water.            | Ik wil thee.             | Ik wil koffie.           | Gleichstand, die frühere gilt                   |

  Regel: „Weiß ich nicht“ zeigt die Hauptlösung und zählt als falsch

    Szenario: Lösung zeigen lassen
      Angenommen die Übersetzungen sind "Ik wil thee." und "Ik wil graag thee."
      Wenn ich „Weiß ich nicht“ wähle
      Dann ist die Antwort falsch
      Und als Lösung wird "Ik wil thee." gezeigt
      Und es wird keine Abweichung genannt
