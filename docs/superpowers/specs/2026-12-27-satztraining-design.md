# Lingo: Satztraining – Design

Stand: 2026-12-27. Status: vom Nutzer freigegeben.

Das gültige Verhalten steht in [`/spec`](../../../spec). Dieser Entwurf zeigt nur noch den Verlauf.

Mit **[Festlegung]** markierte Punkte hat Claude entschieden, nicht der Nutzer. Sie dürfen korrigiert werden.

## Absicht

Der Nutzer hat den Duolingo-Kurs für Niederländisch abgeschlossen und will mit eigenen Themen und Sätzen weiterlernen, ohne Werbung und ohne Abo. Lingo ist eine private Lernseite für genau eine Person. Sie läuft lokal in Docker.

## Ziele

- Deutsche Sätze frei tippend ins Niederländische übersetzen, mit Wortkacheln als Hilfe.
- Eigene Lektionen (Themen) per JSON einpflegen. Das JSON lässt der Nutzer von Claude erzeugen.
- In Einheiten zu 15 Sätzen üben, aus einer gewählten Lektion oder zufällig aus allen.
- Falsch beantwortete Sätze am Ende der Einheit und in wachsenden Abständen über Tage wiederholen.

## Nicht-Ziele

- Login, mehrere Nutzer, Betrieb außerhalb des eigenen Rechners
- Niederländisch → Deutsch (vom Nutzer so entschieden) und weitere Sprachen. Richtung und Sprache werden schon gespeichert, damit beides später ohne Verlust des Lernstands dazukommen kann. Deutsche Varianten und ein erweitertes Importformat gehören nicht zu dieser Version.
- Bearbeiten einzelner Sätze (Löschen geht), Wort-Statistiken, Audio, Punkte, Streaks

## Was es zum Fehlschlag machen würde

- Richtige Antworten gelten dauerhaft als falsch.
- Grammatikfehler (Artikel, Endungen) rutschen als Tippfehler durch.
- Der Lernstand geht bei Neuimport oder Abbruch verloren.
- Werbung, Kosten oder Abhängigkeit von Online-Diensten beim Üben.

## Rahmen

- Bestehender Stack: Angular 22 mit Material, ASP.NET Core 10 Minimal API, EF Core, PostgreSQL 18, Docker Compose.
- Oberfläche auf Deutsch.
- Die vorhandene Vokabelliste war nur ein geratener Platzhalter und wird samt Tabelle, Endpunkten und Seite entfernt.

## Ansätze

- **A: Wörter direkt am Satz (gewählt).** Jede Variante speichert ihre Wörter als Liste. Das genügt für Kacheln, falsche Kacheln und Auswertung. Es gibt keine Wort-Statistik, sie ließe sich aber aus den gespeicherten Sätzen nachrüsten.
- **B: Eigenes Wörterverzeichnis.** Jedes Wort steht einmal in der Datenbank und ist mit Sätzen verknüpft. Das ermöglicht gezieltes Üben schwacher Wörter, macht aber Import, Datenmodell und Auswertung deutlich aufwendiger.

Der Nutzer hat A gewählt: Es deckt alle Wünsche ab und verbaut B nicht.

## Datenmodell

| Tabelle | Inhalt |
|---|---|
| Lesson | Titel (eindeutig, ohne Beachtung der Groß-/Kleinschreibung), Sprache (vorerst immer `nl`) |
| Sentence | Lektion, Position, deutscher Text (je Lektion eindeutig) |
| Variant | Satz, Position, niederländischer Text, Wörter (`text[]`), Herkunft (Import oder eigene Antwort). Position 0 ist die angezeigte Hauptlösung. |
| Progress | Satz und Richtung (vorerst immer `de-nl`), Stufe 1–5, fällig am (Datum). Kein Eintrag heißt: neuer Satz. |
| Attempt | Satz und Richtung, Antwort, Ergebnis, Kacheln benutzt, Wiederholung ja/nein, Zeitpunkt, Stufe und Fälligkeit vor dem Versuch |

Löschen einer Lektion oder eines Satzes löscht alles, was daran hängt.

## Import

```json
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
```

