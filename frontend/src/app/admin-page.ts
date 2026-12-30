import { Clipboard } from '@angular/cdk/clipboard';
import { I18nPluralPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ImportReport, LessonSentence, LessonSummary } from './api/models';
import { LessonsService } from './api/services';
import { LESSON_PROMPT } from './lesson-prompt';

@Component({
  imports: [I18nPluralPipe, MatButtonModule, MatExpansionModule, MatInputModule],
  selector: 'app-admin-page',
  styleUrl: './admin-page.scss',
  templateUrl: './admin-page.html',
})
export class AdminPage {
  private readonly service = inject(LessonsService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly clipboard = inject(Clipboard);

  protected readonly SENTENCES = { '=1': '1 Satz', other: '# Sätze' };
  protected readonly NEW_SENTENCES = { '=1': '1 neuer Satz', other: '# neue Sätze' };
  protected readonly NEW_TRANSLATIONS = {
    '=1': '1 neue Übersetzung',
    other: '# neue Übersetzungen',
  };

  /** `undefined`, solange die Lektionen noch nicht geladen sind. */
  protected readonly lessons = signal<LessonSummary[] | undefined>(undefined);
  /** Sätze der bisher aufgeklappten Lektionen. */
  protected readonly sentences = signal<Record<number, LessonSentence[]>>({});
  protected readonly json = signal('');
  /** Ergebnis der letzten Prüfung; gilt nur für das unveränderte JSON. */
  protected readonly report = signal<ImportReport | undefined>(undefined);
  protected readonly busy = signal(false);

  constructor() {
    this.loadLessons();
  }

  protected edit(json: string) {
    this.json.set(json);
    this.report.set(undefined);
  }

  protected check() {
    const json = this.json();
    this.busy.set(true);
    this.service.previewImport({ body: { json } }).subscribe({
      next: (report) => {
        this.busy.set(false);
        if (json === this.json()) {
          this.report.set(report);
        }
      },
      error: () => this.fail('Das JSON konnte nicht geprüft werden.'),
    });
  }

  protected import() {
    this.busy.set(true);
    this.service.importLesson({ body: { json: this.json() } }).subscribe({
      next: (report) => {
        this.busy.set(false);
        this.edit('');
        // Aufgeklappte Lektionen könnten neue Sätze haben.
        const open = Object.keys(this.sentences()).map(Number);
        open.forEach((lessonId) => this.loadSentences(lessonId));
        this.loadLessons();
        this.snackBar.open(`„${report.title}“ importiert`, 'OK', { duration: 4000 });
      },
      error: () => this.fail('Die Lektion konnte nicht importiert werden.'),
    });
  }

  protected loadSentences(lessonId: number) {
    this.service.getLessonSentences({ id: lessonId }).subscribe({
      next: (sentences) => this.sentences.update((all) => ({ ...all, [lessonId]: sentences })),
      error: () => this.fail('Die Sätze konnten nicht geladen werden.'),
    });
  }

  protected removeLesson(lesson: LessonSummary) {
    if (!confirm(`„${lesson.title}“ mit allen Sätzen und dem Lernstand löschen?`)) {
      return;
    }
    this.service.deleteLesson({ id: lesson.id }).subscribe({
      next: () => {
        this.sentences.update(({ [lesson.id]: _, ...others }) => others);
        this.loadLessons();
      },
      error: () => this.fail('Die Lektion konnte nicht gelöscht werden.'),
    });
  }

  protected removeSentence(lessonId: number, sentence: LessonSentence) {
    if (!confirm('Diesen Satz mit seinem Lernstand löschen?')) {
      return;
    }
    this.service.deleteSentence({ id: sentence.id }).subscribe({
      next: () => {
        this.sentences.update((all) => ({
          ...all,
          [lessonId]: all[lessonId].filter((other) => other.id !== sentence.id),
        }));
        this.loadLessons();
      },
      error: () => this.fail('Der Satz konnte nicht gelöscht werden.'),
    });
  }

  protected copyPrompt() {
    const copied = this.clipboard.copy(LESSON_PROMPT);
    this.snackBar.open(
      copied ? 'Prompt kopiert' : 'Der Prompt konnte nicht kopiert werden.',
      'OK',
      { duration: 4000 },
    );
  }

  private loadLessons() {
    this.service.listLessons().subscribe({
      next: (lessons) => this.lessons.set(lessons),
      error: () => this.fail('Die Lektionen konnten nicht geladen werden.'),
    });
  }

  private fail(message: string) {
    this.busy.set(false);
    this.snackBar.open(message, 'OK');
  }
}
