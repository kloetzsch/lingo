import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface NewVocabularyEntry {
  term: string;
  translation: string;
}

export interface VocabularyEntry extends NewVocabularyEntry {
  id: number;
}

@Injectable({ providedIn: 'root' })
export class VocabularyService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/vocabulary';

  list() {
    return this.http.get<VocabularyEntry[]>(this.url);
  }

  add(entry: NewVocabularyEntry) {
    return this.http.post<VocabularyEntry>(this.url, entry);
  }

  remove(id: number) {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}
