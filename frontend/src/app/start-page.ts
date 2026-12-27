import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatListModule } from '@angular/material/list';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { Lesson, LessonsService } from './lessons.service';

@Component({
  imports: [MatButtonModule, MatListModule, RouterLink],
  selector: 'app-start-page',
  styleUrl: './start-page.scss',
  templateUrl: './start-page.html',
})
export class StartPage {
  /** `undefined`, solange die Lektionen noch laden. */
  protected readonly lessons = signal<Lesson[] | undefined>(undefined);

  constructor() {
    const snackBar = inject(MatSnackBar);
    inject(LessonsService)
      .list()
      .subscribe({
        next: (lessons) => this.lessons.set(lessons),
        error: () => snackBar.open('Lektionen konnten nicht geladen werden.', 'OK'),
      });
  }
}
