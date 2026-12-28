import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LessonSummary } from './api/models';
import { StartPage } from './start-page';

describe('StartPage', () => {
  async function render(lessons: LessonSummary[]) {
    TestBed.configureTestingModule({
      imports: [StartPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const fixture = TestBed.createComponent(StartPage);
    TestBed.inject(HttpTestingController).expectOne('/api/lessons').flush(lessons);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  const link = (page: HTMLElement, path: string) => page.querySelector(`a[href="${path}"]`);

  it('zeigt Lektionen mit Zahlen', async () => {
    const page = await render([
      { id: 1, title: 'Im Restaurant', sentenceCount: 40, dueCount: 12, newCount: 5 },
    ]);
    const lesson = link(page, '/ueben/1');
    expect(lesson?.textContent).toContain('Im Restaurant');
    expect(lesson?.textContent).toContain('40 Sätze');
    expect(lesson?.textContent).toContain('12 fällig');
    expect(lesson?.textContent).toContain('5 neu');
    expect(link(page, '/ueben')?.textContent).toContain('Zufällige Einheit');
  });

  it('verweist ohne Lektionen auf die Verwaltung', async () => {
    const page = await render([]);
    expect(page.textContent).toContain('Noch keine Lektionen vorhanden.');
    expect(link(page, '/verwaltung')).not.toBeNull();
    expect(link(page, '/ueben')).toBeNull();
  });
});
