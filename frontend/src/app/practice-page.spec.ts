import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { PracticePage } from './practice-page';
import { AttemptResult, UnitSentence } from './practice.service';

const TEA = { id: 1, source: 'Ich will Tee.', isNew: false };
const TABLE = { id: 2, source: 'Ein Tisch am Fenster.', isNew: false };
const NEW_TEA = { ...TEA, isNew: true };
const NEW_TABLE = { ...TABLE, isNew: true };
const RIGHT: AttemptResult = { correct: true, solution: 'Ik wil thee.', diff: [] };
const WRONG: AttemptResult = {
  correct: false,
  solution: 'Een tafel bij het raam.',
  diff: [
    { kind: 'equal', expected: 'Een', given: 'een' },
    { kind: 'wrong', expected: 'het', given: 'de' },
  ],
};

describe('PracticePage', () => {
  let fixture: ComponentFixture<PracticePage>;
  let http: HttpTestingController;
  let page: HTMLElement;

  async function start(sentences: UnitSentence[], title: string | null = 'Im Restaurant') {
    TestBed.configureTestingModule({
      imports: [PracticePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap(title ? { lessonId: '1' } : {}) } },
        },
      ],
    });
    fixture = TestBed.createComponent(PracticePage);
    page = fixture.nativeElement;
    document.body.append(page);
    http = TestBed.inject(HttpTestingController);
    http.expectOne(title ? '/api/units?lessonId=1' : '/api/units').flush({ title, sentences });
    await fixture.whenStable();
  }

  afterEach(() => {
    http.verify();
    page.remove();
  });

  const findButton = (text: string) =>
    [...page.querySelectorAll('button')].find((b) => b.textContent?.trim() === text);

  const button = (text: string) => findButton(text)!;

  const input = () => page.querySelector('input')!;

  async function click(element: HTMLElement) {
    element.click();
    await fixture.whenStable();
  }

  async function type(text: string) {
    input().value = text;
    input().dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  /** Enter im Textfeld: Der Browser schickt das Formular ab. */
  async function enter() {
    page.querySelector('form')!.requestSubmit();
    await fixture.whenStable();
  }

  async function answer(text: string, result: AttemptResult) {
    await type(text);
    await enter();
    const request = http.expectOne('/api/attempts');
    request.flush(result);
    await fixture.whenStable();
    return request.request.body;
  }

  it('prüft mit Enter und zeigt Abweichung und Lösung', async () => {
    await start([TABLE]);
    expect(page.textContent).toContain('Im Restaurant');
    expect(page.textContent).toContain('1 / 1');
    expect(page.textContent).toContain('Ein Tisch am Fenster.');
    const body = await answer('een tafel bij de raam', WRONG);
    expect(body).toMatchObject({
      sentenceId: 2,
      answer: 'een tafel bij de raam',
      usedTiles: false,
      isRepeat: false,
    });
    expect(page.textContent).toContain('„de“ → „het“');
    expect(page.textContent).toContain('Een tafel bij het raam.');
    expect(document.activeElement).toBe(button('Weiter'));
  });

  it('zeigt fehlende und überzählige Wörter', async () => {
    await start([TEA]);
    await answer('ik thee nu', {
      ...WRONG,
      diff: [
        { kind: 'missing', expected: 'wil', given: null },
        { kind: 'extra', expected: null, given: 'nu' },
      ],
    });
    expect(page.textContent).toContain('fehlt: „wil“');
    expect(page.textContent).toContain('zu viel: „nu“');
  });

  it('zeigt verziehene Tippfehler bei richtiger Antwort', async () => {
    await start([TEA], null);
    expect(page.textContent).toContain('Zufällige Einheit');
    await answer('restuarant', {
      ...RIGHT,
      diff: [{ kind: 'typo', expected: 'restaurant', given: 'restuarant' }],
    });
    expect(page.textContent).toContain('Richtig');
    expect(page.textContent).toContain('Tippfehler: „restuarant“ → „restaurant“');
    expect(findButton('Meine Antwort war auch richtig')).toBeUndefined();
  });

  it('sperrt Prüfen ohne Wort', async () => {
    await start([TEA]);
    expect(button('Prüfen').disabled).toBe(true);
    await type('?!');
    expect(button('Prüfen').disabled).toBe(true);
    await type('ik');
    expect(button('Prüfen').disabled).toBe(false);
  });

  it('schickt nicht doppelt ab', async () => {
    await start([TEA]);
    await type('ik wil thee');
    await enter();
    page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    http.expectOne('/api/attempts').flush(RIGHT);
    await fixture.whenStable();
  });

  it('überspringt das Ergebnis bei gehaltenem Enter nicht', async () => {
    await start([TEA, TABLE]);
    await answer('ik wil thee', RIGHT);
    const held = new KeyboardEvent('keydown', {
      key: 'Enter',
      repeat: true,
      cancelable: true,
      bubbles: true,
    });
    button('Weiter').dispatchEvent(held);
    expect(held.defaultPrevented).toBe(true);
    expect(page.textContent).toContain('Ich will Tee.');
    await click(button('Weiter'));
    expect(page.textContent).toContain('Ein Tisch am Fenster.');
    expect(document.activeElement).toBe(input());
    expect(input().value).toBe('');
  });

  it('behält die Antwort bei einem Fehler', async () => {
    await start([TEA]);
    await type('ik wil thee');
    await enter();
    const failed = http.expectOne('/api/attempts');
    failed.flush(null, { status: 502, statusText: 'Fehler' });
    await fixture.whenStable();
    expect(input().value).toBe('ik wil thee');
    await enter();
    const retry = http.expectOne('/api/attempts');
    expect(retry.request.body.id).toBe(failed.request.body.id);
    retry.flush(RIGHT);
    await fixture.whenStable();
    expect(page.textContent).toContain('Richtig');
  });

  it('baut die Antwort aus Kacheln', async () => {
    await start([TEA]);
    await click(button('Kacheln zeigen'));
    http.expectOne('/api/sentences/1/tiles').flush(['de', 'en', 'man', 'de', 'vrouw']);
    await fixture.whenStable();
    expect(page.querySelector('input')).toBeNull();
    const sentence = () => [...page.querySelectorAll<HTMLButtonElement>('.sentence button')];
    const words = () => sentence().map((tile) => tile.textContent?.trim());
    const [de1, en, man, de2, vrouw] = page.querySelectorAll<HTMLButtonElement>('.pool button');
    for (const tile of [de1, man, en, de2, vrouw]) {
      await click(tile);
    }
    expect(words()).toEqual(['de', 'man', 'en', 'de', 'vrouw']);
    await click(sentence()[0]);
    expect(words()).toEqual(['man', 'en', 'de', 'vrouw']);
    await click(button('Prüfen'));
    const request = http.expectOne('/api/attempts');
    expect(request.request.body).toMatchObject({ answer: 'man en de vrouw', usedTiles: true });
    request.flush(RIGHT);
    await fixture.whenStable();
  });

  it('prüft auch im Kachelmodus mit Enter', async () => {
    await start([TEA]);
    await click(button('Kacheln zeigen'));
    http.expectOne('/api/sentences/1/tiles').flush(['ik', 'thee']);
    await fixture.whenStable();
    const [ik] = page.querySelectorAll<HTMLButtonElement>('.pool button');
    expect(document.activeElement).toBe(ik);
    await click(ik);
    const press = async (repeat: boolean) => {
      const event = new KeyboardEvent('keydown', {
        key: 'Enter',
        repeat,
        cancelable: true,
        bubbles: true,
      });
      document.activeElement!.dispatchEvent(event);
      await fixture.whenStable();
      // Sonst löst der Browser einen Klick aus und tippt die Kachel zusätzlich an.
      expect(event.defaultPrevented).toBe(true);
    };
    await press(true);
    http.expectNone('/api/attempts');
    await press(false);
    const request = http.expectOne('/api/attempts');
    expect(request.request.body.answer).toBe('ik');
    request.flush(RIGHT);
    await fixture.whenStable();
  });

  it('prüft mit Enter, wenn alle Kacheln benutzt sind', async () => {
    await start([TEA]);
    await click(button('Kacheln zeigen'));
    http.expectOne('/api/sentences/1/tiles').flush(['ik', 'thee']);
    await fixture.whenStable();
    for (const tile of page.querySelectorAll<HTMLButtonElement>('.pool button')) {
      await click(tile);
    }
    document.activeElement!.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true }),
    );
    const request = http.expectOne('/api/attempts');
    expect(request.request.body.answer).toBe('ik thee');
    request.flush(RIGHT);
    await fixture.whenStable();
  });

  describe('bei neuen Sätzen', () => {
    const tileAnswer = () => page.querySelector('app-tile-answer');
    const words = () =>
      [...page.querySelectorAll('.sentence button')].map((tile) => tile.textContent?.trim());

    async function flushTiles(sentenceId: number, tiles: string[]) {
      http.expectOne(`/api/sentences/${sentenceId}/tiles`).flush(tiles);
      await fixture.whenStable();
    }

    it('beginnt neue Sätze mit Kacheln', async () => {
      await start([NEW_TEA]);
      expect(page.querySelector('input')).toBeNull();
      expect(tileAnswer()).toBeNull();
      expect(button('Weiß ich nicht').disabled).toBe(true);
      await flushTiles(1, ['ik', 'thee']);
      expect(tileAnswer()).not.toBeNull();
      expect(findButton('Selbst tippen')).toBeDefined();
      expect(findButton('Kacheln zeigen')).toBeUndefined();
    });

    it('beginnt geübte Sätze mit dem Textfeld', async () => {
      await start([TEA]);
      expect(input()).not.toBeNull();
      http.expectNone('/api/sentences/1/tiles');
    });

    it('wechselt von Kacheln zum Tippen und zurück', async () => {
      await start([NEW_TEA]);
      await flushTiles(1, ['ik', 'thee']);
      await click(page.querySelector<HTMLButtonElement>('.pool button')!);
      await click(button('Selbst tippen'));
      expect(input().value).toBe('');
      expect(document.activeElement).toBe(input());
      expect(button('Prüfen').disabled).toBe(true);
      await click(button('Kacheln zeigen'));
      http.expectNone('/api/sentences/1/tiles');
      expect(words()).toEqual(['ik']);
    });

    it('zählt Tippen nach Kacheln als Hilfe', async () => {
      await start([NEW_TEA]);
      await flushTiles(1, ['ik', 'thee']);
      await click(button('Selbst tippen'));
      const body = await answer('ik wil thee', RIGHT);
      expect(body).toMatchObject({ answer: 'ik wil thee', usedTiles: true });
      expect(page.querySelector('.answer')?.textContent).toBe('ik wil thee');
    });

    it('wiederholt neue Sätze mit dem Textfeld', async () => {
      await start([NEW_TEA]);
      await flushTiles(1, ['ik', 'thee']);
      await click(page.querySelector<HTMLButtonElement>('.pool button')!);
      await click(button('Prüfen'));
      http.expectOne('/api/attempts').flush(WRONG);
      await fixture.whenStable();
      await click(button('Weiter'));
      expect(page.textContent).toContain('Wiederholung, noch 1');
      http.expectNone('/api/sentences/1/tiles');
      const body = await answer('ik wil thee', RIGHT);
      expect(body).toMatchObject({ usedTiles: false, isRepeat: true });
    });

    it('zeigt das Textfeld, wenn die Kacheln nicht laden', async () => {
      await start([NEW_TEA]);
      http.expectOne('/api/sentences/1/tiles').flush(null, { status: 500, statusText: 'Fehler' });
      await fixture.whenStable();
      expect(document.body.textContent).toContain('Die Kacheln konnten nicht geladen werden.');
      const body = await answer('ik wil thee', RIGHT);
      expect(body.usedTiles).toBe(false);
    });

    it('lädt nach einem gelöschten Satz die nächsten Kacheln', async () => {
      await start([NEW_TEA, NEW_TABLE]);
      http
        .expectOne('/api/sentences/1/tiles')
        .flush(null, { status: 404, statusText: 'Not Found' });
      await fixture.whenStable();
      expect(page.textContent).toContain('Ein Tisch am Fenster.');
      expect(button('Weiß ich nicht').disabled).toBe(true);
      await flushTiles(2, ['een', 'tafel']);
      expect(tileAnswer()).not.toBeNull();
      expect(button('Weiß ich nicht').disabled).toBe(false);
    });
  });

  it('überspringt einen inzwischen gelöschten Satz', async () => {
    await start([TEA, TABLE]);
    await type('ik wil thee');
    await enter();
    http.expectOne('/api/attempts').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();
    expect(document.body.textContent).toContain('Dieser Satz wurde gelöscht.');
    expect(page.textContent).toContain('Ein Tisch am Fenster.');
    expect(page.textContent).toContain('1 / 1');
    expect(input().value).toBe('');

    await click(button('Kacheln zeigen'));
    http.expectOne('/api/sentences/2/tiles').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();
    expect(page.textContent).not.toContain('Ein Tisch am Fenster.');
  });

  it('wertet „Weiß ich nicht“ ohne Antwort', async () => {
    await start([TABLE]);
    await click(button('Weiß ich nicht'));
    const request = http.expectOne('/api/attempts');
    expect(request.request.body.answer).toBeNull();
    request.flush({ ...WRONG, diff: [] });
    await fixture.whenStable();
    expect(page.textContent).toContain('Een tafel bij het raam.');
    expect(findButton('Meine Antwort war auch richtig')).toBeUndefined();
  });

  it('kann eine Antwort anerkennen und das rückgängig machen', async () => {
    await start([TABLE]);
    const { id } = await answer('een tafel bij de raam', WRONG);
    await click(button('Meine Antwort war auch richtig'));
    expect(button('Weiter').getAttribute('aria-disabled')).toBe('true');
    await click(button('Weiter'));
    http.expectOne(`/api/attempts/${id}/accept`).flush(null);
    await fixture.whenStable();
    await click(button('Rückgängig'));
    http.expectOne({ method: 'DELETE', url: `/api/attempts/${id}/accept` }).flush(null);
    await fixture.whenStable();
    expect(findButton('Meine Antwort war auch richtig')).toBeDefined();
    await click(button('Weiter'));
    expect(page.textContent).toContain('Wiederholung, noch 1');
  });

  it('wiederholt anerkannte Sätze nicht', async () => {
    await start([TABLE]);
    const { id } = await answer('een tafel bij de raam', WRONG);
    await click(button('Meine Antwort war auch richtig'));
    http.expectOne(`/api/attempts/${id}/accept`).flush(null);
    await fixture.whenStable();
    await click(button('Weiter'));
    expect(page.textContent).toContain('1 von 1 im ersten Versuch richtig');
  });

  it('zeigt am Ende die Zusammenfassung', async () => {
    await start([TEA, TABLE]);
    const first = await answer('ik wil thee', RIGHT);
    await click(button('Weiter'));
    await answer('een tafel bij de raam', WRONG);
    await click(button('Weiter'));
    const repeat = await answer('een tafel bij het raam', RIGHT);
    expect(repeat.isRepeat).toBe(true);
    expect(repeat.id).not.toBe(first.id);
    await click(button('Weiter'));
    expect(page.textContent).toContain('1 von 2 im ersten Versuch richtig');
    expect(page.textContent).toContain('Ein Tisch am Fenster.');
    expect(page.textContent).not.toContain('Ich will Tee.');
    await click(button('Noch eine Einheit'));
    http.expectOne('/api/units?lessonId=1').flush({ title: 'Im Restaurant', sentences: [TEA] });
    await fixture.whenStable();
    expect(page.textContent).toContain('Ich will Tee.');
  });

  it('verweist bei leerer Einheit auf die Verwaltung', async () => {
    await start([], null);
    expect(page.textContent).toContain('Hier gibt es noch keine Sätze.');
    expect(page.querySelector('a[href="/verwaltung"]')).not.toBeNull();
  });
});
