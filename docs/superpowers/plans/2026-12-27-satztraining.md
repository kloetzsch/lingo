# Satztraining Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Eigene deutsche Sätze in Einheiten zu 15 ins Niederländische übersetzen, mit Wiederholung über Tage und Lektionsimport per JSON.

**Architecture:** Das Backend zerlegt, bewertet und plant. Diese Regeln stehen in reinen, statischen Klassen ohne Datenbank; dünne Minimal-API-Endpunkte verbinden sie mit EF Core. Das Frontend hält nur die laufende Einheit (`PracticeSession`) und speichert jeden Versuch sofort.

**Tech Stack:** ASP.NET Core 10, EF Core 10, PostgreSQL 18, xUnit; Angular 22, Material, Vitest; Docker Compose.

**Spec:** `docs/superpowers/specs/2026-12-27-satztraining-design.md`

## Global Constraints

- Oberfläche, Fehlermeldungen und Codekommentare auf Deutsch, Bezeichner auf Englisch.
- Kein Login. Ports bleiben an `127.0.0.1` gebunden.
- Beim Üben keine Online-Dienste, auch keine Google Fonts.
- Einheit: 15 Sätze. Stufen 1–5 mit Abständen 1, 3, 7, 14, 30 Tagen. Zeitzone `Europe/Berlin`, konfigurierbar über `TimeZone`.
- Grenzen: Titel 200 Zeichen, Sätze und Antworten 500 Zeichen.
- Sprache immer `nl`, Richtung immer `de-nl`.
- Auf dem Rechner wird nur Docker vorausgesetzt. Alle Befehle laufen über `./dev` (Task 1).
- Gearbeitet wird auf dem Branch `satztraining`. Commits enden mit der Zeile `Co-Authored-By`, die die Sitzung vorgibt. Kein Push ohne Auftrag.

## Review Focus

1. Antwort verloren gegangen, Versuch erneut geschickt: Der Lernstand ändert sich nur einmal (Task 8).
2. Enter gedrückt gehalten: Das Ergebnis wird nicht übersprungen, kein Versuch doppelt gesendet (Task 11).
3. JSON mit falschen Typen (`"nl": "Text"`, `null`, Liste statt Objekt): verständliche Fehlermeldung statt Serverfehler (Task 6).
4. Üben kurz nach Mitternacht deutscher Zeit: „Heute“ ist der deutsche Kalendertag, nicht der UTC-Tag (Task 4).
5. Dasselbe Wort doppelt im Satz (`de man en de vrouw`): beide Kacheln sind einzeln benutzbar (Tasks 7 und 11).

## Dateien

| Datei | Aufgabe |
|---|---|
| `dev`, `compose.tools.yaml` | Werkzeuge und Testdatenbank in Containern |
| `backend/WordSplitter.cs` | Sätze zerlegen, Wörter normalisieren |
| `backend/AnswerChecker.cs` | Antwort bewerten |
| `backend/LearningSchedule.cs`, `backend/LocalCalendar.cs` | Stufen, heutiger Tag |
| `backend/Entities.cs`, `backend/LingoDbContext.cs` | Datenmodell |
| `backend/LessonImport.cs`, `backend/LessonEndpoints.cs` | Import, Verwaltung |
| `backend/UnitComposer.cs`, `backend/PracticeEndpoints.cs` | Einheit, Kacheln, Versuche |
| `backend.tests/` | Backend-Tests; liegt neben `backend/`, damit dessen Projekt sie nicht mitkompiliert |
| `frontend/src/app/lessons.service.ts`, `practice.service.ts` | API-Zugriff |
| `frontend/src/app/start-page.*`, `admin-page.*`, `practice-page.*` | Seiten |
| `frontend/src/app/practice-session.ts`, `lesson-prompt.ts` | Ablauf der Einheit, Prompt-Vorlage |

---

### Task 1: Werkzeuge und Testprojekt

**Files:**
- Create: `dev`, `compose.tools.yaml`, `.config/dotnet-tools.json`, `backend.tests/Lingo.Api.Tests.csproj`, `backend.tests/ApiTest.cs`, `backend.tests/HealthTests.cs`
- Modify: `.gitignore`, `backend/Dockerfile`, `backend/Program.cs`

**Interfaces:**
- Produces: `./dev dotnet …` (Arbeitsordner Repo), `./dev npm …` (Arbeitsordner `frontend`); `abstract class ApiTest : IAsyncLifetime` mit `HttpClient Client`, `FakeTimeProvider Time` (Start `2027-01-10T12:00:00Z`) und `Task<T> WithDb<T>(Func<LingoDbContext, Task<T>>)`. Jeder Test erhält eine eigene Datenbank.

- [ ] **Step 1: Werkzeug-Container anlegen**

`compose.tools.yaml`:

```yaml
name: lingo-tools

services:
  test-db:
    image: postgres:18-alpine
    environment:
      POSTGRES_PASSWORD: test
    tmpfs: /var/lib/postgresql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U postgres"]
      interval: 1s
      retries: 30

  dotnet:
    image: mcr.microsoft.com/dotnet/sdk:10.0
    user: "${HOST_UID}:${HOST_GID}"
    working_dir: /work
    volumes: [".:/work"]
    environment:
      HOME: /work/.tools-home
      LINGO_TEST_DB: Host=test-db;Username=postgres;Password=test
    depends_on:
      test-db:
        condition: service_healthy

  npm:
    image: node:24-alpine
    user: "${HOST_UID}:${HOST_GID}"
    working_dir: /work/frontend
    volumes: [".:/work"]
    environment:
      HOME: /work/.tools-home
```

