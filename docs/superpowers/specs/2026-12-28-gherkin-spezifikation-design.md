# Lingo: Spezifikation in Gherkin – Design

Stand: 2026-12-28. Status: vom Nutzer freigegeben.

Mit **[Festlegung]** markierte Punkte hat Claude vorgeschlagen. Sie dürfen korrigiert werden.

## Absicht

Der Nutzer will künftig nur noch an der Spezifikation arbeiten und das Programmieren weitgehend der KI überlassen. Dafür braucht es eine Beschreibung des heutigen Verhaltens an einer Stelle und eine automatische Prüfung, dass der Code sie einhält.

## Ziele

- `/spec` beschreibt alle vorhandenen Funktionen in deutschem Gherkin.
- Jedes Szenario läuft als Test, lokal und in der CI.
- Neue Funktionen beginnen mit einer Änderung in `/spec`.

## Nicht-Ziele

- Neues oder geändertes Verhalten der App
- Technische Details ohne sichtbare Wirkung, etwa der OpenAPI-Vertrag oder das Verhalten bei doppelt gesendeten Anfragen. Sie bleiben in den bisherigen Tests.
- Ein eigener Spezifikations-Skill. Genutzt wird der Brainstorming-Skill von Superpowers, angepasst über die `AGENTS.md`. **[Festlegung]**

## Was es zum Fehlschlag machen würde

- Szenarien lesen sich wie Testcode (Klickfolgen, IDs, JSON-Felder) statt wie Regeln.
- Ein Szenario läuft nicht mit, ohne dass es auffällt.
- Die KI ändert ein Szenario, damit ein Test grün wird.

## Ansätze

- **A: Regeln im Backend, Bedienung im Browser (vom Nutzer gewählt).** Schnell, mit stellbarem Datum; braucht zwei Testwerkzeuge.
- **B: Alles im Browser.** Ein Werkzeug, aber langsam bei vielen Beispielen, und die fertige App bräuchte eine verstellbare Uhr.
- **C: Gherkin nur mit vorhandenen Tests verknüpfen.** Wenig Aufwand, aber Text und Test können auseinanderlaufen.

## Aufbau und Umfang

| Datei in `spec/` | Inhalt |
|---|---|
| `lektionen/importieren.feature` | Prüfen vor dem Import, Fehler und Hinweise, alles oder nichts, vorhandene Lektion ergänzen, Lernstand bleibt |
| `lektionen/verwalten.feature` | Sätze und Varianten ansehen, Satz und Lektion nach Rückfrage löschen |
| `lektionen/prompt.feature` | Vorlage kopieren, Vorgaben zu Anzahl, Niveau, Länge und Satzbau |
| `lektionen/uebersicht.feature` | Startseite mit Satzzahl, fälligen und neuen Sätzen, Hinweis ohne Lektionen |
| `lernen/antwort-auswerten.feature` | Schreibweise und Satzzeichen, Tippfehler, Grammatikfehler, Akzente, mehrere Varianten, „Weiß ich nicht“ |
| `lernen/wiederholen.feature` | Abstände von 1, 3, 7, 14 und 30 Tagen, Wirkung von Kacheln, Fehlern und zu frühem Üben |
| `lernen/einheit-zusammenstellen.feature` | 15 Sätze, Reihenfolge der Auswahl, zufällige Einheit, kleiner Vorrat |
| `ueben/ablauf.feature` | Anzeige des Ergebnisses, Tastatur, Wiederholung am Ende, Zusammenfassung, gelöschter Satz, Verbindungsfehler |
| `ueben/kacheln.feature` | Start neuer Sätze, falsche Kacheln, antippen, umsortieren, wechseln zum Tippen |
| `ueben/antwort-anerkennen.feature` | „Meine Antwort war auch richtig“, Rückgängig, Wirkung auf Lernstand und Einheit |

