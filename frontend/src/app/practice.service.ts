import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface UnitSentence {
  id: number;
  source: string;
  /** Noch nie geübt. */
  isNew: boolean;
}

export interface Unit {
  /** `null` bei einer zufälligen Einheit. */
  title: string | null;
  sentences: UnitSentence[];
}

export interface DiffPart {
  kind: 'equal' | 'typo' | 'wrong' | 'missing' | 'extra';
  expected: string | null;
  given: string | null;
}

export interface AttemptResult {
  correct: boolean;
  solution: string;
  diff: DiffPart[];
}

export interface AttemptRequest {
  id: string;
  sentenceId: number;
  /** `null` heißt „Weiß ich nicht“. */
  answer: string | null;
  usedTiles: boolean;
  isRepeat: boolean;
}

@Injectable({ providedIn: 'root' })
export class PracticeService {
  private readonly http = inject(HttpClient);

  unit(lessonId?: number) {
    return this.http.get<Unit>('/api/units', {
      params: lessonId === undefined ? {} : { lessonId },
    });
  }

  tiles(sentenceId: number) {
    return this.http.get<string[]>(`/api/sentences/${sentenceId}/tiles`);
  }

  attempt(request: AttemptRequest) {
    return this.http.post<AttemptResult>('/api/attempts', request);
  }

  accept(attemptId: string) {
    return this.http.post<void>(`/api/attempts/${attemptId}/accept`, null);
  }

  undoAccept(attemptId: string) {
    return this.http.delete<void>(`/api/attempts/${attemptId}/accept`);
  }
}