`dev` (ausführbar):

```sh
#!/bin/sh
# Werkzeuge im Container: ./dev dotnet test backend.tests | ./dev npm test
set -e
cd "$(dirname "$0")"
case "$1" in
  dotnet | npm) ;;
  *) echo "Aufruf: ./dev dotnet|npm …" >&2; exit 2 ;;
esac
export HOST_UID="$(id -u)" HOST_GID="$(id -g)"
mkdir -p .tools-home
[ -t 0 ] && tty="" || tty="-T"
exec docker compose -f compose.tools.yaml run --rm $tty "$1" "$@"
```

`.gitignore` ergänzen: `.tools-home/`, `backend.tests/bin/`, `backend.tests/obj/`.

- [ ] **Step 2: Testprojekt und ef-Tool anlegen**

```bash
./dev dotnet new xunit -o backend.tests -n Lingo.Api.Tests
./dev dotnet add backend.tests reference backend
./dev dotnet add backend.tests package Microsoft.AspNetCore.Mvc.Testing --version 10.0.16
./dev dotnet add backend.tests package Microsoft.Extensions.TimeProvider.Testing
./dev dotnet new tool-manifest
./dev dotnet tool install dotnet-ef --version "10.*"
```

Das erzeugte `UnitTest1.cs` löschen.

- [ ] **Step 3: Test schreiben**

```csharp
public class HealthTests : ApiTest
{
    [Fact]
    public async Task Health_meldet_ok() =>
        Assert.Equal("Healthy", await Client.GetStringAsync("/api/health"));
}
```

- [ ] **Step 4: Test laufen lassen**

Run: `./dev dotnet test backend.tests`
Expected: FAIL, `ApiTest` nicht gefunden

- [ ] **Step 5: `ApiTest` umsetzen**

`WebApplicationFactory<Program>` mit `UseSetting("ConnectionStrings:Lingo", …)`: Verbindung aus `LINGO_TEST_DB` plus `Database=lingo_<guid>`. `TimeProvider` wird durch `Time` ersetzt. Nach jedem Test `EnsureDeletedAsync`. In `Program.cs` `TimeProvider.System` als Singleton registrieren und Enums als camelCase-Strings serialisieren (`ConfigureHttpJsonOptions`, `JsonStringEnumConverter`).

- [ ] **Step 6: Laufzeit-Image für Unicode und Zeitzonen vorbereiten**

Das Alpine-Image enthält weder ICU noch Zeitzonendaten. In der letzten Stufe von `backend/Dockerfile` vor `USER`:

```dockerfile
RUN apk add --no-cache icu-libs icu-data-full tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
```

- [ ] **Step 7: Prüfen**

Run: `./dev dotnet test backend.tests && docker compose build backend`
Expected: 1 Test bestanden, Image gebaut

- [ ] **Step 8: Commit** – `chore: run tools and tests in containers`

---

### Task 2: Sätze zerlegen

**Files:** Create `backend/WordSplitter.cs`, `backend.tests/WordSplitterTests.cs`

**Interfaces:**
- Produces: `static class WordSplitter` mit `string[] Split(string text)` (Originalschreibung), `string Key(string word)` (Kleinbuchstaben) und `string Fold(string word)` (Key ohne Akzente)

- [ ] **Step 1: Tests schreiben**

```csharp
[Theory]
[InlineData("Ik wil graag een tafel.", "Ik|wil|graag|een|tafel")]
[InlineData("Zo'n foto's, hè?", "Zo'n|foto's|hè")]
[InlineData("’s Avonds is ’t koud – echt!", "'s|Avonds|is|'t|koud|echt")]
[InlineData("Hij zei: 'Kom maar.'", "Hij|zei|Kom|maar")]
[InlineData("Stuur een e-mail…", "Stuur|een|e-mail")]
[InlineData("  ?! ", "")]
public void Zerlegt(string text, string expected) =>
    Assert.Equal(expected, string.Join('|', WordSplitter.Split(text)));

[Fact]
public void Vereinheitlicht_Unicode() =>
    Assert.Equal(WordSplitter.Split("één"), WordSplitter.Split("e\u0301e\u0301n"));

[Fact]
public void Key_und_Fold()
{
    Assert.Equal("één", WordSplitter.Key("Één"));
    Assert.Equal("een", WordSplitter.Fold("Één"));
}
```

- [ ] **Step 2:** Run `./dev dotnet test backend.tests --filter WordSplitterTests` – Expected: FAIL (Klasse fehlt)
- [ ] **Step 3: Umsetzen.** Den führenden Apostroph nur behalten, wenn das ganze Wort `'s`, `'t`, `'n`, `'k`, `'m` oder `'r` ist (ohne Beachtung der Groß-/Kleinschreibung).
- [ ] **Step 4:** Gleicher Befehl – Expected: PASS
- [ ] **Step 5: Commit** – `feat: split sentences into words`

---

### Task 3: Antworten bewerten

**Files:** Create `backend/AnswerChecker.cs`, `backend.tests/AnswerCheckerTests.cs`

**Interfaces:**
- Consumes: `WordSplitter`
- Produces:
  - `enum DiffKind { Equal, Typo, Wrong, Missing, Extra }`
  - `record DiffPart(DiffKind Kind, string? Expected, string? Given)`
  - `record CheckResult(bool Correct, int VariantIndex, IReadOnlyList<DiffPart> Diff)`
  - `static CheckResult AnswerChecker.Check(string answer, IReadOnlyList<string[]> variants, IReadOnlySet<string> knownWords)`; `knownWords` enthält `Key`-Formen
  - `static bool AnswerChecker.IsTypo(string expected, string given, IReadOnlySet<string> knownWords)`

