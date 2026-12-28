# Kacheln und Prompt Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Neue Sätze beginnen mit Kacheln, Kacheln lassen sich im Satz per Drag & Drop umsortieren, und die Prompt-Vorlage erzeugt abwechslungsreichere Sätze.

**Architecture:** Das Backend meldet je Satz, ob er neu ist. Satz und Vorrat aus Kacheln werden eine eigene Komponente `TileAnswer`, die nur die gewählte Reihenfolge kennt. `PracticePage` entscheidet, wann Kacheln oder Textfeld erscheinen, und sendet die Antwort.

**Tech Stack:** ASP.NET Core 10, xUnit; Angular 22, Material, `@angular/cdk/drag-drop` (schon vorhanden), Vitest.

**Spec:** `docs/superpowers/specs/2026-12-28-kacheln-und-prompt-design.md`

## Global Constraints

- Oberfläche, Fehlermeldungen und Codekommentare auf Deutsch, Bezeichner auf Englisch.
- Keine neuen Abhängigkeiten, keine Migration.
- Alle Befehle laufen über `./dev` im Projektordner.
- Umsortiert wird nur per Drag & Drop, nicht mit Pfeiltasten. Ziehen zwischen Vorrat und Satz gibt es nicht.
- Sobald Kacheln geladen wurden, gilt `usedTiles: true`, auch nach dem Wechsel zum Tippen.
- Gearbeitet wird auf dem Branch `kacheln-und-prompt`. Commits enden mit der Zeile `Co-Authored-By`, die die Sitzung vorgibt. Kein Push ohne Auftrag.

## Review Focus

1. Kacheln eines neuen Satzes laden nicht: Das Textfeld erscheint und ist benutzbar (Task 3).
2. Ein neuer Satz wurde gelöscht und der nächste ist auch neu: Dessen Kacheln laden, und die Knöpfe bleiben bis dahin gesperrt (Task 3).
3. Alle Kacheln sind benutzt: Der Fokus liegt auf einer sichtbaren Kachel, Enter prüft weiter (Task 2).
4. Dasselbe Wort doppelt im Satz: Beide Kacheln lassen sich einzeln verschieben und zurücklegen (Task 2).
5. Kachel gezogen und losgelassen: Sie wird dabei nicht zusätzlich angetippt und zurückgelegt (Task 4).

## Dateien

| Datei | Aufgabe |
|---|---|
| `backend/PracticeEndpoints.cs` | liefert `isNew` |
| `frontend/src/app/tile-answer.{ts,html,scss,spec.ts}` | neu: Satz und Vorrat aus Kacheln |
| `frontend/src/app/practice-page.{ts,html,scss,spec.ts}` | Wahl zwischen Kacheln und Textfeld |
| `frontend/src/app/practice.service.ts` | `UnitSentence.isNew` |
| `frontend/src/app/lesson-prompt.ts`, `lesson-prompt.spec.ts` | Vorlage und Test (neu) |

---

### Task 1: Backend meldet neue Sätze

**Files:**
- Modify: `backend/PracticeEndpoints.cs`
- Test: `backend.tests/PracticeEndpointTests.cs`

**Interfaces:**
- Produces: `GET /api/units` liefert je Satz `{ id: number, source: string, isNew: boolean }`

- [ ] **Step 1: Test schreiben.** `UnitSentenceDto` um `bool IsNew` ergänzen, dazu:

```csharp
[Fact]
public async Task Einheit_kennzeichnet_neue_Saetze()
{
    await ImportLesson("Eins", ("a", ["Ik wil thee."]), ("b", ["Wij drinken koffie."]));
    var practiced = (await Unit("")).Sentences.Single(sentence => sentence.Source == "a");
    var response = await Client.PostAsJsonAsync(
        "/api/attempts", new AttemptRequest(Guid.NewGuid(), practiced.Id, null, false, false));
    response.EnsureSuccessStatusCode();

    var sentences = (await Unit("")).Sentences;

    Assert.False(sentences.Single(sentence => sentence.Source == "a").IsNew);
    Assert.True(sentences.Single(sentence => sentence.Source == "b").IsNew);
}
```

- [ ] **Step 2: Fehlschlag prüfen.** `./dev dotnet test backend.tests` → der neue Test schlägt fehl, weil `IsNew` immer `false` ist.
- [ ] **Step 3: Umsetzen.** In der Antwort von `/api/units` je Satz `IsNew = sentences[id].DueOn is null` ergänzen.
- [ ] **Step 4: Tests prüfen.** `./dev dotnet test backend.tests` → alle grün.
- [ ] **Step 5: Commit.** `feat: mark new sentences in units`

