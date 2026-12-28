# Gherkin-Spezifikation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `/spec` beschreibt das heutige Verhalten von Lingo in deutschem Gherkin, und jedes Szenario läuft als Test.

**Architecture:** Szenarien mit `@browser` führt playwright-bdd gegen die fertigen Container aus, alle anderen Reqnroll in `backend.tests` gegen die API mit Testdatenbank und stellbarer Uhr. Beide lesen dieselben Dateien in `spec/`. An der App selbst ändert sich nichts.

**Tech Stack:** Reqnroll mit xUnit 2, playwright-bdd, Playwright, Docker Compose, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-28-gherkin-spezifikation-design.md`

## Global Constraints

- Neue Pakete, genau diese Versionen: `Reqnroll.xUnit` 3.3.4, `playwright-bdd` 10.0.0. `@playwright/test` bleibt 1.66.1.
- Dateien unter `backend/` und `frontend/` bleiben unverändert (Ausnahme: vorübergehend in Task 5).
- Szenarien auf Deutsch, aus Sicht des Lernenden, ohne IDs, JSON-Felder (außer beim Importformat), Stufen oder Klickfolgen. Statt „Stufe 3“ steht „in 7 Tagen wieder fällig“.
- Jede Datei beginnt mit `# language: de` und erklärt unter `Funktionalität` in ein bis zwei Sätzen den Zweck. Szenarien stehen unter einer `Regel`. Gleichartige Fälle sind ein `Szenariogrundriss`.
- Einziges erlaubtes Tag: `@browser`.
- Widerspricht der Code einem Entwurf, nichts angleichen, sondern den Nutzer fragen. Nach der Freigabe in Task 2 wird kein Szenario ohne Rückfrage geändert.
- Bezeichner auf Englisch, Kommentare und Testnamen auf Deutsch, wie im Bestand.
- Installiert sein muss nur Docker, alles läuft über `./dev`.
- Branch `gherkin-spezifikation`. Commits enden mit der Zeile `Co-Authored-By`, die die Sitzung vorgibt. Kein Push ohne Auftrag.
- C4-Doku: entfällt, weil keine Bausteine, Dienste oder Beziehungen der App dazukommen.

## Review Focus

1. Schritt ohne Umsetzung: Der Lauf schlägt fehl, statt das Szenario zu überspringen (Task 1, beide Werkzeuge).
2. `@ignore`, `@skip`, `@only` oder vertipptes `@browser`: `SpecTests` schlägt fehl, damit kein Szenario still ausfällt (Task 1).
3. Zufall bei Einheiten und Kacheln: Szenarien fragen oft genug ab, um nicht gelegentlich zu scheitern (Task 3).
4. Reste eines vorigen Browser-Szenarios: Jedes beginnt ohne Lektionen (Task 4).
5. Schritt, der nichts prüft: Absichtliche Fehler im Code müssen auffallen (Task 5).

## Dateien

| Datei | Aufgabe |
|---|---|
| `spec/**/*.feature` | zehn Dateien, Aufteilung wie im Design |
| `backend.tests/Spec/App.cs` | API, Uhr und Datenbank für ein Szenario |
| `backend.tests/Spec/LessonSteps.cs`, `LearningSteps.cs`, `UnitSteps.cs` | Schritte nach Ordner: Import und Übersicht; Auswertung, Wiederholen, Anerkennen; Einheit und Kacheln |
| `backend.tests/SpecTests.cs` | prüft die Tags |
| `backend.tests/reqnroll.json`, `backend.tests/spec.runsettings` | Einstellungen von Reqnroll, Filter gegen `@browser` |
| `e2e/steps/fixtures.ts` | `Given`/`When`/`Then`, leerer Anfang, API-Hilfen |
| `e2e/steps/lessons.ts`, `practice.ts` | Schritte für Verwaltung und Üben |

---

### Task 1: Durchstich mit beiden Werkzeugen