- [ ] **Step 1: Tests schreiben**

```csharp
static readonly HashSet<string> Known = ["kopen", "lopen", "een", "de", "het"];

[Theory]
[InlineData("restaurant", "restuarant", true)]   // vertauscht
[InlineData("verhaal", "verhal", true)]          // Buchstabe fehlt
[InlineData("één", "een", true)]                 // Akzent, auch in kurzen Wörtern
[InlineData("raam", "ram", false)]               // zu kurz
[InlineData("wordt", "word", false)]
[InlineData("werkt", "werk", false)]
[InlineData("werkten", "werken", false)]
[InlineData("pakten", "pakken", false)]
[InlineData("antwoordden", "antwoorden", false)]
[InlineData("antwoordde", "antwoorde", false)]
[InlineData("lopen", "kopen", false)]            // bekanntes anderes Wort
[InlineData("restaurant", "restuarnat", false)]  // zwei Fehler
public void Tippfehler(string expected, string given, bool typo) =>
    Assert.Equal(typo, AnswerChecker.IsTypo(expected, given, Known));

[Fact]
public void Gross_klein_und_Satzzeichen_sind_egal() =>
    Assert.True(Check("ik wil een tafel", "Ik wil een tafel.").Correct);

[Fact]
public void Falscher_Artikel_ist_falsch()
{
    var result = Check("bij de raam", "bij het raam");
    Assert.False(result.Correct);
    Assert.Equal(new DiffPart(DiffKind.Wrong, "het", "de"), result.Diff[1]);
}

[Fact]
public void Fehlendes_und_ueberzaehliges_Wort()
{
    Assert.Contains(new DiffPart(DiffKind.Missing, "graag", null), Check("ik wil", "ik wil graag").Diff);
    Assert.Contains(new DiffPart(DiffKind.Extra, null, "graag"), Check("ik wil graag", "ik wil").Diff);
}

[Fact]
public void Nimmt_die_naechstliegende_Variante() =>
    Assert.Equal(1, Check("ik zou een tafel willen", "ik wil graag een tafel", "ik zou een tafel willen").VariantIndex);

[Fact]
public void Gleichstand_nimmt_die_fruehere_Variante() =>
    Assert.Equal(0, Check("ik wil thee", "ik wil koffie", "ik wil water").VariantIndex);

static CheckResult Check(string answer, params string[] variants) =>
    AnswerChecker.Check(answer, variants.Select(WordSplitter.Split).ToList(), Known);
```

- [ ] **Step 2:** Run `./dev dotnet test backend.tests --filter AnswerCheckerTests` – Expected: FAIL
- [ ] **Step 3: Umsetzen**

`IsTypo`, in dieser Reihenfolge:
1. `Fold` gleich → `true`. Danach nur noch mit den `Fold`-Formen rechnen.
2. Erwartetes Wort kürzer als 5, letzte zwei Zeichen verschieden oder `Key(given)` in `knownWords` → `false`.
3. Gemeinsamen Anfang, dann vom Rest das gemeinsame Ende abschneiden. Die Mittelstücke müssen die Längen (0,1), (1,0) oder (1,1) haben oder zwei vertauschte Zeichen sein, sonst `false`.
4. Endet eines der Wörter auf `e` oder `en` und enthält ein Mittelstück `t` oder `d` → `false`, sonst `true`.

`Check`: Editierabstand über Wörter mit Kosten 0 (gleicher `Key`), 1 (Tippfehler) und 1000 (falsch, fehlend, überzählig). Beim Zurückverfolgen Ersetzen vor Fehlen vor Überzählig. Die kleinste Summe gewinnt, bei Gleichstand der kleinere Index. Richtig ist eine Summe unter 1000.

- [ ] **Step 4:** Gleicher Befehl – Expected: PASS
- [ ] **Step 5: Commit** – `feat: check answers word by word`

---

### Task 4: Lernlogik und heutiger Tag

**Files:** Create `backend/LearningSchedule.cs`, `backend/LocalCalendar.cs`, `backend.tests/LearningScheduleTests.cs`; Modify `backend/Program.cs`, `backend/appsettings.json` (`"TimeZone": "Europe/Berlin"`)

**Interfaces:**
- Produces:
  - `enum Outcome { Correct, CorrectWithTiles, Wrong }`
  - `record ProgressState(int Stage, DateOnly DueOn)`
  - `static ProgressState LearningSchedule.Next(ProgressState? before, Outcome outcome, DateOnly today)`
  - `class LocalCalendar(TimeProvider time, TimeZoneInfo zone)` mit `DateOnly Today` und `DateOnly DateOf(DateTimeOffset moment)`, als Singleton registriert

- [ ] **Step 1: Tests schreiben.** `today` = 2027-01-10; `stage` 0 heißt neu, `dueIn` ist die Fälligkeit relativ zu heute.

