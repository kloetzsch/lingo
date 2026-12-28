# OpenAPI-Vertrag Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Das Backend erzeugt beim Bauen eine vollständige OpenAPI. Aus ihr entsteht der Frontend-Client, und eine CI prüft die ganze Kette.

**Architecture:** `dotnet build` schreibt `openapi.json`. Der Docker-Build des Frontends holt sie aus dem Backend-Image, lokal gilt die eingecheckte Kopie. Typisierte Ergebnisse binden die Endpunkte an den Vertrag, Playwright prüft die fertigen Container.

**Tech Stack:** ASP.NET Core 10 OpenAPI, Swagger UI, xUnit; Angular 22, ng-openapi-gen, Vitest; Playwright; GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-28-openapi-vertrag-design.md`

## Global Constraints

- Oberfläche, Fehlermeldungen, Beschreibungen in der OpenAPI und Codekommentare auf Deutsch, Bezeichner auf Englisch.
- Pfade und Antwortinhalte bleiben gleich. Keine Migration.
- Neue Pakete, genau diese Versionen: `Microsoft.Extensions.ApiDescription.Server` 10.0.16, `Swashbuckle.AspNetCore.SwaggerUI` 10.3.1, `ng-openapi-gen` 1.1.1, `@playwright/test` 1.66.1.
- Adressen: `/api/openapi.json` und `/api/docs`, in jeder Umgebung.
- Generierter Client-Code wird nicht eingecheckt.
- Installiert sein muss nur Docker. Alle Befehle laufen über `./dev` im Projektordner, auch in der CI.
- Gearbeitet wird auf dem Branch `openapi-vertrag`. Commits enden mit der Zeile `Co-Authored-By`, die die Sitzung vorgibt. Kein Push ohne Auftrag.

## Review Focus

1. Swagger-Oberfläche hinter nginx auf Port 8080: nginx reicht den Port nicht weiter, ein `servers`-Eintrag würde „Try it out“ auf Port 80 schicken. Der Vertrag enthält deshalb keine `servers` (Task 1).
2. Neuer Endpunkt ohne Beschreibung oder mit `IResult`: Der Test aller Operationen schlägt fehl (Task 1).
3. Veralteter Client: Nach einem umbenannten Feld scheitert der Frontend-Build, statt alten Code zu verwenden (Task 2).
4. `./dev e2e`, während die App läuft oder nach einem Abbruch: kein Portkonflikt, echte Lerndaten bleiben, das Testprojekt wird abgeräumt (Task 3).
5. Fehler 4xx/5xx, die die Oberfläche verschluckt: Der Gesamttest schlägt bei jeder unerwarteten API-Antwort fehl (Task 3).

## Dateien

| Datei | Aufgabe |
|---|---|
| `backend/OpenApi.cs` | neu: Dokument, Adressen, Swagger-Oberfläche, Erkennung der Build-Erzeugung |
| `backend/*Endpoints.cs`, `backend/Program.cs`, `backend/Lingo.Api.csproj` | typisierte Ergebnisse, Metadaten, Erzeugung im Build |
| `backend.tests/OpenApiTests.cs` | neu: Vertrag ist vollständig |
| `openapi.json` | neu: eingecheckte Kopie |
| `frontend/ng-openapi-gen.json` | neu: Generator-Einstellungen |
| `frontend/src/app/{lessons,practice}.service.ts` | entfallen |
| `compose.yaml`, beide `Dockerfile` | Übergabe der OpenAPI |
| `e2e/`, `compose.e2e.yaml` | neu: Gesamttest |
| `dev`, `.github/workflows/ci.yml`, `README.md` | Befehle, CI, Architekturmuster |

---

### Task 1: Backend erzeugt den Vertrag

**Files:**
- Create: `backend/OpenApi.cs`, `backend.tests/OpenApiTests.cs`, `openapi.json` (erzeugt)
- Modify: `backend/Program.cs`, `backend/LessonEndpoints.cs`, `backend/PracticeEndpoints.cs`, `backend/AttemptEndpoints.cs`, `backend/Lingo.Api.csproj`, `backend/Dockerfile`, `dev`

**Interfaces:**
- Produces: `openapi.json` in `backend/obj/openapi/` nach jedem Build, im Backend-Image unter `/app/openapi.json`, als Kopie im Wurzelverzeichnis
- Produces: `./dev openapi` baut das Backend und aktualisiert die Kopie
- Produces: diese Operationen, Tags und Antworten:

| Tag | operationId | Aufruf | Antworten |
|---|---|---|---|
| Lessons | `listLessons` | GET `/api/lessons` | 200 `LessonSummary[]` |
| Lessons | `getLessonSentences` | GET `/api/lessons/{id}/sentences` | 200 `LessonSentence[]`, 404 |
| Lessons | `previewImport` | POST `/api/lessons/preview` | 200 `ImportReport` |
| Lessons | `importLesson` | POST `/api/lessons/import` | 200 `ImportReport`, 400 `ImportReport` |
| Lessons | `deleteLesson` | DELETE `/api/lessons/{id}` | 204, 404 |
| Lessons | `deleteSentence` | DELETE `/api/sentences/{id}` | 204, 404 |
| Practice | `getUnit` | GET `/api/units?lessonId=` | 200 `Unit`, 404 |
| Practice | `getTiles` | GET `/api/sentences/{id}/tiles` | 200 `string[]`, 404 |
| Practice | `submitAttempt` | POST `/api/attempts` | 200 `AttemptResult`, 400, 404, 409 |
| Practice | `acceptAttempt` | POST `/api/attempts/{id}/accept` | 204, 400, 404 |
| Practice | `undoAcceptAttempt` | DELETE `/api/attempts/{id}/accept` | 204, 404 |

- [ ] **Step 1: Tests schreiben** in `OpenApiTests : ApiTest`. Das Dokument kommt von `Client.GetStringAsync("/api/openapi.json")` als `JsonNode`:

```csharp
[Fact] Vertrag_nennt_alle_Operationen_und_Antworten
// Menge aus "operationId: sortierte Statuscodes", genau wie in der Tabelle, z. B.
// "submitAttempt: 200 400 404 409"; keine weiteren Operationen.

[Fact] Vertrag_nennt_keine_Server
Assert.Null(document["servers"]);

[Fact] Zahlen_sind_nur_Zahlen
Assert.Equal("integer", (string?)schemas["AttemptRequest"]!["properties"]!["sentenceId"]!["type"]);

[Fact] Vertrag_hat_keine_anonymen_Typen
Assert.DoesNotContain(schemas.AsObject(), schema => schema.Key.StartsWith("AnonymousType"));

[Fact] Jede_Operation_hat_eine_Beschreibung   // "summary" ist nicht leer

[Fact] Swagger_Oberflaeche_ist_erreichbar
var html = await Client.GetStringAsync("/api/docs/index.html");
Assert.Contains("swagger-ui", html);
```

- [ ] **Step 2: Fehlschlag prüfen.** `./dev dotnet test backend.tests --filter OpenApiTests` → FAIL (404 auf `/api/openapi.json`)

- [ ] **Step 3: `backend/OpenApi.cs` anlegen**, `public static class OpenApi`:
  - `static bool IsGenerating { get; }`: Einstiegs-Assembly heißt `GetDocument.Insider`
  - `static void AddContract(this IServiceCollection services)`: `AddOpenApi` mit Document-Transformer: Titel `Lingo API`, `Servers = null` (Grund als Kommentar, siehe Review Focus 1)
  - `static void MapContract(this WebApplication app)`: `MapOpenApi("/api/openapi.json")` und `UseSwaggerUI` mit `RoutePrefix = "api/docs"` und diesem Endpunkt

- [ ] **Step 4: `Program.cs`.** Beide Methoden statt `AddOpenApi` und des Development-Blocks aufrufen. Migrationen nur, wenn `!OpenApi.IsGenerating`. `NumberHandling = JsonNumberHandling.Strict` in den JSON-Optionen.

- [ ] **Step 5: Endpunkte typisieren.** `Task<IResult>` durch `Results<…>` nach der Tabelle ersetzen, dazu `WithName`, `WithTags`, `WithSummary` (ein deutscher Satz). Anonyme Typen durch Records ersetzen, Felder und Reihenfolge wie bisher:

```csharp
public record LessonSummary(int Id, string Title, int SentenceCount, int DueCount, int NewCount);
public record LessonSentence(int Id, string Source, List<string> Variants);
public record Unit(string? Title, List<UnitSentence> Sentences);
public record UnitSentence(int Id, string Source, bool IsNew);
```

- [ ] **Step 6: Tests grün.** `./dev dotnet test backend.tests` → alle PASS, auch die vorhandenen

- [ ] **Step 7: Erzeugung im Build.** In `Lingo.Api.csproj` das Paket `Microsoft.Extensions.ApiDescription.Server` (`PrivateAssets=all`) und:

```xml
<OpenApiDocumentsDirectory>$(MSBuildProjectDirectory)/obj/openapi</OpenApiDocumentsDirectory>
<OpenApiGenerateDocumentsOptions>--file-name openapi</OpenApiGenerateDocumentsOptions>
```

  Im `Dockerfile` `/src/obj/openapi/openapi.json` nach `/app/openapi.json` kopieren.

- [ ] **Step 8: `./dev openapi`.** Baut mit `dotnet build backend` im Container und kopiert danach die Datei ins Wurzelverzeichnis. Scheitert der Build, bleibt die alte Kopie stehen und der Befehl endet mit Fehler.

- [ ] **Step 9: Prüfen.** `./dev openapi` zweimal: `openapi.json` ist beim zweiten Mal unverändert. `docker compose build backend` und `docker run --rm --entrypoint cat lingo-backend /app/openapi.json | cmp - openapi.json` → keine Ausgabe

- [ ] **Step 10: Commit** `feat: generate openapi contract from backend`

---

### Task 2: Frontend verwendet nur den generierten Client

**Files:**
- Create: `frontend/ng-openapi-gen.json`
- Modify: `frontend/package.json`, `frontend/package-lock.json`, `frontend/.gitignore`, `frontend/.dockerignore`, `frontend/Dockerfile`, `compose.yaml`, `frontend/src/app/{admin-page,start-page,practice-page,practice-session}.ts` und ihre `.spec.ts`
- Delete: `frontend/src/app/lessons.service.ts`, `frontend/src/app/practice.service.ts`

**Interfaces:**
- Consumes: `openapi.json` im Wurzelverzeichnis, `/app/openapi.json` im Backend-Image
- Produces: `src/app/api/` mit `LessonsService` und `PracticeService` (Methoden heißen wie die `operationId`, liefern Observables, nehmen `{ id }`, `{ lessonId }` oder `{ body }`) und den Typen aus Task 1

- [ ] **Step 1: Generator einrichten.** `ng-openapi-gen` als devDependency. Einstellungen:

```json
{ "input": "../openapi.json", "output": "src/app/api", "services": true, "promises": false }
```

  In `package.json` `"api": "ng-openapi-gen"` und `prestart`, `prebuild`, `prewatch`, `pretest`, die `npm run api` aufrufen. `src/app/api` in `.gitignore` und `.dockerignore`.

- [ ] **Step 2: Tests umstellen.** Die Specs importieren Typen aus `./api/models`. Erwartete URLs, Inhalte und Zusicherungen bleiben unverändert: Sie belegen, dass sich nichts am Verhalten ändert.

- [ ] **Step 3: Seiten umstellen**, die zwei handgeschriebenen Services löschen. `Lesson` heißt jetzt `LessonSummary`.

- [ ] **Step 4: Tests grün.** `./dev npm ci && ./dev npm test -- --watch=false` → alle PASS

- [ ] **Step 5: Docker-Übergabe.** In `compose.yaml` beim Frontend:

```yaml
    build:
      context: ./frontend
      additional_contexts:
        openapi: service:backend
```

  Im `Dockerfile` vor `npm run build`: `COPY --from=openapi /app/openapi.json /openapi.json`. Vom Arbeitsordner `/src` aus ist das `../openapi.json`, dieselbe Einstellung gilt also überall.

- [ ] **Step 6: Wirksamkeit prüfen.** `docker compose build` → erfolgreich. Dann in `LessonSummary` vorübergehend `DueCount` in `DueTotal` umbenennen, **ohne** `./dev openapi`: `docker compose build frontend` → FAIL, `dueCount` existiert nicht. Änderung zurücknehmen.

- [ ] **Step 7: Handarbeit ausschließen.** `grep -rnE "HttpClient\b|'/api|\`/api" frontend/src/app --include=*.ts --exclude=*.spec.ts --exclude-dir=api` → keine Treffer (`provideHttpClient` in `app.config.ts` ist erlaubt und wird nicht getroffen)

- [ ] **Step 8: Commit** `refactor: use generated api client in frontend`

---

### Task 3: Gesamttest an den fertigen Containern

**Files:**
- Create: `e2e/package.json`, `e2e/package-lock.json`, `e2e/playwright.config.ts`, `e2e/tests/app.spec.ts`, `compose.e2e.yaml`
- Modify: `dev`, `.gitignore`

**Interfaces:**
- Consumes: Images aus `compose.yaml`
- Produces: `./dev e2e`, Exitcode 0 nur bei Erfolg; Bericht in `e2e/playwright-report/`

- [ ] **Step 1: `compose.e2e.yaml`** als Ergänzung zu `compose.yaml`:
  - `db` und `frontend`: `ports: !reset []`; `frontend` bekommt einen Healthcheck auf `http://127.0.0.1/`
  - `playwright`: Image `mcr.microsoft.com/playwright:v1.66.1-noble`, `user` und Volume wie bei den Werkzeugen, `network_mode: service:frontend`, wartet auf ein gesundes `frontend`, führt `npm ci && npx playwright test` aus. `baseURL` ist `http://localhost`. Kommentar: Nur auf `localhost` gibt es ohne HTTPS `crypto.randomUUID`, das die Übungsseite braucht.

- [ ] **Step 2: `./dev e2e`.** Projektname `lingo-e2e`, beide Compose-Dateien. Erst `down -v` (Reste eines Abbruchs), dann `build`, dann `run --rm playwright`. Ein `trap` räumt am Ende immer mit `down -v` ab. Der Exitcode des Tests bleibt erhalten.

- [ ] **Step 3: Tests schreiben**, Chromium, ein Worker, keine Wiederholungen:

```ts
test('Lektion importieren, üben und löschen', …)
// Verwaltung: JSON mit „Ich will Tee.“ → „Ik wil thee.“ und
//   „Wir trinken Kaffee.“ → „Wij drinken koffie.“ einfügen, Prüfen, Importieren
//   → „Gesamttest“ importiert
// Start → Lektion wählen. Die Reihenfolge ist zufällig, die Lösung richtet sich nach dem Satz.
// 1. Satz: Kacheln in der richtigen Reihenfolge antippen, Prüfen → „✓ Richtig“, Weiter
// 2. Satz: „Selbst tippen“, „Iets heel anders“, Prüfen → „✗ Noch nicht richtig“
//   → „Meine Antwort war auch richtig“ → „✓ Als richtig gespeichert“
//   → „Rückgängig“ → „✗ Noch nicht richtig“, Weiter
// Wiederholung: Lösung tippen, Prüfen → „✓ Richtig“, Weiter
//   → „1 von 2 im ersten Versuch richtig“
// Verwaltung: Lektion aufklappen, einen Satz löschen → noch 1 Satz; Lektion löschen
//   → „Noch keine Lektionen vorhanden.“

test('Swagger-Oberfläche zeigt und ruft die API', …)
// /api/docs → „/api/units“ ist sichtbar; GET /api/lessons ausführen → Status 200
```

  Ein `page.on('response')` sammelt im ersten Test alle Antworten unter `/api/` mit Status ab 400. Am Ende ist die Liste leer.

- [ ] **Step 4: Ausführen, während die echte App läuft.** `docker compose up -d --build`, Zahl der Lektionen in `http://localhost:8080/api/lessons` merken, `./dev e2e` → 2 passed. Danach ist die Zahl unverändert und `docker compose -p lingo-e2e ps -aq` leer. Lief die App vorher nicht, wieder `docker compose down` (**ohne** `-v`).

- [ ] **Step 5: Wirksamkeit prüfen.** In `frontend/nginx.conf` vorübergehend `backend:8080` in `backend:8081` ändern → `./dev e2e` FAIL mit Exitcode ungleich 0, danach abgeräumt. Änderung zurücknehmen.

- [ ] **Step 6: Commit** `test: add end-to-end test against built containers`

---

### Task 4: CI und Architekturmuster

**Files:**
- Create: `.github/workflows/ci.yml`
- Modify: `README.md`

**Interfaces:**
- Consumes: `./dev openapi`, `./dev dotnet test backend.tests`, `./dev npm …`, `./dev e2e`

- [ ] **Step 1: Workflow** für `push` und `pull_request`, ein Job auf `ubuntu-latest`, `permissions: contents: read`, Schritte in dieser Reihenfolge:
  1. `./dev openapi`, dann `git diff --exit-code openapi.json`; bei Abweichung die Meldung `openapi.json ist veraltet. Bitte ./dev openapi ausführen und die Datei einchecken.`
  2. `./dev dotnet test backend.tests`
  3. `./dev npm ci` und `./dev npm test -- --watch=false`
  4. `./dev e2e`; bei Fehlschlag `e2e/playwright-report/` als Artefakt hochladen

- [ ] **Step 2: README, Abschnitt „Architektur“** nach der Einleitung:
  - Grundsatz: Das Backend beschreibt die Schnittstelle, `openapi.json` ist der Vertrag, das Frontend verwendet nur den generierten Client. Typen und URLs der API werden im Frontend nie von Hand geschrieben.
  - Ablaufskizze aus dem Design
  - Adressen `http://localhost:8080/api/docs` und `/api/openapi.json`, mit dem Hinweis, dass „Try it out“ die echten Lerndaten ändert
  - Schnittstelle ändern: Endpunkt ändern, `./dev openapi`, Diff ansehen, Frontend anpassen, alles zusammen einchecken
  - Was die CI absichert, und die Grenze: Form der Daten, nicht fachliche Richtigkeit

  „Tests und Werkzeuge“ um `./dev openapi` und `./dev e2e` ergänzen.

- [ ] **Step 3: Alle CI-Schritte lokal** in derselben Reihenfolge ausführen → alle erfolgreich. Dann in `openapi.json` den Titel ändern, mit `git add` vormerken und den ersten Schritt wiederholen → FAIL mit der Meldung. Änderung zurücknehmen.

- [ ] **Step 4: Commit** `ci: verify contract, tests and containers`

- [ ] **Step 5: Offen melden.** Der Workflow selbst läuft erst nach einem Push auf GitHub. Bis dahin gilt er als ungeprüft.
