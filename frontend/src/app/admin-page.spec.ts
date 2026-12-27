import { Clipboard } from '@angular/cdk/clipboard';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AdminPage } from './admin-page';
import { LESSON_PROMPT } from './lesson-prompt';
import { ImportReport } from './lessons.service';

const LESSON = { id: 1, title: 'Im Restaurant', sentenceCount: 2, dueCount: 1, newCount: 1 };

const REPORT: ImportReport = {
  title: 'Auf Reisen',
  isNew: true,
  sentenceCount: 35,
  newSentences: 35,
  newVariants: 0,
  errors: [],
  warnings: [],
};

describe('AdminPage', () => {
  let fixture: ComponentFixture<AdminPage>;
  let http: HttpTestingController;
  let page: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [AdminPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(AdminPage);
    http = TestBed.inject(HttpTestingController);
    page = fixture.nativeElement;
    http.expectOne('/api/lessons').flush([LESSON]);
    await fixture.whenStable();
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  const button = (text: string, root: ParentNode = page) =>
    [...root.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

  const labelled = (label: string) =>
    page.querySelector<HTMLButtonElement>(`button[aria-label="${label}"]`)!;

  const textarea = () => page.querySelector('textarea')!;

  async function click(element: HTMLElement) {
    element.click();
    await fixture.whenStable();
  }

  async function type(json: string) {
    textarea().value = json;
    textarea().dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function check(report: Partial<ImportReport> = {}) {
    await type('{}');
    await click(button('Prüfen'));
    http.expectOne('/api/lessons/preview').flush({ ...REPORT, ...report });
    await fixture.whenStable();
  }

  it('importiert erst nach erfolgreicher Prüfung', async () => {
    expect(button('Importieren').disabled).toBe(true);
    await check();
    expect(page.textContent).toContain('„Auf Reisen“, 35 Sätze, keine Fehler');
    expect(button('Importieren').disabled).toBe(false);
    await type('{"geändert": true}');
    expect(button('Importieren').disabled).toBe(true);
  });

  it('verwirft eine Prüfung, wenn das JSON inzwischen geändert wurde', async () => {
    await type('{}');
    await click(button('Prüfen'));
    await type('{"neu": true}');
    http.expectOne('/api/lessons/preview').flush(REPORT);
    await fixture.whenStable();
    expect(button('Importieren').disabled).toBe(true);
  });

  it('zeigt Fehler und Hinweise der Prüfung', async () => {
    await check({ errors: ['Der Titel fehlt.'], warnings: ['„a“ kommt mehrfach vor.'] });
    expect(page.textContent).toContain('Der Titel fehlt.');
    expect(page.textContent).toContain('„a“ kommt mehrfach vor.');
    expect(page.textContent).not.toContain('keine Fehler');
    expect(button('Importieren').disabled).toBe(true);
  });

  it('zeigt bei bestehender Lektion, was neu ist', async () => {
    await check({ isNew: false, newSentences: 3, newVariants: 2 });
    expect(page.textContent).toContain('3 neue Sätze, 2 neue Varianten');
  });

  it('leert das Feld nach dem Import und lädt die Liste neu', async () => {
    await check();
    await click(button('Importieren'));
    const request = http.expectOne('/api/lessons/import');
    expect(request.request.body).toEqual({ json: '{}' });
    request.flush(REPORT);
    http.expectOne('/api/lessons').flush([LESSON, { ...LESSON, id: 2, title: 'Auf Reisen' }]);
    await fixture.whenStable();
    expect(textarea().value).toBe('');
    expect(page.textContent).toContain('Auf Reisen');
  });

  it('behält das JSON, wenn der Import scheitert', async () => {
    await check();
    await click(button('Importieren'));
    http.expectOne('/api/lessons/import').flush(null, { status: 500, statusText: 'Fehler' });
    await fixture.whenStable();
    expect(textarea().value).toBe('{}');
    expect(button('Importieren').disabled).toBe(false);
  });

  it('löscht einen Satz erst nach Bestätigung', async () => {
    await click(page.querySelector<HTMLElement>('mat-expansion-panel-header')!);
    http.expectOne('/api/lessons/1/sentences').flush([
      { id: 7, source: 'Ich will Tee.', variants: ['Ik wil thee.', 'Ik wil graag thee.'] },
      { id: 8, source: 'Ich will Kaffee.', variants: ['Ik wil koffie.'] },
    ]);
    await fixture.whenStable();
    expect(page.textContent).toContain('Ik wil graag thee.');

    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    await click(labelled('Satz „Ich will Tee.“ löschen'));
    http.expectNone('/api/sentences/7');

    confirm.mockReturnValue(true);
    await click(labelled('Satz „Ich will Tee.“ löschen'));
    http.expectOne({ method: 'DELETE', url: '/api/sentences/7' }).flush(null);
    http.expectOne('/api/lessons').flush([{ ...LESSON, sentenceCount: 1 }]);
    await fixture.whenStable();
    expect(confirm).toHaveBeenCalledWith('Diesen Satz mit seinem Lernstand löschen?');
    expect(page.textContent).not.toContain('Ich will Tee.');
    expect(page.textContent).toContain('Ich will Kaffee.');
  });

  it('löscht eine Lektion erst nach Bestätigung', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    await click(labelled('Lektion „Im Restaurant“ löschen'));
    http.expectNone('/api/lessons/1');

    confirm.mockReturnValue(true);
    await click(labelled('Lektion „Im Restaurant“ löschen'));
    http.expectOne({ method: 'DELETE', url: '/api/lessons/1' }).flush(null);
    http.expectOne('/api/lessons').flush([]);
    await fixture.whenStable();
    expect(confirm).toHaveBeenCalledWith(
      '„Im Restaurant“ mit allen Sätzen und dem Lernstand löschen?',
    );
    expect(page.textContent).not.toContain('Im Restaurant');
  });

  it('kopiert den Prompt', async () => {
    const copy = vi.spyOn(TestBed.inject(Clipboard), 'copy').mockReturnValue(true);
    await click(button('Prompt kopieren'));
    expect(copy).toHaveBeenCalledWith(LESSON_PROMPT);
    expect(document.body.textContent).toContain('Prompt kopiert');
  });
});