```csharp
[Theory]
[InlineData(0, 0, Outcome.Correct, 2, 3)]
[InlineData(0, 0, Outcome.CorrectWithTiles, 1, 1)]
[InlineData(0, 0, Outcome.Wrong, 1, 1)]
[InlineData(2, 0, Outcome.Correct, 3, 7)]
[InlineData(3, -5, Outcome.Correct, 4, 14)]
[InlineData(4, 0, Outcome.Correct, 5, 30)]
[InlineData(5, 0, Outcome.Correct, 5, 30)]
[InlineData(3, 0, Outcome.CorrectWithTiles, 3, 7)]
[InlineData(4, 0, Outcome.Wrong, 1, 1)]
[InlineData(3, 2, Outcome.Correct, 3, 2)]            // Auffüllsatz: unverändert
[InlineData(3, 2, Outcome.CorrectWithTiles, 3, 2)]
[InlineData(3, 2, Outcome.Wrong, 1, 1)]
public void Naechste_Stufe(int stage, int dueIn, Outcome outcome, int newStage, int newDueIn)
{
    var before = stage == 0 ? null : new ProgressState(stage, Today.AddDays(dueIn));
    Assert.Equal(new ProgressState(newStage, Today.AddDays(newDueIn)),
        LearningSchedule.Next(before, outcome, Today));
}

[Fact]
public void Heute_ist_der_deutsche_Kalendertag()
{
    var time = new FakeTimeProvider(DateTimeOffset.Parse("2027-01-10T23:30:00Z"));
    var calendar = new LocalCalendar(time, TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));
    Assert.Equal(new DateOnly(2027, 1, 11), calendar.Today);
}
```

- [ ] **Step 2:** Run `./dev dotnet test backend.tests --filter LearningScheduleTests` – Expected: FAIL
- [ ] **Step 3: Umsetzen** nach den Signaturen oben.
- [ ] **Step 4:** Gleicher Befehl – Expected: PASS
- [ ] **Step 5: Commit** – `feat: add repetition schedule`

---

### Task 5: Datenmodell

**Files:** Create `backend/Entities.cs`, `backend.tests/ModelTests.cs`, Migration `SentenceTraining`; Modify `backend/LingoDbContext.cs`, `backend/Program.cs`; Delete `backend/Vocabulary.cs`, `backend/Lingo.Api.http`

**Interfaces:**
- Produces (Namespace `Lingo.Api`, Navigationen `Lesson.Sentences`, `Sentence.Lesson`, `Sentence.Variants`, `Sentence.Progress` (Liste), `Sentence.Attempts`):
  - `Lesson`: `int Id`, `string Title`, `string TitleKey` (getrimmt, Kleinbuchstaben, eindeutig), `string Language`
  - `Sentence`: `int Id`, `int LessonId`, `int Position`, `string Source`; eindeutig (`LessonId`, `Source`)
  - `Variant`: `int Id`, `int SentenceId`, `int Position`, `string Text`, `string[] Words`, `VariantOrigin Origin` (`Import`, `Own`)
  - `Progress`: Schlüssel (`SentenceId`, `string Direction`), `int Stage`, `DateOnly DueOn`
  - `Attempt`: `Guid Id` (vom Client), `int SentenceId`, `string Direction`, `string? Answer`, `bool Correct`, `bool UsedTiles`, `bool IsRepeat`, `DateTimeOffset CreatedAt`, `int? StageBefore`, `DateOnly? DueBefore`, `int? AcceptedVariantId`
  - `DbSet`s: `Lessons`, `Sentences`, `Variants`, `Progress`, `Attempts`

- [ ] **Step 1: Test schreiben** – `Loeschen_einer_Lektion_entfernt_alles`: Lektion mit Satz, Variante, Progress und Attempt speichern, Lektion per `ExecuteDeleteAsync` löschen, danach sind alle fünf Tabellen leer (`Assert.Equal(0, await db.X.CountAsync())`).
- [ ] **Step 2:** Run `./dev dotnet test backend.tests --filter ModelTests` – Expected: FAIL
- [ ] **Step 3: Umsetzen.** Alles löscht kaskadierend; `AcceptedVariantId` ist eine einfache Spalte ohne Fremdschlüssel. Vokabel-Code entfernen, dann `./dev dotnet ef migrations add SentenceTraining --project backend`. Die Migration muss `DropTable("Vocabulary")` enthalten; die alte Migration bleibt.
- [ ] **Step 4:** Run `./dev dotnet test backend.tests` – Expected: PASS
- [ ] **Step 5: Commit** – `feat: replace vocabulary with lesson model`

---

### Task 6: Import und Verwaltung

**Files:** Create `backend/LessonImport.cs`, `backend/LessonEndpoints.cs`, `backend.tests/LessonImportTests.cs`, `backend.tests/LessonEndpointTests.cs`; Modify `backend/Program.cs`

**Interfaces:**
- Consumes: `WordSplitter`, `LocalCalendar`, Entities
- Produces:
  - `record ParsedSentence(string Source, List<string> Variants)`, `record ParsedLesson(string Title, List<ParsedSentence> Sentences)`
  - `static (ParsedLesson? Lesson, List<string> Errors, List<string> Warnings) LessonImport.Parse(string json)`
  - `record ImportRequest(string Json)`, `record ImportReport(string? Title, bool IsNew, int SentenceCount, int NewSentences, int NewVariants, List<string> Errors, List<string> Warnings)`; `SentenceCount` zählt die Sätze im JSON, `NewVariants` nur neue Varianten bestehender Sätze
  - `POST /api/lessons/preview` → 200 `ImportReport`, auch bei Fehlern; speichert nichts
  - `POST /api/lessons/import` → 200 oder 400, jeweils `ImportReport`
  - `GET /api/lessons` → `[{ id, title, sentenceCount, dueCount, newCount }]`, nach Titel sortiert
  - `GET /api/lessons/{id}/sentences` → `[{ id, source, variants: string[] }]` nach Position
  - `DELETE /api/lessons/{id}`, `DELETE /api/sentences/{id}` → 204 oder 404
  - Testhilfe in `ApiTest`: `Task<int> ImportLesson(string title, params (string De, string[] Nl)[] sentences)` gibt die Lektions-ID zurück