### Task 2: Kacheln mit Drag & Drop

**Files:**
- Create: `frontend/src/app/tile-answer.ts`, `.html`, `.scss`, `.spec.ts`
- Modify: `frontend/src/app/practice-page.ts`, `.html`, `.scss`, `.spec.ts`

**Interfaces:**
- Produces: Komponente `TileAnswer`, Selektor `app-tile-answer`, mit
  - `tiles = input.required<string[]>()`
  - `picked = model.required<number[]>()` (Indizes in `tiles`, in Satzreihenfolge)
  - DOM: `.sentence button` sind die Wörter im Satz, `.pool button` alle Kacheln des Vorrats in unveränderter Reihenfolge

- [ ] **Step 1: Tests in `tile-answer.spec.ts` schreiben.** Kacheln `['de', 'en', 'man', 'de', 'vrouw']`, Komponente an `document.body` hängen (für den Fokus). Hilfen: `sentence()` und `pool()` liefern die Knöpfe, `words()` die getrimmten Texte im Satz.

```ts
/** jsdom kennt kein Layout; deshalb wird das Ablegen direkt gemeldet. */
async function drop(previousIndex: number, currentIndex: number) {
  const list = fixture.debugElement.query(By.directive(CdkDropList)).injector.get(CdkDropList);
  list.dropped.emit({ previousIndex, currentIndex } as CdkDragDrop<unknown>);
  await fixture.whenStable();
}
```

| Test | Ablauf | Erwartung |
|---|---|---|
| `hängt angetippte Wörter an und lässt eine Lücke` | Vorrat 2 antippen, dann 0 | `words()` = `['man', 'de']`; `pool()` hat weiter 5 Knöpfe; 2 und 0 haben `style.visibility === 'hidden'`, 1, 3 und 4 nicht |
| `legt ein Wort aus dem Satz zurück` | Vorrat 0, 2, 3 antippen, dann Satz 0 | `words()` = `['man', 'de']`; `picked()` = `[2, 3]`; Vorrat 0 wieder sichtbar |
| `sortiert per Ziehen um` | Vorrat 0, 2, 3 antippen, `drop(2, 0)` | `picked()` = `[3, 0, 2]` |
| `lässt die Reihenfolge beim Ablegen an gleicher Stelle` | Vorrat 0, 2 antippen, `drop(1, 1)` | `picked()` = `[0, 2]` |
| `hält den Fokus auf einer sichtbaren Kachel` | Beginn; Vorrat 0 antippen; Satz 0 antippen; alle fünf antippen | Fokus auf Vorrat 0; Vorrat 1; Vorrat 0; letztem Knopf in `sentence()` |

- [ ] **Step 2: Fehlschlag prüfen.** `./dev npm test -- --watch=false` → Komponente fehlt.
- [ ] **Step 3: `TileAnswer` umsetzen.**
  - Satz: `cdkDropList` mit `cdkDropListOrientation="mixed"`, je Wort ein Knopf `matButton="tonal"` mit `cdkDrag`, `@for` mit `track` auf den Kachelindex. `cdkDropListDropped` ordnet mit `moveItemInArray` auf einer Kopie von `picked` um.
  - Vorrat: je Kachel ein Knopf `matButton="outlined"`; benutzte per `[style.visibility]="'hidden'"`. So bleibt die Breite, und der Knopf ist weder fokussierbar noch für Screenreader sichtbar.
  - Fokus: anfangs erste Kachel im Vorrat. Nach dem Anhängen die nächste sichtbare Kachel rechts davon, sonst die erste sichtbare, sonst das letzte Wort im Satz. Nach dem Zurücklegen die wieder sichtbare Kachel. Gesetzt wird er nach dem Rendern (`afterNextRender` mit `Injector`).
  - Stil: beide Bereiche umbrechend mit 8px Abstand; der Satz hat eine Mindesthöhe von einer Kachelzeile (40px) und eine Trennlinie darunter (`--mat-sys-outline-variant`). Kacheln im Satz `cursor: grab` und `touch-action: none`, Platzhalter beim Ziehen (`.cdk-drag-placeholder`) mit `opacity: 0.3`.
  - `lang="nl"` und `aria-live="polite"` am Satz. Alle Knöpfe `type="button"`.
