import { I18nPluralPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatListModule } from '@angular/material/list';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { LessonSummary } from './api/models';
import { LessonsService } from './api/services';

@Component({
  imports: [I18nPluralPipe, MatButtonModule, MatListModule, RouterLink],
  selector: 'app-start-page',
  styleUrl: './start-page.scss',
  templateUrl: './start-page.html',
})
export class StartPage {
  protected readonly SENTENCES = { '=1': '1 Satz', other: '# Sätze' };

  /** `undefined`, solange die Lektionen noch laden. */
  protected readonly lessons = signal<LessonSummary[] | undefined>(undefined);

  constructor() {
    const snackBar = inject(MatSnackBar);
    inject(LessonsService)
      .listLessons()
      .subscribe({
        next: (lessons) => this.lessons.set(lessons),
        error: () => snackBar.open('Die Lektionen konnten nicht geladen werden.', 'OK'),
      });
  }
}