- [ ] **Step 1: Tests für `Parse` schreiben**

```csharp
[Theory]
[InlineData("kein json", "Das ist kein gültiges JSON.")]
[InlineData("[]", "Erwartet wird ein Objekt mit \"title\" und \"sentences\".")]
[InlineData("""{"sentences":[{"de":"a","nl":["b"]}]}""", "Der Titel fehlt.")]
[InlineData("""{"title":"T","sentences":[]}""", "Die Lektion enthält keine Sätze.")]
[InlineData("""{"title":"T","sentences":[{"de":" ","nl":["b"]}]}""", "Satz 1: Der deutsche Text fehlt.")]
[InlineData("""{"title":"T","sentences":[{"de":"a","nl":["b"]},{"de":"c","nl":"d"}]}""", "Satz 2: \"nl\" muss eine Liste mit mindestens einer Übersetzung sein.")]
[InlineData("""{"title":"T","sentences":[{"de":"a","nl":["?"]}]}""", "Satz 1: Eine Übersetzung ist leer.")]
[InlineData("""{"title":"T","sentences":[null]}""", "Satz 1: Erwartet wird ein Objekt mit \"de\" und \"nl\".")]
public void Meldet_Fehler(string json, string error) =>
    Assert.Contains(error, LessonImport.Parse(json).Errors);
```

Dazu:
- `Zu_lange_Texte`: 201 Zeichen Titel → `Der Titel ist länger als 200 Zeichen.`; 501 Zeichen → `Satz 1: Ein Text ist länger als 500 Zeichen.`
- `Entfernt_Codeblock_und_ignoriert_Felder`: JSON in ` ```json … ``` ` mit Zusatzfeld `level` → keine Fehler.
- `Fuehrt_doppelte_Saetze_zusammen`: zweimal `de: "a"` mit `["b"]` und `["B.", "c"]` → ein Satz mit `["b", "c"]`, Hinweis `„a“ kommt mehrfach vor, die Übersetzungen wurden zusammengeführt.` Varianten sind gleich, wenn ihre `Key`-Folgen gleich sind.

- [ ] **Step 2: Tests für die Endpunkte schreiben**
  - `Vorschau_speichert_nichts`: danach ist `GET /api/lessons` leer.
  - `Import_legt_Saetze_mit_Woertern_an`: `Variant.Words` ist `["Ik","wil","thee"]`, Position 0 ist die erste Übersetzung.
  - `Erneuter_Import_ergaenzt`: Titel `im restaurant` statt `Im Restaurant`, ein alter Satz mit neuer Variante an erster Stelle, ein neuer Satz → `IsNew` false, `NewSentences` 1, `NewVariants` 1; die Hauptlösung ist unverändert, ein vorher gesetzter `Progress` ebenfalls, ein im JSON fehlender Satz ist noch da.
  - `Import_mit_Fehlern_speichert_nichts`: Status 400, Liste leer.
  - `Hinweis_bei_wenig_Saetzen`: `Die Lektion hat weniger als 15 Sätze, Einheiten werden kürzer.` Es zählt der Bestand nach dem Import.
  - `Liste_zaehlt_faellige_und_neue`: drei Sätze (neu, heute fällig, morgen fällig) → `sentenceCount` 3, `dueCount` 1, `newCount` 1.
  - `Loescht_Lektion_und_Satz`: je 204, danach 404.
- [ ] **Step 3:** Run `./dev dotnet test backend.tests --filter Lesson` – Expected: FAIL
- [ ] **Step 4: Umsetzen.** Mit `JsonDocument` lesen und jeden Typ prüfen. Vorschau und Import teilen sich dieselbe Methode zum Zusammenführen; die Vorschau ruft nur kein `SaveChangesAsync` auf.
- [ ] **Step 5:** Gleicher Befehl – Expected: PASS
- [ ] **Step 6: Commit** – `feat: import and manage lessons`

---

### Task 7: Einheit und Kacheln

**Files:** Create `backend/UnitComposer.cs`, `backend/PracticeEndpoints.cs`, `backend.tests/UnitComposerTests.cs`, `backend.tests/PracticeEndpointTests.cs`; Modify `backend/Program.cs`

**Interfaces:**
- Consumes: Entities, `LocalCalendar`, `ApiTest.ImportLesson`
- Produces:
  - `record Candidate(int SentenceId, int Order, DateOnly? DueOn)`
  - `static List<int> UnitComposer.Compose(IEnumerable<Candidate> candidates, DateOnly today, bool shuffleNew, Random random)`; `const int UnitComposer.Size = 15`
  - `static string[] UnitComposer.Tiles(Sentence sentence, IEnumerable<Sentence> lessonSentences, Random random)`
  - `GET /api/units?lessonId=1` → `{ title: string | null, sentences: [{ id, source }] }`; ohne `lessonId` aus allen Lektionen mit `title` null; unbekannte Lektion → 404
  - `GET /api/sentences/{id}/tiles` → `string[]` oder 404