- Ablauf: einfügen, **Prüfen** (zeigt Titel, Satzzahl, Fehler und Hinweise), dann **Importieren**. Der Import prüft selbst noch einmal und übernimmt alles oder nichts.
- Fehler: ungültiges JSON, fehlender Titel, keine Sätze, leerer deutscher Text, keine oder leere niederländische Variante, Titel über 200 oder Satz über 500 Zeichen. Fehler nennen die Nummer des Satzes.
- Hinweise ohne Abbruch: weniger als 15 Sätze; derselbe deutsche Satz mehrfach (Varianten werden zusammengeführt).
- **[Festlegung]** Ein umschließender Markdown-Codeblock wird entfernt, unbekannte Felder werden ignoriert.
- Gibt es den Titel schon, werden neue Sätze und Varianten hinten ergänzt. Bestehende Sätze, die Hauptlösung und der Lernstand bleiben unverändert. Der Import entfernt nie etwas. Prüfen zeigt an, wie viele Sätze und Varianten neu sind.

**Prompt kopieren** legt eine deutsche Vorlage in die Zwischenablage. Sie enthält den Platzhalter `[THEMA]`, bittet um 40 Sätze auf fortgeschrittenem Niveau, verlangt alle natürlichen niederländischen Varianten (die üblichste zuerst), zeigt das JSON-Format und fordert ausschließlich JSON als Antwort. **[Festlegung]** Satzzahl und Niveau.

## Zerlegen in Wörter

- An Leerzeichen trennen, Satzzeichen am Rand entfernen, typografische Apostrophe zu `'` vereinheitlichen, Unicode auf NFC normalisieren.
- Apostrophe und Bindestriche im Wort bleiben (`foto's`, `zo'n`, `e-mail`), ebenso der führende Apostroph in `'s`, `'t`, `'n`, `'k`, `'m`, `'r`.
- Reine Satzzeichen ergeben kein Wort. Gespeichert wird die Originalschreibung, verglichen in Kleinbuchstaben.

## Auswertung

Das Backend wertet aus. Die Antwort wird genauso zerlegt und wortweise (Editierabstand über Wörter) mit jeder Variante verglichen. Es zählt die Variante mit den wenigsten Fehlern, bei Gleichstand die mit den wenigsten Tippfehlern, dann die frühere.

- **Richtig:** keine Wortfehler. Tippfehler werden verziehen und angezeigt.
- **Falsch:** mindestens ein falsches, fehlendes oder überzähliges Wort. Die Anzeige markiert die Stellen und zeigt die nächstliegende Variante.
- **Tippfehler** ist eine Abweichung nur, wenn alles zutrifft **[Festlegung der genauen Regel]**:
  - Das erwartete Wort hat mindestens 5 Buchstaben.
  - Es ist genau ein Buchstabe falsch, zu viel, zu wenig oder mit dem Nachbarn vertauscht.
  - Die letzten zwei Buchstaben stimmen überein. So bleiben `word`/`wordt` und `werk`/`werkt` Fehler.
  - Endet das erwartete oder das getippte Wort auf `-e` oder `-en`, betrifft die Abweichung kein `t` oder `d`, tauscht keinen Vokal gegen einen anderen und fügt kein `s` ein oder lässt eines weg. So bleiben andere Zeitformen und Verben wie `werken`/`werkten`, `antwoorden`/`antwoordden`, `geven`/`gaven`, `moeten`/`moesten` und `liggen`/`leggen` Fehler.
  - Das getippte Wort kommt nicht selbst in einer Variante irgendeiner Lektion vor. So bleibt `kopen` statt `lopen` ein Fehler, wenn `kopen` bekannt ist.
- **[Festlegung]** Fehlende oder falsche Akzente (`een` statt `één`) gelten in jedem Wort als Tippfehler.
- **[Festlegung]** „Weiß ich nicht“ zeigt die Hauptlösung und zählt als falsch. Eine leere Antwort lässt sich nicht abschicken.

**„Meine Antwort war auch richtig“** erscheint nach jeder falschen, nicht leeren Antwort. Der Knopf speichert die Antwort als weitere Variante und wertet den Versuch von seinem Vorher-Stand aus als richtig. Bei einer Wiederholung wird nur die Variante gespeichert, der Lernstand bleibt. In beiden Fällen kommt der Satz in dieser Einheit nicht noch einmal. **[Festlegung]** Bis zum Weitergehen lässt sich der Klick rückgängig machen; Variante, Lernstand und Wiederholung sind dann wieder wie vorher.

## Wortkacheln

- Enter prüft auch hier, die Leertaste tippt eine Kachel an.
- Der Knopf „Kacheln zeigen“ ersetzt das Textfeld für diesen Satz. Antippen fügt ein Wort an, erneutes Antippen nimmt es zurück.
- Die Kacheln enthalten die Wörter der Hauptlösung und zufällig 0 bis 4 falsche aus anderen Sätzen derselben Lektion, damit die Zahl der übrigen Kacheln nicht verrät, ob noch ein Wort fehlt. Falsche Kacheln kommen in keiner Variante des Satzes vor. **[Festlegung]** Anzahl.
- **[Festlegung]** Das erste Wort des Satzes erscheint kleingeschrieben, damit es nichts verrät.
- Sobald die Kacheln gezeigt wurden, gilt der Versuch als „mit Hilfe“.