**Files:**
- Create: `spec/lernen/wiederholen.feature`, `spec/ueben/kacheln.feature` (je ein Szenario), `backend.tests/Spec/App.cs`, `backend.tests/Spec/LearningSteps.cs`, `backend.tests/SpecTests.cs`, `backend.tests/reqnroll.json`, `backend.tests/spec.runsettings`, `e2e/steps/fixtures.ts`, `e2e/steps/practice.ts`
- Modify: `backend.tests/Lingo.Api.Tests.csproj`, `e2e/package.json`, `e2e/package-lock.json`, `e2e/playwright.config.ts`, `compose.e2e.yaml`, `.gitignore`

**Interfaces:**
- Consumes: `ApiTest` (`Time`, `Client`, `WithDb`, `ImportLesson`, `DisposeAsync`)
- Produces (C#): `class App : ApiTest`, von Reqnroll je Szenario erzeugt und in Schrittklassen injiziert. Öffentlich: `HttpClient Http`, `FakeTimeProvider Clock`, `DateOnly Today`, `Task<T> Db<T>(Func<LingoDbContext, Task<T>>)`, `Task<int> Import(string title, params (string De, string[] Nl)[] sentences)`, `Task SetProgress(string source, int stage, DateOnly dueOn)`, `Task<DateOnly?> DueOn(string source)`
- Produces (TS): `Given`, `When`, `Then` aus `fixtures.ts`; Fixture `api` mit `importLesson(title: string, sentences: Record<string, string[]>)` und `practise(source: string)`, das den Satz über `/api/attempts` einmal beantwortet

- [ ] **Step 1: Zwei Szenarien schreiben**

`spec/lernen/wiederholen.feature`: das Beispiel „Sätze wiederholen“ aus dem Abschnitt „Stil“ des Designs, unverändert.

`spec/ueben/kacheln.feature`:

```gherkin
# language: de
Funktionalität: Mit Wortkacheln antworten
  Kacheln helfen bei Sätzen, die noch nicht frei von der Hand gehen.

  @browser
  Regel: Ein neuer Satz beginnt mit Kacheln, ein geübter mit dem Textfeld

    Szenario: Satz zum ersten Mal üben
      Angenommen der Satz "Ich will Tee." wurde noch nie geübt
      Wenn ich ihn übe
      Dann beantworte ich ihn mit Kacheln
```

- [ ] **Step 2: Reqnroll einbinden**

In der `csproj`: Paket `Reqnroll.xUnit` 3.3.4, `ReqnrollUseIntermediateOutputPathForCodeBehind` = `true`, `RunSettingsFilePath` = `$(MSBuildProjectDirectory)/spec.runsettings` und

```xml
<ReqnrollFeatureFile Include="..\spec\**\*.feature" Link="Spec\%(RecursiveDir)%(Filename)%(Extension)" />
```

`spec.runsettings` setzt unter `RunConfiguration` den `TestCaseFilter` auf `Category!=browser`. `reqnroll.json` setzt `runtime.missingOrPendingStepsOutcome` auf `Error`.

- [ ] **Step 3: Fehlende Schritte schlagen fehl**

Run: `./dev dotnet test backend.tests`
Expected: FAIL. Fünf Beispiele von „Fälligen Satz richtig beantworten“ melden fehlende Schritte, das Kachel-Szenario taucht nicht auf. Wird es doch ausgeführt oder werden fehlende Schritte übersprungen, zuerst die Einstellungen korrigieren.

- [ ] **Step 4: `App` und die drei Schritte umsetzen**

„heute nach n Tagen wieder fällig“ heißt: Stufe mit Abstand n, `DueOn` = `App.Today`. Geantwortet wird über `POST /api/attempts`, geprüft über `DueOn`. Ein `[AfterScenario]` ruft `App.DisposeAsync()` auf, damit keine Testdatenbanken liegen bleiben.

- [ ] **Step 5: Tags absichern**

`SpecTests` findet `spec/` über `[CallerFilePath]`:

```csharp
[Fact]
public void Nur_das_Tag_browser_ist_erlaubt()
{
    var files = Directory.GetFiles(SpecFolder(), "*.feature", SearchOption.AllDirectories);
    Assert.NotEmpty(files);
    var tags = files.SelectMany(File.ReadLines)
        .Select(line => line.Trim())
        .Where(line => line.StartsWith('@'));
    Assert.All(tags, tag => Assert.Equal("@browser", tag));
}
```

Run: `./dev dotnet test backend.tests` → PASS. Einmal `@ignore` über ein Szenario setzen → FAIL, wieder entfernen.

- [ ] **Step 6: playwright-bdd einbinden**

- `./dev npm --prefix ../e2e install --save-dev --save-exact playwright-bdd@10.0.0`
- `compose.e2e.yaml`: zusätzliches Volume `./spec:/spec:ro`; Befehl `npm ci && npx bddgen && npx playwright test`
- `playwright.config.ts`: zwei Projekte. `spec` mit `defineBddProject({ name: 'spec', featuresRoot: '../spec', steps: 'steps/*.ts', tags: '@browser' })`, `tests` mit `testDir: 'tests'`. `missingSteps` bleibt beim Standard `fail-on-gen`.
- `.gitignore`: `e2e/.features-gen/`

Run: `./dev e2e` → FAIL, `bddgen` nennt die drei fehlenden Schritte.

- [ ] **Step 7: Browser-Schritte umsetzen**

`fixtures.ts` löscht vor jedem Szenario alle Lektionen über `/api/lessons` und lässt es scheitern, wenn die Seite einen JavaScript-Fehler wirft (`pageerror`). „Dann beantworte ich ihn mit Kacheln“ prüft: `.pool` sichtbar, Textfeld „Auf Niederländisch“ nicht vorhanden.

Run: `./dev e2e` → PASS, Szenario und bisherige Tests.

- [ ] **Step 8: Commit** – `test: run gherkin scenarios against backend and browser`

Funktioniert eines der Werkzeuge nicht mit .NET 10, deutschem `Regel` oder den Dateien außerhalb des Projekts: anhalten und dem Nutzer Alternativen nennen.

---

### Task 2: Alle Szenarien schreiben

**Files:**
- Create/Modify: die zehn Dateien in `spec/` laut Design

**Interfaces:**
- Produces: den Wortlaut aller Schritte. Gleiche Bedeutung heißt überall gleicher Wortlaut.

(B) steht für `@browser`. Jede Zeile ist mindestens eine `Regel`. Als Vorlage für Beispiele dienen die in Task 3 genannten Tests.

- [ ] **Step 1: `lektionen/`**

`importieren`:
- Prüfen zeigt Titel, Satzzahl, neue Sätze und Varianten und speichert nichts.
- Importieren geht erst nach fehlerfreier Prüfung; eine Änderung am JSON verlangt eine neue Prüfung (B).
- Fehler nennen Ursache und Satznummer: alle Meldungen aus `LessonImportTests.Meldet_Fehler`, dazu Titel über 200 und Text über 500 Zeichen.
- Mit einem Fehler wird nichts importiert.
- Hinweise verhindern den Import nicht: weniger als 15 Sätze; doppelte deutsche Sätze werden zusammengeführt.
- Umschließender Codeblock und unbekannte Felder stören nicht.
- Gleicher Titel, Groß-/Kleinschreibung egal: Neues kommt hinten dazu; Hauptlösung, vorhandene Sätze und Fälligkeit bleiben; nichts wird entfernt.
- Scheitert der Import, bleibt das JSON im Feld (B).

`verwalten` (alles B): aufgeklappte Lektion zeigt Sätze mit allen Varianten; Satz und Lektion löschen erst nach Rückfrage, Abbrechen ändert nichts; ein gelöschter und neu importierter Satz ist wieder neu.

`prompt` (B): Kopieren legt die Vorlage in die Zwischenablage. Sie enthält `[THEMA]`, 40 Sätze, B1 bis B2, die drei Längen mit ihren Anteilen, höchstens ein Drittel Hauptsatz + Nebensatz, alle Varianten mit der üblichsten zuerst und „nur JSON“. Das Beispiel darin lässt sich ohne Fehler prüfen.

`uebersicht`: Satzzahl, fällige und neue Sätze je Lektion; ohne Lektionen Verweis auf die Verwaltung (B).

- [ ] **Step 2: `lernen/`**

`antwort-auswerten`:
- Groß-/Kleinschreibung, Satzzeichen und Art des Apostrophs zählen nicht.
- Ein Vertipper in Wörtern ab 5 Buchstaben wird verziehen und angezeigt; Tabelle mit allen Fällen aus `AnswerCheckerTests.Tippfehler`, gegliedert in verzeihlich, zu kurz, Grammatik, anderes bekanntes Wort, zwei Fehler.
- Fehlende Akzente gelten in jedem Wort als Tippfehler.
- Falsches, fehlendes oder überzähliges Wort: Antwort falsch, Abweichung wird benannt.
- Jede Variante gilt; gezeigt wird die nächstliegende, bei Gleichstand die frühere.
- „Weiß ich nicht“ zeigt die Hauptlösung und zählt als falsch.

`wiederholen`: neuer Satz frei 3 Tage, mit Kacheln 1, falsch 1; fälliger Satz frei nächster Abstand (höchstens 30), mit Kacheln gleicher Abstand, falsch 1; zu früh geübt und richtig unverändert, falsch 1; Wiederholung in derselben Einheit ändert nichts; der Tag wechselt um Mitternacht deutscher Zeit.

`einheit-zusammenstellen`: höchstens 15 Sätze; fällige vor neuen vor noch nicht fälligen; am längsten überfällige zuerst; neue in Importreihenfolge; zufällige Einheit aus allen Lektionen mit zufälligen neuen Sätzen; kleiner Vorrat ergibt eine kürzere Einheit.

- [ ] **Step 3: `ueben/`**

`ablauf` (alles B): Enter prüft und geht weiter; ohne Wort lässt sich nicht prüfen; falsche Sätze kommen am Ende, bis sie richtig sind, mit „Wiederholung, noch n“; Zähler „n / gesamt“; Zusammenfassung mit Zahl der im ersten Versuch richtigen und Liste der falschen Sätze; inzwischen gelöschter Satz wird übersprungen; bei Verbindungsfehler bleibt die Antwort stehen und lässt sich erneut senden; leere Einheit verweist auf die Verwaltung; nach Neuladen beginnt eine neue Einheit, der Lernstand bleibt.

`kacheln`:
- Backend: enthält alle Wörter der Hauptlösung, mehrfache mehrfach; 0 bis 4 falsche aus derselben Lektion, keine davon in einer Variante des Satzes; erstes Wort klein.
- B: Startmodus neuer und geübter Sätze; Wiederholung mit Textfeld; Wechsel zum Tippen und zurück; nach gezeigten Kacheln zählt auch Tippen als „mit Hilfe“ (was das für die Fälligkeit heißt, steht in `wiederholen`); antippen hängt an, erneut antippen legt zurück; Ziehen ändert die Reihenfolge; Leertaste tippt an; laden die Kacheln nicht, erscheint das Textfeld.

`antwort-anerkennen`:
- Backend: Antwort gilt künftig als richtig; Fälligkeit wie bei sofort richtiger Antwort, auch mit Kacheln und nach Mitternacht; bei einer Wiederholung bleibt die Fälligkeit; Rückgängig stellt Übersetzungen und Fälligkeit wieder her.
- B: angeboten nach falscher Antwort, nicht nach „Weiß ich nicht“; der anerkannte Satz kommt in der Einheit nicht wieder, nach Rückgängig schon.

- [ ] **Step 4: Selbst prüfen**

Jede Aussage der beiden Entwürfe suchen: steht in einer Datei, ist technisch oder kommt auf eine Liste offener Fragen. Verhalten im Code ohne Entsprechung in den Entwürfen kommt ebenfalls auf die Liste. Schreibweisen gleicher Schritte vereinheitlichen.

- [ ] **Step 5: Commit** – `docs: describe features in gherkin`. Bis Task 4 schlagen die Testläufe wegen fehlender Schritte fehl, deshalb nicht nach `main`.

- [ ] **Step 6: ANHALTEN – Freigabe durch den Nutzer**

Dateien verlinken und die offenen Fragen stellen. Erst nach ausdrücklicher Freigabe weiter; Änderungswünsche vorher einarbeiten und committen.

---

### Task 3: Backend-Schritte

**Files:**
- Create: `backend.tests/Spec/LessonSteps.cs`, `backend.tests/Spec/UnitSteps.cs`
- Modify: `backend.tests/Spec/LearningSteps.cs`, `backend.tests/Spec/App.cs`
- Delete/Modify: abgedeckte Tests, siehe Step 4

**Interfaces:**
- Consumes: `App` aus Task 1, Wortlaut aus Task 2

- [ ] **Step 1: Schritte für `lektionen/` umsetzen** über `/api/lessons`, `/preview` und `/import`. Meldungen im vollen Wortlaut vergleichen.
- [ ] **Step 2: Schritte für `lernen/` und `antwort-anerkennen` umsetzen.** Zeit nur über `App.Clock` bewegen. Lernstand prüfen über das Datum, nicht über die Stufe.
- [ ] **Step 3: Schritte für Einheit und Kacheln umsetzen.** Bei Zufall mehrfach abfragen: falsche Kacheln 200-mal (alle Anzahlen 0 bis 4 kommen vor, keine andere), zufällige Einheit aus 20 neuen Sätzen 20-mal (nicht immer dieselbe Auswahl).

Run: `./dev dotnet test backend.tests` → PASS, keine übersprungenen Tests. Danach dreimal wiederholen, jedes Mal PASS.

- [ ] **Step 4: Abgedeckte Tests entfernen**

| Datei | Entfernen | Behalten |
|---|---|---|
| `AnswerCheckerTests`, `LearningScheduleTests`, `UnitComposerTests` | ganze Datei | – |
| `AttemptTests` | `Richtig_setzt_Stufe_2`, `Mit_Kacheln_setzt_Stufe_1`, `Falsch_zeigt_Abweichung_und_Loesung`, `Weiss_ich_nicht`, `Anerkennen_nach_Mitternacht…`, `Anerkennen_mit_Kacheln`, `Anerkennen_einer_Wiederholung` | alle übrigen, sie prüfen auch Gespeichertes ohne sichtbare Wirkung |
| `PracticeEndpointTests` | alle übrigen | `Unbekannte_Ids` |
| `LessonEndpointTests` | `Vorschau_speichert_nichts`, `Erneuter_Import_ergaenzt`, `Hinweis_bei_wenig_Saetzen`, `Liste_zaehlt_faellige_und_neue` | `Import_legt_Saetze_mit_Woertern_an`, `Import_mit_Fehlern_speichert_nichts`, `Loescht_Lektion_und_Satz` |
| `LessonImportTests` | alle übrigen | `Entfernt_Steuerzeichen…` |

Vor dem Löschen je Test das abdeckende Szenario benennen. Fehlt eines, bleibt der Test, und der Nutzer erfährt davon.

- [ ] **Step 5:** `./dev dotnet test backend.tests` → PASS. Commit – `test: check learning rules through gherkin`

---

### Task 4: Browser-Schritte

**Files:**
- Create: `e2e/steps/lessons.ts`
- Modify: `e2e/steps/practice.ts`, `e2e/steps/fixtures.ts`, `e2e/tests/app.spec.ts`

**Interfaces:**
- Consumes: `Given`/`When`/`Then` und `api` aus Task 1, Wortlaut aus Task 2

- [ ] **Step 1: Schritte für `lektionen/` umsetzen.** Bedienung über Rollen und Beschriftungen wie in `app.spec.ts`. Rückfragen über `page.on('dialog')`. Zwischenablage mit der Berechtigung `clipboard-read` auslesen.
- [ ] **Step 2: Schritte für `ueben/` umsetzen.** Die Reihenfolge der Sätze ist zufällig: Antworten richten sich nach dem angezeigten Satz (`.source`). Ziehen mit `page.mouse` in mehreren Bewegungen, damit das CDK es erkennt. Verbindungsfehler mit `page.route(…, route => route.abort())`, danach `page.unroute`. Ob eine Antwort „mit Hilfe“ zählt, zeigt die Oberfläche nicht: `usedTiles` in der gesendeten Anfrage prüfen. Ob der Lernstand nach dem Neuladen bleibt, zeigt die Zahl neuer Sätze auf der Startseite.
- [ ] **Step 3:** Aus `app.spec.ts` den Test „Lektion importieren, üben und löschen“ samt nur dort genutzter Hilfen entfernen. Der Swagger-Test bleibt.
- [ ] **Step 4:** `./dev e2e` dreimal → jedes Mal PASS, keine übersprungenen Szenarien. Commit – `test: check practice and administration through gherkin`

---

### Task 5: Bemerken die Szenarien Fehler?

Kein bleibender Code. Jede Änderung einzeln einbauen, den passenden Lauf starten, mit `git checkout -- backend frontend` zurücknehmen.

- [ ] **Step 1: Backend** (`./dev dotnet test backend.tests --filter FullyQualifiedName~Spec`; der Filter ersetzt den aus den Runsettings, deshalb `&Category!=browser` anhängen)

| Absichtlicher Fehler | Muss fehlschlagen |
|---|---|
| `LearningSchedule.Intervals`: 7 → 8 | `wiederholen` |
| `LearningSchedule.Next`: Prüfung `DueOn > today` entfernen | `wiederholen` |
| `AnswerChecker.MinTypoLength`: 5 → 4 | `antwort-auswerten` |
| `UnitComposer.Compose`: `later` vor `fresh` | `einheit-zusammenstellen` |
| `UnitComposer.MaxWrongTiles`: 4 → 5 | `kacheln` |
| `LessonImport.Merge`: neue Variante an Position 0 | `importieren` |
| Rückgängig setzt `UpdateProgress` nicht zurück | `antwort-anerkennen` |

- [ ] **Step 2: Browser** (`./dev e2e`)

| Absichtlicher Fehler | Muss fehlschlagen |
|---|---|
| `PracticeSession.next`: falsche Sätze nicht wiederholen | `ablauf` |
| `PracticePage.startSentence`: immer Textfeld | `kacheln` |
| `PracticePage.submit`: `usedTiles` immer `false` | `kacheln` |
| `AdminPage.removeSentence`: ohne Rückfrage | `verwalten` |
| `AdminPage.edit`: Prüfergebnis behalten | `importieren` |

- [ ] **Step 3:** Bleibt ein Fehler unbemerkt, den Testschritt schärfen. Müsste dafür das Szenario geändert werden, den Nutzer fragen. Am Ende `git status` ohne Änderungen in `backend/` und `frontend/`. Geschärfte Schritte committen – `test: tighten gherkin steps`

---

### Task 6: Arbeitsweise festhalten

**Files:**
- Modify: `AGENTS.md`, `README.md`, `docs/superpowers/specs/2026-12-27-satztraining-design.md`, `docs/superpowers/specs/2026-12-28-kacheln-und-prompt-design.md`, `.github/workflows/ci.yml`

- [ ] **Step 1: `AGENTS.md`**: neuer Abschnitt „Spezifikation (Gherkin)“ vor der Architekturdokumentation, mit den sechs Regeln aus „Künftige Arbeitsweise“ im Design und den Stilregeln aus den Global Constraints. Dazu: `@browser` nur, wenn es auf die Oberfläche ankommt, sonst Backend.
- [ ] **Step 2: `README.md`**: kurzer Abschnitt „Spezifikation“ mit Verweis auf `spec/` und den beiden Befehlen; „Was die CI absichert“ nennt die Szenarien.
- [ ] **Step 3: Entwürfe**: unter der Zeile „Stand“ der Hinweis, dass das gültige Verhalten in `/spec` steht und dieser Entwurf nur noch den Verlauf zeigt.
- [ ] **Step 4: CI**: Beide Läufe sind über `./dev dotnet test` und `./dev e2e` schon enthalten. Nur die Namen der Schritte ergänzen: „Backend und Lernregeln der Spezifikation testen“, „Bedienung laut Spezifikation im Browser testen“.
- [ ] **Step 5: Gesamtprüfung**: `./dev dotnet test backend.tests`, `./dev npm test -- --watch=false`, `./dev e2e`, `./dev c4` → alle erfolgreich; `git diff` ohne Änderungen an Diagrammen, `openapi.json`, `backend/`, `frontend/`.
- [ ] **Step 6: Commit** – `docs: make gherkin specification the source of truth`