- [ ] **Step 1: Tests schreiben** (Ergebnisse von `Compose` als Menge vergleichen, da gemischt)
  - `Faellige_vor_neuen_vor_Auffuellsaetzen`: 5 fällig, 5 neu, 10 später fällig → alle fälligen, alle neuen und die 5 mit der nächsten Fälligkeit.
  - `Aelteste_Faellige_zuerst`: 20 fällige → die 15 am längsten überfälligen.
  - `Neue_in_Importreihenfolge`: 20 neue, `shuffleNew: false` → `Order` 0–14.
  - `Zufaellige_neue`: 20 neue, `shuffleNew: true`, `new Random(1)` → 15 verschiedene, nicht genau `Order` 0–14.
  - `Kleiner_Vorrat`: 3 Kandidaten → 3.
  - `Kacheln`: Satz `De man en de vrouw.` mit Zweitvariante `De heer en de vrouw.`, dazu ein Satz `Een heer ziet veel kleine rode vogels.` → 9 Kacheln; `de` kommt zweimal vor, `De` und `heer` gar nicht.
  - `Wenig_falsche_Kacheln`: einziger Satz der Lektion → nur seine eigenen Wörter.
  - Endpunkte: Einheit einer Lektion enthält nur deren Sätze und ihren Titel; ohne `lessonId` Sätze aus zwei Lektionen; ohne Lektionen leere Liste; unbekannte ID → 404.
- [ ] **Step 2:** Run `./dev dotnet test backend.tests --filter "UnitComposer|Practice"` – Expected: FAIL
- [ ] **Step 3: Umsetzen.** Falsche Kacheln: Wörter der Hauptlösungen anderer Sätze der Lektion, nach `Key` eindeutig, ohne Wörter aus einer Variante des Satzes, höchstens 4. Das jeweils erste Wort eines Satzes wird kleingeschrieben.
- [ ] **Step 4:** Gleicher Befehl – Expected: PASS
- [ ] **Step 5: Commit** – `feat: compose practice units and tiles`

---

### Task 8: Versuche

**Files:** Modify `backend/PracticeEndpoints.cs`; Create `backend.tests/AttemptTests.cs`

**Interfaces:**
- Consumes: `AnswerChecker.Check`, `LearningSchedule.Next`, `LocalCalendar`
- Produces:
  - `record AttemptRequest(Guid Id, int SentenceId, string? Answer, bool UsedTiles, bool IsRepeat)`; `Answer: null` heißt „Weiß ich nicht“
  - `POST /api/attempts` → `{ correct, solution, diff: [{ kind, expected, given }] }`; `solution` ist der Text der nächstliegenden Variante. 400, wenn die Antwort kein Wort enthält oder über 500 Zeichen lang ist; 404 bei unbekanntem Satz.
  - `POST /api/attempts/{id}/accept` und `DELETE /api/attempts/{id}/accept` → 204; 404 bei unbekanntem Versuch; Anerkennen ohne Antworttext → 400

- [ ] **Step 1: Tests schreiben** (Satz mit Hauptlösung `Ik wil thee.`, heute 2027-01-10)
  - `Richtig_setzt_Stufe_2`: fällig 2027-01-13.
  - `Mit_Kacheln_setzt_Stufe_1`: fällig 2027-01-11.
  - `Weiss_ich_nicht`: `correct` false, `solution` `Ik wil thee.`, `diff` leer, Stufe 1.
  - `Wiederholung_aendert_Lernstand_nicht`: erst falsch, dann richtig mit `isRepeat` → Stufe 1, fällig 2027-01-11, zwei `Attempts`.
  - `Gleiche_Id_zaehlt_nur_einmal`: denselben Request zweimal bei fälliger Stufe 2 → gleiche Antwort, ein `Attempt`, Stufe 3.
  - `Anerkennen_wertet_vom_Vorher_Stand`: fällige Stufe 3, falsche Antwort `Ik zou thee willen`, anerkennen → Stufe 4, fällig 2027-01-24, neue Variante mit Herkunft `Own`; ein neuer Versuch mit derselben Antwort ist richtig.
  - `Anerkennen_mit_Kacheln`: neuer Satz → Stufe 1.
  - `Doppeltes_Anerkennen`: eine Variante.
  - `Rueckgaengig_stellt_alles_wieder_her`: Variante weg, Stufe 1, fällig 2027-01-11, `Attempt.Correct` false.
  - `Anerkennen_einer_Wiederholung`: Variante gespeichert, Lernstand unverändert.
  - `Leere_Antwort`: `" ?! "` → 400.
- [ ] **Step 2:** Run `./dev dotnet test backend.tests --filter AttemptTests` – Expected: FAIL
- [ ] **Step 3: Umsetzen.** `knownWords` sind die `Key`-Formen aller Varianten aller Lektionen. Anerkennen und Rückgängig rechnen mit `StageBefore`/`DueBefore` und dem Kalendertag von `CreatedAt`. Jeder Endpunkt speichert mit genau einem `SaveChangesAsync`. Ist die `Id` schon vorhanden, wird nur neu bewertet und nichts gespeichert.
- [ ] **Step 4:** Run `./dev dotnet test backend.tests` – Expected: alle PASS
- [ ] **Step 5: Commit** – `feat: record attempts and update progress`

---

### Task 9: Startseite

**Files:** Create `frontend/src/app/lessons.service.ts`, `start-page.{ts,html,scss,spec.ts}`; Modify `app.routes.ts`, `app.html`, `app.ts`, `frontend/src/index.html`, `frontend/src/styles.scss`; Delete `vocabulary-page.*`, `vocabulary.service.ts`