- [ ] **Step 4: In `PracticePage` einbauen.** Antwortzeile und Kachelliste im Formular durch `<app-tile-answer [tiles]="tiles" [(picked)]="picked" (keydown.enter)="checkFromTile($event)" />` ersetzen. `toggleTile`, `tileList`, dessen Fokus-Effekt und der Stil `.tiles` entfallen. Die Antwort als Text nach dem Prüfen bleibt.
- [ ] **Step 5: Seitentests anpassen.** In `baut die Antwort aus Kacheln` und `prüft auch im Kachelmodus mit Enter` die Selektoren auf `.pool button` und `.sentence button` umstellen; geprüft wird dieselbe gesendete Antwort (`man en de vrouw`). Im Enter-Test nach dem Antippen von `ik` die Taste auf `document.activeElement` auslösen. Neu: `prüft mit Enter, wenn alle Kacheln benutzt sind` (Kacheln `['ik', 'thee']`, beide antippen, Enter auf `document.activeElement`, erwartet Versuch mit `answer: 'ik thee'`).
- [ ] **Step 6: Tests und Build prüfen.** `./dev npm test -- --watch=false` und `./dev npm run build` → grün, keine Warnungen.
- [ ] **Step 7: Commit.** `feat: reorder sentence tiles by drag and drop`

### Task 3: Neue Sätze beginnen mit Kacheln

**Files:**
- Modify: `frontend/src/app/practice.service.ts`, `practice-page.ts`, `practice-page.html`
- Test: `frontend/src/app/practice-page.spec.ts`, `practice-session.spec.ts`

**Interfaces:**
- Consumes: `isNew` aus Task 1, `TileAnswer` aus Task 2
- Produces: `UnitSentence { id: number; source: string; isNew: boolean }`

- [ ] **Step 1: Tests schreiben.** Vorhandene Testsätze bekommen `isNew: false`. Neu: `const NEW_TEA = { ...TEA, isNew: true }`, `NEW_TABLE` entsprechend.

| Test | Ablauf | Erwartung |
|---|---|---|
| `beginnt neue Sätze mit Kacheln` | `start([NEW_TEA])` | vor der Antwort auf `/api/sentences/1/tiles` weder `input` noch `app-tile-answer`, „Weiß ich nicht“ gesperrt; danach `app-tile-answer` und „Selbst tippen“, kein „Kacheln zeigen“ |
| `beginnt geübte Sätze mit dem Textfeld` | `start([TEA])` | `input` vorhanden, keine Anfrage nach Kacheln |
| `wechselt von Kacheln zum Tippen und zurück` | `NEW_TEA`, Kacheln `['ik', 'thee']`, `ik` antippen, „Selbst tippen“ | leeres `input` mit Fokus; „Kacheln zeigen“ führt ohne neue Anfrage zurück, `ik` liegt noch im Satz |
| `zählt Tippen nach Kacheln als Hilfe` | `NEW_TEA`, „Selbst tippen“, `ik wil thee` senden | `answer: 'ik wil thee'`, `usedTiles: true` |
| `wiederholt neue Sätze mit dem Textfeld` | `NEW_TEA` mit Kacheln falsch beantworten, „Weiter“ | „Wiederholung, noch 1“, `input` vorhanden, keine Anfrage nach Kacheln; der nächste Versuch hat `usedTiles: false` |
| `zeigt das Textfeld, wenn die Kacheln nicht laden` | `NEW_TEA`, Kacheln mit 500 | Meldung „Die Kacheln konnten nicht geladen werden.“, `input` vorhanden, Versuch lässt sich mit `usedTiles: false` senden |
| `lädt nach einem gelöschten Satz die nächsten Kacheln` | `start([NEW_TEA, NEW_TABLE])`, erste Kacheln mit 404 | Anfrage `/api/sentences/2/tiles` läuft, „Weiß ich nicht“ gesperrt; nach der Antwort `app-tile-answer` |

