import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { VocabularyPage } from './vocabulary-page';

describe('VocabularyPage', () => {
  it('zeigt die Vokabeln aus dem Backend an', async () => {
    TestBed.configureTestingModule({
      imports: [VocabularyPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(VocabularyPage);
    TestBed.inject(HttpTestingController)
      .expectOne('/api/vocabulary')
      .flush([{ id: 1, term: 'house', translation: 'Haus' }]);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('house');
    expect(text).toContain('Haus');
  });
});