**Interfaces:**
- Consumes: Endpunkte aus Task 6
- Produces:
  - `interface Lesson { id: number; title: string; sentenceCount: number; dueCount: number; newCount: number }`
  - `interface LessonSentence { id: number; source: string; variants: string[] }`
  - `interface ImportReport { title: string | null; isNew: boolean; sentenceCount: number; newSentences: number; newVariants: number; errors: string[]; warnings: string[] }`
  - `LessonsService`: `list()`, `sentences(lessonId)`, `preview(json)`, `import(json)`, `removeLesson(id)`, `removeSentence(id)`, jeweils `Observable`
  - `StartPage` auf Route `''`

- [ ] **Step 1: Tests schreiben**
  - `zeigt Lektionen mit Zahlen`: Text enthält `Im Restaurant`, `40 Sätze`, `12 fällig`, `5 neu`; Links auf `/ueben/1` und `/ueben` (Text `Zufällige Einheit`).
  - `verweist ohne Lektionen auf die Verwaltung`: Text `Noch keine Lektionen vorhanden.`, Link auf `/verwaltung`, kein Link auf `/ueben`.
- [ ] **Step 2:** Run `./dev npm ci && ./dev npm test -- --watch=false` – Expected: FAIL
- [ ] **Step 3: Umsetzen.** Die Toolbar verlinkt `Lingo` auf `/` und `Verwaltung` auf `/verwaltung`. Alle Google-Links aus `index.html` entfernen, in `mat.theme` `typography: (plain-family: 'system-ui, sans-serif', brand-family: 'system-ui, sans-serif')` setzen und keine `mat-icon` verwenden. Ladefehler als Snackbar wie bisher.
- [ ] **Step 4:** Run `./dev npm test -- --watch=false && ./dev npm run build` – Expected: PASS, Build ohne Fehler
- [ ] **Step 5: Commit** – `feat: add lesson overview`

---

### Task 10: Verwaltung

**Files:** Create `frontend/src/app/admin-page.{ts,html,scss,spec.ts}`, `lesson-prompt.ts`; Modify `app.routes.ts`

**Interfaces:**
- Consumes: `LessonsService`
- Produces: `AdminPage` auf Route `verwaltung`; `const LESSON_PROMPT: string`

- [ ] **Step 1: Prompt anlegen** (`lesson-prompt.ts`, wörtlich)

```text
Erstelle eine Lektion zum Übersetzen vom Deutschen ins Niederländische.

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
```

- [ ] **Step 2: Tests schreiben**
  - `importiert erst nach erfolgreicher Prüfung`: `Importieren` ist gesperrt; nach einer Prüfung ohne Fehler frei; eine Änderung am Textfeld sperrt wieder.
  - `zeigt Fehler und Hinweise der Prüfung`: beide Texte sichtbar, bei Fehlern bleibt `Importieren` gesperrt.
  - `zeigt bei bestehender Lektion, was neu ist`: Text `3 neue Sätze, 2 neue Varianten`.
  - `leert das Feld nach dem Import und lädt die Liste neu`.
  - `behält das JSON, wenn der Import scheitert`.
  - `löscht einen Satz erst nach Bestätigung`: Lektion aufklappen, Varianten sichtbar, `confirm` liefert erst false (kein Request), dann true (`DELETE /api/sentences/7`, Satz verschwindet, Liste wird neu geladen).
  - `löscht eine Lektion erst nach Bestätigung`.
  - `kopiert den Prompt`: `Clipboard.copy` aus `@angular/cdk/clipboard` wird mit `LESSON_PROMPT` aufgerufen, Snackbar `Prompt kopiert`.
- [ ] **Step 3:** Run `./dev npm test -- --watch=false` – Expected: FAIL
- [ ] **Step 4: Umsetzen.** Aufbau wie in der Spec-Skizze, Sätze in `mat-expansion-panel`, erst beim Aufklappen geladen. Rückfragen mit `window.confirm`: `„<Titel>“ mit allen Sätzen und dem Lernstand löschen?` und `Diesen Satz mit seinem Lernstand löschen?`
- [ ] **Step 5:** Gleicher Befehl – Expected: PASS
- [ ] **Step 6: Commit** – `feat: add lesson administration`

---

### Task 11: Üben

**Files:** Create `frontend/src/app/practice.service.ts`, `practice-session.{ts,spec.ts}`, `practice-page.{ts,html,scss,spec.ts}`; Modify `app.routes.ts`

**Interfaces:**
- Consumes: Endpunkte aus Tasks 7 und 8
- Produces:
  - `interface UnitSentence { id: number; source: string }`, `interface Unit { title: string | null; sentences: UnitSentence[] }`
  - `interface DiffPart { kind: 'equal' | 'typo' | 'wrong' | 'missing' | 'extra'; expected: string | null; given: string | null }`
  - `interface AttemptResult { correct: boolean; solution: string; diff: DiffPart[] }`
  - `interface AttemptRequest { id: string; sentenceId: number; answer: string | null; usedTiles: boolean; isRepeat: boolean }`
  - `PracticeService`: `unit(lessonId?: number)`, `tiles(sentenceId)`, `attempt(request)`, `accept(attemptId)`, `undoAccept(attemptId)`
  - `class PracticeSession` (Zustand in Signals): `constructor(sentences: UnitSentence[])`, `current(): UnitSentence | undefined`, `isRepeat(): boolean`, `position(): number` (ab 1), `total: number`, `repeatsLeft(): number` (mit dem aktuellen), `record(correct: boolean): void`, `next(): void`, `firstTryCorrect(): number`, `wrong(): UnitSentence[]`. `record` darf vor `next` erneut aufgerufen werden und überschreibt dann das Ergebnis.
  - `PracticePage` auf `ueben` und `ueben/:lessonId`

