# Lingo: Kacheln und Prompt – Design

Stand: 2026-12-28. Status: vom Nutzer freigegeben.

Das gültige Verhalten steht in [`/spec`](../../../spec). Dieser Entwurf zeigt nur noch den Verlauf.

Ergänzt das [Design des Satztrainings](2026-12-27-satztraining-design.md) und ersetzt dort die Bedienung der Wortkacheln und die Beschreibung der Prompt-Vorlage.

Mit **[Festlegung]** markierte Punkte hat Claude vorgeschlagen oder ergänzt. Sie dürfen korrigiert werden.

## Absicht

- Ein Satz, der zum ersten Mal geübt wird, beginnt mit Kacheln.
- Erzeugte Sätze sind gut, folgen aber fast immer demselben Schema: Hauptsatz, Nebensatz, mittlere Länge. Sie sollen abwechslungsreicher werden, auch mit kurzen Sätzen.
- Wer sich bei den Kacheln irrt, soll die Reihenfolge leicht ändern können. Bisher geht das nur durch Zurücknehmen und neues Antippen.

## Nicht-Ziele

- Verschieben mit der Tastatur (vom Nutzer so entschieden)
- Ziehen zwischen Vorrat und Satz; dafür genügt Antippen **[Festlegung]**
- Änderungen an vorhandenen Lektionen, am Importformat oder an den Abständen der Lernlogik

## Ansätze

- **A: Drag & Drop mit dem Angular CDK.** Schon als Abhängigkeit vorhanden, funktioniert mit Maus und Finger und unterstützt umbrechende Zeilen.
- **B: Pfeilknöpfe an jeder Kachel oder eine Einfügemarke.** Kein Ziehen nötig, beim Umsortieren aber umständlicher.
- **C: Eigener Drag-Code.** Mehr Aufwand ohne Vorteil gegenüber A.

Gewählt ist A. Der Nutzer will ausdrücklich Drag & Drop.

## Kacheln beim ersten Mal

- Neu ist ein Satz ohne Lernstand (kein Eintrag in `Progress`). `GET /api/units` liefert dafür je Satz zusätzlich `isNew`.
- Neue Sätze beginnen mit Kacheln, alle anderen mit dem Textfeld und dem Knopf „Kacheln zeigen“.
- **[Festlegung]** Im Kachelmodus wechselt der Knopf „Selbst tippen“ zum Textfeld. Es beginnt leer. „Kacheln zeigen“ führt zurück zu denselben Kacheln.
- **[Festlegung]** War ein neuer Satz falsch, kommt er bei der Wiederholung am Ende der Einheit mit Textfeld. „Kacheln zeigen“ bleibt möglich.
- Sobald Kacheln gezeigt wurden, gilt der Versuch als „mit Hilfe“, auch nach dem Wechsel zum Tippen. Ein neuer Satz landet dadurch auch bei richtiger Antwort auf Stufe 1 und kommt am nächsten Tag wieder.
- **[Festlegung]** Lassen sich die Kacheln eines neuen Satzes nicht laden, erscheint die übliche Meldung und das Textfeld. Ein gelöschter Satz wird wie bisher übersprungen. Während des Ladens erscheint kein Textfeld, damit nichts umspringt.

## Kacheln bedienen

```
Ich will heute Tee trinken.

[ik] [wil] [thee] [vandaag]     ← ziehen: verschieben, antippen: zurück
────────────────────────────
[drinken] [      ] [koffie]     ← benutztes Wort: leere Lücke
```

- Oben steht der Satz, unten der Vorrat. Die Wörter bleiben auch im Satz Kacheln.
- Antippen im Vorrat hängt das Wort hinten an den Satz an. Im Vorrat bleibt eine leere Lücke in gleicher Größe, damit die übrigen Wörter nicht springen. Die Lücke ist weder fokussierbar noch für Screenreader sichtbar.
- Ziehen im Satz verschiebt das Wort, auch über Zeilenumbrüche hinweg. Die anderen Wörter rücken dabei zur Seite.
- Antippen im Satz legt das Wort zurück in seine Lücke. Ein Ziehen löst kein Antippen aus.
- Gleiche Wörter bleiben unterscheidbar.
- Enter prüft weiterhin, die Leertaste tippt die fokussierte Kachel an. **[Festlegung]** Verschwindet die fokussierte Kachel, geht der Fokus auf eine andere, damit Enter und Leertaste weiter funktionieren.
- Nach dem Prüfen erscheint die Antwort wie bisher als Text.

## Prompt-Vorlage

Zahl der Sätze (40), Niveau (B1 bis B2), Regeln für Übersetzungen und JSON-Format bleiben. Neu sind Vorgaben zu Länge und Satzbau **[Festlegung der Anteile]**:

- etwa ein Drittel kurz (3 bis 6 Wörter), etwa die Hälfte mittellang (7 bis 12), der Rest lang (ab 13), in gemischter Reihenfolge
- wechselnde Formen: einfache Hauptsätze, Fragen, Aufforderungen, Ausrufe, vorangestellte Nebensätze
- höchstens ein Drittel nach dem Muster Hauptsatz + Nebensatz
- auch kurze Sätze sind natürlich und auf dem Niveau sinnvoll, etwa durch feste Wendungen oder trennbare Verben

Das JSON-Beispiel zeigt mehrere Sätze verschiedener Länge und Form, weil sich Antworten stark am Beispiel ausrichten.

## Tests

- Backend: `isNew` bei neuen und bei schon geübten Sätzen.
- Frontend: Startmodus neuer und bekannter Sätze, Wechsel zum Tippen mit „mit Hilfe“, Textfeld bei der Wiederholung, Ladefehler, Lücke im Vorrat, Zurücklegen, Umsortieren und die danach gesendete Antwort.
- Von Hand im Browser: Ziehen mit Maus und Finger, auch über mehrere Zeilen.
- Die Wirkung des Prompts prüft der Nutzer an einer neu erzeugten Lektion.

## Dem Umsetzenden überlassen

Aufteilung in Komponenten und optische Details im Rahmen von Angular Material.
