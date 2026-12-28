/** Vorlage für Claude; `[THEMA]` ersetzt der Nutzer selbst. */
export const LESSON_PROMPT = `Erstelle eine Lektion zum Übersetzen vom Deutschen ins Niederländische.

Thema: [THEMA]

- 40 abwechslungsreiche, alltagsnahe Sätze auf fortgeschrittenem Niveau (B1 bis B2).
- Variiere die Länge deutlich: etwa ein Drittel kurze Sätze (3 bis 6 Wörter), etwa die Hälfte mittellange (7 bis 12 Wörter), der Rest lange (ab 13 Wörtern). Mische die Längen, statt sie zu gruppieren.
- Variiere den Satzbau: einfache Hauptsätze, Fragen, Aufforderungen, Ausrufe und Sätze, die mit dem Nebensatz beginnen. Höchstens ein Drittel der Sätze folgt dem Muster Hauptsatz + Nebensatz.
- Auch kurze Sätze sollen natürlich klingen und auf diesem Niveau etwas beibringen, zum Beispiel feste Wendungen oder trennbare Verben.
- "de" ist der deutsche Satz. Jeder Satz kommt nur einmal vor.
- "nl" enthält alle natürlichen niederländischen Übersetzungen, die üblichste zuerst. Berücksichtige andere Wortstellungen, Synonyme und je/jij, we/wij, ze/zij.
- Der deutsche Satz muss eindeutig sein, zum Beispiel bei du/Sie.
- Das Beispiel unten zeigt nur Format und Abwechslung. Übernimm seine Sätze nicht.
- Antworte nur mit JSON in genau diesem Format:

{
  "title": "Im Restaurant",
  "sentences": [
    {
      "de": "Hat es geschmeckt?",
      "nl": ["Heeft het gesmaakt?", "Was het lekker?"]
    },
    {
      "de": "Ich hätte gern einen Tisch am Fenster.",
      "nl": [
        "Ik wil graag een tafel bij het raam.",
        "Ik zou graag een tafel bij het raam willen."
      ]
    },
    {
      "de": "Weil die Küche schon geschlossen war, haben wir uns unterwegs nur noch schnell eine Portion Pommes geholt.",
      "nl": [
        "Omdat de keuken al dicht was, hebben we onderweg alleen nog snel een portie friet gehaald.",
        "Omdat de keuken al dicht was, hebben wij onderweg alleen nog snel een portie friet gehaald.",
        "Omdat de keuken al gesloten was, hebben we onderweg alleen nog snel een portie friet gehaald."
      ]
    }
  ]
}
`;