- [ ] **Step 1: Tests für `PracticeSession` schreiben**

```ts
const a = { id: 1, source: 'a' };
const b = { id: 2, source: 'b' };

it('wiederholt falsche Sätze, bis sie richtig sind', () => {
  const session = new PracticeSession([a, b]);
  session.record(false);
  session.next();
  session.record(true);
  session.next();
  expect(session.current()).toBe(a);
  expect(session.isRepeat()).toBe(true);
  expect(session.repeatsLeft()).toBe(1);
  session.record(false);
  session.next();
  expect(session.current()).toBe(a);
  session.record(true);
  session.next();
  expect(session.current()).toBeUndefined();
  expect(session.firstTryCorrect()).toBe(1);
  expect(session.wrong()).toEqual([a]);
});

it('übernimmt ein nachträglich anerkanntes Ergebnis', () => {
  const session = new PracticeSession([a]);
  session.record(false);
  session.record(true);
  session.next();
  expect(session.current()).toBeUndefined();
  expect(session.firstTryCorrect()).toBe(1);
  expect(session.wrong()).toEqual([]);
});
```

- [ ] **Step 2: Tests für die Seite schreiben**
  - `prüft mit Enter und zeigt Abweichung und Lösung`: Text enthält `„de“ → „het“` und die Lösung; der Request hat `usedTiles: false`.
  - `zeigt verziehene Tippfehler bei richtiger Antwort`: Text `Richtig` und `Tippfehler: „restuarant“ → „restaurant“`.
  - `sperrt Prüfen ohne Wort`: gesperrt bei leerem Feld und bei `?!`.
  - `schickt nicht doppelt ab`: zweimal Enter, solange der Request offen ist → ein Request.
  - `überspringt das Ergebnis bei gehaltenem Enter nicht`: `keydown` mit `key: 'Enter', repeat: true` auf `Weiter` → `defaultPrevented`, Satz unverändert.
  - `behält die Antwort bei einem Fehler`: Request schlägt fehl → Text bleibt, der nächste Versuch nutzt dieselbe `id`.
  - `baut die Antwort aus Kacheln`: `de` zweimal vorhanden, beide einzeln antippbar, erneutes Antippen entfernt genau diese; Request mit `usedTiles: true`.
  - `Weiß ich nicht`: Request mit `answer: null`, danach kein Knopf `Meine Antwort war auch richtig`.
  - `anerkennen und rückgängig`: `accept`, dann Knopf `Rückgängig`, dann `undoAccept`; `Weiter` ist gesperrt, solange einer der Requests läuft.
  - `Zusammenfassung`: `1 von 2 im ersten Versuch richtig` und die Liste der falschen Sätze.
  - `leere Einheit`: Text `Hier gibt es noch keine Sätze.` mit Link auf `/verwaltung`.
- [ ] **Step 3:** Run `./dev npm test -- --watch=false` – Expected: FAIL
- [ ] **Step 4: Umsetzen**
  - Aufbau wie in der Spec-Skizze. Titel bei `title: null`: `Zufällige Einheit`. Zähler `4 / 15`, bei Wiederholungen `Wiederholung, noch 3`.
  - Pro gezeigtem Satz einmal `crypto.randomUUID()` als Versuchs-ID; ein neuer Satz oder eine Wiederholung bekommt eine neue und startet wieder mit dem Textfeld.
  - Nach dem Ergebnis bekommt `Weiter` den Fokus, beim nächsten Satz das Textfeld.
  - Textfeld mit `lang="nl"`, `autocomplete="off"`, `autocapitalize="off"`, `spellcheck="false"`, `maxlength="500"`.
  - Abweichungen: `wrong` → `„de“ → „het“`, `missing` → `fehlt: „graag“`, `extra` → `zu viel: „graag“`. Farbe nie als einziges Merkmal.
  - Am Ende die Knöpfe `Noch eine Einheit` und `Zur Übersicht`.
- [ ] **Step 5:** Run `./dev npm test -- --watch=false && ./dev npm run build` – Expected: PASS
- [ ] **Step 6: Commit** – `feat: add practice page`

---

### Task 12: Gesamtprobe und README

**Files:** Modify `README.md`

- [ ] **Step 1: README anpassen:** Kurzbeschreibung, API-Beispiel `/api/lessons` statt `/api/vocabulary`, Abschnitt „Lektion anlegen“ (Prompt kopieren, Claude, einfügen, prüfen, importieren), Tests und Migrationen über `./dev`.
- [ ] **Step 2: App starten.** Run: `docker compose up --build -d --wait` – Expected: alle Dienste `healthy` oder laufend. Eine vorhandene Datenbank wird dabei migriert; das Volume nicht löschen.
- [ ] **Step 3: Im Laufzeit-Image prüfen.** Über `http://localhost:8080/api` eine Lektion `Probe` mit dem Satz `Ich habe nur ein Buch.` → `Ik heb maar één boek.` importieren und die Antwort `ik heb maar een boek` senden. Expected: `correct: true`, ein `diff`-Eintrag mit `typo`. Das belegt ICU und Zeitzone im Alpine-Image.
- [ ] **Step 4: Aufräumen.** Lektion `Probe` über die API löschen.
- [ ] **Step 5: Alle Tests.** Run: `./dev dotnet test backend.tests && ./dev npm test -- --watch=false` – Expected: alle PASS
- [ ] **Step 6: Commit** – `docs: describe sentence training`
