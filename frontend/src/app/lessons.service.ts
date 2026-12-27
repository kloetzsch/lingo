import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface Lesson {
  id: number;
  title: string;
  sentenceCount: number;
  dueCount: number;
  newCount: number;
}

export interface LessonSentence {
  id: number;
  source: string;
  variants: string[];
}

export interface ImportReport {
  title: string | null;
  isNew: boolean;
  sentenceCount: number;
  newSentences: number;
  newVariants: number;
  errors: string[];
  warnings: string[];
}

@Injectable({ providedIn: 'root' })
export class LessonsService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/lessons';

  list() {
    return this.http.get<Lesson[]>(this.url);
  }

  sentences(lessonId: number) {
    return this.http.get<LessonSentence[]>(`${this.url}/${lessonId}/sentences`);
  }

  preview(json: string) {
    return this.http.post<ImportReport>(`${this.url}/preview`, { json });
  }

  import(json: string) {
    return this.http.post<ImportReport>(`${this.url}/import`, { json });
  }

  removeLesson(id: number) {
    return this.http.delete<void>(`${this.url}/${id}`);
  }

  removeSentence(id: number) {
    return this.http.delete<void>(`/api/sentences/${id}`);
  }
}