- [ ] **Step 2: Fehlschlag prüfen.** `./dev npm test -- --watch=false`
- [ ] **Step 3: Umsetzen in `PracticePage`.**
  - Neues Signal `mode: 'text' | 'tiles'`. `tiles` bleibt der Speicher der geladenen Kacheln und bestimmt weiter `usedTiles`. `answer` richtet sich nach `mode`.
  - `resetSentence()` wird zu `startSentence()`: setzt wie bisher zurück und, wenn der aktuelle Satz `isNew` und die Sitzung nicht in der Wiederholung ist, `mode` auf `'tiles'` und lädt die Kacheln. Aufruf erst, nachdem die Sitzung gesetzt oder weitergeschaltet ist.
  - `showTiles(sentenceId)`: sind Kacheln schon geladen, nur `mode` wechseln; sonst laden und bei Erfolg wechseln. Bei einem Fehler außer 404 `mode` auf `'text'`.
  - `failSentence()` bei 404: erst Meldung und `busy` zurücksetzen, dann `drop()` und `startSentence()`. Andersherum würde die Sperre der neuen Anfrage gelöst.
  - Vorlage: `mode === 'tiles'` zeigt `app-tile-answer`, sobald Kacheln da sind, und den Knopf „Selbst tippen“ (gesperrt bei `busy`); sonst Textfeld und „Kacheln zeigen“.
- [ ] **Step 4: Tests und Build prüfen.** `./dev npm test -- --watch=false` und `./dev npm run build` → grün.
- [ ] **Step 5: Commit.** `feat: start new sentences with tiles`

### Task 4: Ziehen im echten Browser prüfen

jsdom kennt kein Layout, deshalb wird das Ziehen hier an der laufenden App geprüft.

**Files:** nur bei gefundenen Fehlern `frontend/src/app/tile-answer.*`

- [ ] **Step 1: Getrennt starten.** Eigene Compose-Umgebung mit eigenem Projektnamen, eigenen Ports und leerer Datenbank, damit Container und Lernstand des Nutzers unberührt bleiben. Die Zusatzdatei dafür liegt im Scratchpad, nicht im Projekt.
- [ ] **Step 2: Prüfen,** bei 1280px und bei 360px Breite mit Touch, mit einem Satz über mindestens zwei Kachelzeilen:
  - Wort innerhalb einer Zeile und in eine andere Zeile ziehen: Es landet dort, wo es losgelassen wurde.
  - Nach dem Loslassen liegt das Wort weiter im Satz (kein zusätzliches Antippen).
  - Antippen legt es zurück, die Kacheln im Vorrat springen nicht.
  - Danach sendet Enter die sichtbare Reihenfolge.
- [ ] **Step 3: Fehler beheben,** Tests erneut ausführen, Commit `fix: ...`. Ohne Fehler kein Commit.
- [ ] **Step 4: Eigene Testumgebung** samt ihrem Volume entfernen.

### Task 5: Prompt-Vorlage

**Files:**
- Modify: `frontend/src/app/lesson-prompt.ts`
- Create: `frontend/src/app/lesson-prompt.spec.ts`

- [ ] **Step 1: Test schreiben.**

```ts
import { LESSON_PROMPT } from './lesson-prompt';

describe('LESSON_PROMPT', () => {
  it('zeigt gültiges JSON mit kurzen, mittleren und langen Sätzen', () => {
    const example = JSON.parse(LESSON_PROMPT.slice(LESSON_PROMPT.indexOf('{')));
    const sentences: { de: string; nl: string[] }[] = example.sentences;
    const lengths = sentences.map(({ de }) => de.split(' ').length);
    expect(lengths.some((length) => length <= 6)).toBe(true);
    expect(lengths.some((length) => length >= 7 && length <= 12)).toBe(true);
    expect(lengths.some((length) => length >= 13)).toBe(true);
    expect(sentences.some(({ de }) => de.endsWith('?'))).toBe(true);
    expect(sentences.every(({ nl }) => nl.length > 0)).toBe(true);
    expect(LESSON_PROMPT).toContain('Thema: [THEMA]');
  });
});
```

- [ ] **Step 2: Fehlschlag prüfen.** `./dev npm test -- --watch=false`
- [ ] **Step 3: Inhalt von `LESSON_PROMPT` ersetzen:**

```
Erstelle eine Lektion zum Übersetzen vom Deutschen ins Niederländische.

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
        "Omdat de keuken al gesloten was, hebben we onderweg alleen nog snel een portie friet gehaald."
      ]
    }
  ]
}
```

- [ ] **Step 4: Tests prüfen.** `./dev npm test -- --watch=false` → grün, auch `kopiert den Prompt` in `admin-page.spec.ts`.
- [ ] **Step 5: Commit.** `feat: vary sentence length and structure in lesson prompt`