Grundlage sind die Entwürfe zum Satztraining und zu Kacheln und Prompt, abgeglichen mit Code und Tests. Widersprechen sich Entwurf und Code, entscheidet der Nutzer.

## Stil

```gherkin
# language: de
Funktionalität: Sätze wiederholen
  Sätze kommen in wachsenden Abständen wieder, damit sie im Gedächtnis bleiben.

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
```

- Jede Datei erklärt oben in ein bis zwei Sätzen den Zweck. `Regel` nennt die Regel, Szenarien belegen sie.
- Geschrieben aus Sicht des Lernenden. Beschriftungen von Knöpfen nur, wenn es auf sie ankommt.
- Viele gleichartige Fälle, etwa Tippfehler, stehen als Beispieltabelle.

## Ausführung

- **Backend:** Reqnroll mit xUnit in `backend.tests`. Es nutzt die vorhandene Testdatenbank und die stellbare Uhr. Läuft mit `./dev dotnet test backend.tests`.
- **Browser:** playwright-bdd in `e2e`, gegen die fertigen Container. Läuft mit `./dev e2e`. Der Container braucht dafür Lesezugriff auf `spec/`.
- **Zuordnung [Festlegung]:** Szenarien mit dem Tag `@browser` laufen im Browser, alle anderen im Backend. Ein vergessenes Tag führt so zu einem Fehler statt zu einer Lücke.
- Nicht umgesetzte Schritte lassen den Lauf auf beiden Seiten fehlschlagen.
- Browser-Szenarien legen ihre Daten selbst an und hängen nicht voneinander ab. Verbindungsfehler simuliert der Browser.
- Vor allem anderen prüft ein kleiner Durchstich mit je einem Szenario, dass beide Werkzeuge mit .NET 10, der vorhandenen Playwright-Version und deutschem Gherkin zurechtkommen.

## Vorhandene Tests **[Festlegung]**

- Backend-Tests, deren Aussage vollständig in einem Szenario steht, entfallen. Sonst müsste jede Regel doppelt gepflegt werden.
- Der Gesamttest in `e2e/tests/app.spec.ts` geht in Szenarien auf, der Test der Swagger-Oberfläche bleibt.
- Frontend-Tests bleiben unverändert.

## Künftige Arbeitsweise

In die `AGENTS.md` kommen diese Regeln:

1. `/spec` ist maßgeblich für das Verhalten der App.
2. Änderungen am Verhalten beginnen in `/spec`. Der Nutzer gibt die Szenarien frei, erst dann entsteht Code.
3. Brainstorming ergibt geänderte Szenarien. Ein Entwurf in `docs/superpowers/specs` entsteht nur zusätzlich, wenn technische Entscheidungen festzuhalten sind.
4. Die KI ändert freigegebene Szenarien nie von sich aus. Passt eines nicht zum Code oder ist es unklar, fragt sie nach.
5. Schritte im Testcode prüfen genau das, was im Szenario steht.
6. Spezifikation und Code kommen gemeinsam nach `main`.

Die README verweist auf `/spec`. Die beiden bisherigen Entwürfe bleiben als Verlauf erhalten und bekommen oben den Hinweis, dass jetzt `/spec` gilt.

Die C4-Dokumentation ändert sich nicht, weil keine Bausteine, Dienste oder Beziehungen der App dazukommen.

## Reihenfolge

1. Durchstich mit beiden Werkzeugen
2. Alle Feature-Dateien schreiben
3. **Der Nutzer liest die Szenarien und gibt sie frei**
4. Schritte umsetzen und abgedeckte Tests entfernen
5. Stichprobe: Regeln im Code absichtlich verletzen und prüfen, dass die passenden Szenarien fehlschlagen
6. `AGENTS.md` und README anpassen; prüfen, dass die CI beide Läufe enthält

## Dem Umsetzenden überlassen

Dateistruktur des Testcodes, genaue Formulierung der Schritte, Konfiguration der Werkzeuge.