## Lernlogik

Stufen und Abstände: 1 → 1 Tag, 2 → 3 Tage, 3 → 7 Tage, 4 → 14 Tage, 5 → 30 Tage. Gerechnet wird in Kalendertagen der Zeitzone Europe/Berlin (konfigurierbar).

Nur der erste Versuch eines Satzes in einer Einheit ändert den Lernstand:

| Ausgangslage | Richtig, frei getippt | Richtig, mit Kacheln | Falsch |
|---|---|---|---|
| Neu | Stufe 2 **[Festlegung]** | Stufe 1 | Stufe 1 |
| Fällig | eine Stufe höher (höchstens 5) | Stufe bleibt | Stufe 1 |
| Noch nicht fällig (Auffüllsatz) | unverändert **[Festlegung]** | unverändert | Stufe 1 |

Außer bei „unverändert“ ist der Satz ab heute nach dem Abstand seiner Stufe wieder fällig. Auffüllsätze steigen nicht, damit mehrfaches Üben am selben Tag die Abstände nicht aushebelt.

## Einheit

1. Fällige Sätze, am längsten überfällige zuerst
2. neue Sätze (in einer Lektion in Importreihenfolge, bei „Zufällig“ gemischt)
3. noch nicht fällige Sätze, die als Nächstes fällig wären

Daraus werden die ersten 15 genommen und gemischt. Hat der Vorrat weniger, wird die Einheit kürzer. „Zufällig“ nutzt alle Lektionen.

Falsche Sätze kommen ans Ende der Einheit, bis sie richtig sind. Kacheln sind auch dort erlaubt. Jeder Versuch wird sofort gespeichert. Die Einheit selbst lebt nur im Browser; nach Abbruch oder Neuladen beginnt eine neue.

## Seiten

**Start:** Lektionen mit Satzzahl, fälligen und neuen Sätzen; Knopf „Zufällige Einheit“. Ohne Lektionen ein Hinweis mit Link zur Verwaltung.

**Üben:**

```
Im Restaurant                              4 / 15
─────────────────────────────────────────────────
Ich hätte gern einen Tisch am Fenster.

[ Ik wil graag een tafel bij de raam.           ]

✗ Fast: „de“ → „het“
  Ik wil graag een tafel bij het raam.

[Meine Antwort war auch richtig]         [Weiter]
```

Enter prüft und geht danach weiter. Der Zähler zählt die 15 Sätze, Wiederholungen erscheinen als „Wiederholung, noch 3“. Am Ende stehen die Zahl der im ersten Versuch richtigen Sätze und die Liste der falschen.

**Verwaltung:**

```
Lektionen                                [Prompt kopieren]
──────────────────────────────────────────────────────────
Im Restaurant      40 Sätze   12 fällig          [Löschen]

JSON einfügen: [                               ]  [Prüfen]
✓ „Auf Reisen“, 35 Sätze, keine Fehler      [Importieren]
```

Ein Klick auf eine Lektion klappt ihre Sätze mit allen Varianten auf. Jeder Satz hat dort einen eigenen Löschknopf:

```
Im Restaurant      40 Sätze   12 fällig          [Löschen]
  Ich hätte gern einen Tisch am Fenster.         [Löschen]
    Ik wil graag een tafel bij het raam.
    Ik zou graag een tafel bij het raam willen.
```

Löschen fragt bei Lektionen und Sätzen nach, weil auch der Lernstand verschwindet. **[Festlegung]** Steht ein gelöschter Satz bei einem späteren Import wieder im JSON, wird er als neuer Satz angelegt.

Wurde ein Satz während der Einheit gelöscht, wird er übersprungen.

Schlägt eine andere Anfrage fehl, bleibt die Eingabe erhalten und eine Meldung erscheint. Der Versuch lässt sich erneut abschicken.

## Tests

Automatisch getestet werden Zerlegung, Auswertung (besonders Artikel, Endungen, Tippfehler), Stufenlogik, Zusammenstellung der Einheit, Import mit Zusammenführen, das nachträgliche Anerkennen einer Antwort und der Übungsablauf im Frontend.

## Dem Umsetzenden überlassen

Zuschnitt der API, Dateistruktur, Testwerkzeuge, optische Details im Rahmen von Angular Material.
