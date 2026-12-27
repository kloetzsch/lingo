/** Vorlage für Claude; `[THEMA]` ersetzt der Nutzer selbst. */
export const LESSON_PROMPT = `Erstelle eine Lektion zum Übersetzen vom Deutschen ins Niederländische.

Thema: [THEMA]

- 40 abwechslungsreiche, alltagsnahe Sätze auf fortgeschrittenem Niveau (B1 bis B2).
- "de" ist der deutsche Satz. Jeder Satz kommt nur einmal vor.
- "nl" enthält alle natürlichen niederländischen Übersetzungen, die üblichste zuerst. Berücksichtige andere Wortstellungen, Synonyme und je/jij, we/wij, ze/zij.
- Der deutsche Satz muss eindeutig sein, zum Beispiel bei du/Sie.
- Antworte nur mit JSON in genau diesem Format:

{
  "title": "Im Restaurant",
  "sentences": [
    {
      "de": "Ich hätte gern einen Tisch am Fenster.",
      "nl": [
        "Ik wil graag een tafel bij het raam.",
        "Ik zou graag een tafel bij het raam willen."
      ]
    }
  ]
}
`;
