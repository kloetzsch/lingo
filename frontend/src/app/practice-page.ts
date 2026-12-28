import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, ElementRef, inject, signal, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AttemptResult, DiffPart } from './api/models';
import { PracticeService } from './api/services';
import { PracticeSession } from './practice-session';
import { TileAnswer } from './tile-answer';

@Component({
  imports: [MatButtonModule, MatInputModule, RouterLink, TileAnswer],
  selector: 'app-practice-page',
  styleUrl: './practice-page.scss',
  templateUrl: './practice-page.html',
})
export class PracticePage {
  private readonly service = inject(PracticeService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly lessonId = inject(ActivatedRoute).snapshot.paramMap.get('lessonId');

  private readonly answerInput = viewChild<ElementRef<HTMLElement>>('answerInput');
  private readonly nextButton = viewChild('nextButton', { read: ElementRef<HTMLElement> });

  protected readonly title = signal('');
  protected readonly session = signal<PracticeSession | undefined>(undefined);
  protected readonly loadFailed = signal(false);
  /** Eine Anfrage läuft; solange ist jede weitere Eingabe gesperrt. */
  protected readonly busy = signal(false);

  // Zustand des aktuellen Satzes
  private attemptId = crypto.randomUUID();
  protected readonly text = signal('');
  /** Eingabe über das Textfeld oder über Kacheln. */
  protected readonly mode = signal<'text' | 'tiles'>('text');
  /** Geladene Kacheln; ab dann gilt der Versuch als „mit Hilfe“, auch beim Tippen. */
  protected readonly tiles = signal<string[] | undefined>(undefined);
  /** Kacheln im Satz als Index in `tiles`. */
  protected readonly picked = signal<number[]>([]);
  protected readonly result = signal<AttemptResult | undefined>(undefined);
  protected readonly skipped = signal(false);
  protected readonly accepted = signal(false);

  protected readonly answer = computed(() => {
    const tiles = this.tiles();
    return tiles && this.mode() === 'tiles'
      ? this.picked()
          .map((index) => tiles[index])
          .join(' ')
      : this.text();
  });
  protected readonly hasWord = computed(() => /[\p{L}\p{N}]/u.test(this.answer()));
  protected readonly deviations = computed(() =>
    (this.result()?.diff ?? []).filter((part) => part.kind !== 'equal').map(describeDeviation),
  );

  constructor() {
    this.load();
    // Nur mit der Tastatur üben: Der Fokus folgt dem jeweils neuen Element.
    effect(() => this.answerInput()?.nativeElement.focus());
    effect(() => this.nextButton()?.nativeElement.focus());
  }

  protected load() {
    this.session.set(undefined);
    this.loadFailed.set(false);
    const lessonId = this.lessonId === null ? undefined : Number(this.lessonId);
    this.service.getUnit({ lessonId }).subscribe({
      next: (unit) => {
        this.title.set(unit.title ?? 'Zufällige Einheit');
        this.session.set(new PracticeSession(unit.sentences));
        this.startSentence();
      },
      error: () => this.loadFailed.set(true),
    });
  }

  protected showTiles(sentenceId: number) {
    if (this.tiles()) {
      this.mode.set('tiles');
      return;
    }
    this.busy.set(true);
    this.service.getTiles({ id: sentenceId }).subscribe({
      next: (tiles) => {
        this.busy.set(false);
        this.tiles.set(tiles);
        this.mode.set('tiles');
      },
      error: (error) => {
        this.mode.set('text');
        this.failSentence(error, 'Die Kacheln konnten nicht geladen werden.');
      },
    });
  }

  protected check() {
    if (this.hasWord()) {
      this.submit(this.answer());
    }
  }

  /** Enter prüft auch im Kachelmodus, statt die fokussierte Kachel noch einmal anzutippen. */
  protected checkFromTile(event: Event) {
    event.preventDefault();
    if (!(event as KeyboardEvent).repeat) {
      this.check();
    }
  }

  protected skip() {
    this.submit(null);
  }

  protected accept() {
    this.busy.set(true);
    this.service.acceptAttempt({ id: this.attemptId }).subscribe({
      next: () => this.setAccepted(true),
      error: () => this.fail('Die Antwort konnte nicht gespeichert werden.'),
    });
  }

  protected undoAccept() {
    this.busy.set(true);
    this.service.undoAcceptAttempt({ id: this.attemptId }).subscribe({
      next: () => this.setAccepted(false),
      error: () => this.fail('Das konnte nicht rückgängig gemacht werden.'),
    });
  }

  protected next() {
    if (this.busy()) {
      return;
    }
    this.session()?.next();
    this.startSentence();
  }

  /** Gehaltenes Enter soll das Ergebnis nicht überspringen. */
  protected ignoreHeldEnter(event: Event) {
    if ((event as KeyboardEvent).repeat) {
      event.preventDefault();
    }
  }

  private submit(answer: string | null) {
    const session = this.session();
    const sentence = session?.current();
    if (!session || !sentence || this.busy() || this.result()) {
      return;
    }
    this.busy.set(true);
    this.service
      .submitAttempt({
        body: {
          id: this.attemptId,
          sentenceId: sentence.id,
          answer,
          usedTiles: this.tiles() !== undefined,
          isRepeat: session.isRepeat(),
        },
      })
      .subscribe({
        next: (result) => {
          this.busy.set(false);
          session.record(result.correct);
          this.skipped.set(answer === null);
          this.result.set(result);
        },
        error: (error) =>
          this.failSentence(
            error,
            'Die Antwort konnte nicht geprüft werden. Bitte noch einmal senden.',
          ),
      });
  }

  private setAccepted(accepted: boolean) {
    this.busy.set(false);
    this.accepted.set(accepted);
    this.session()?.record(accepted);
    this.nextButton()?.nativeElement.focus();
  }

  /** Setzt die Eingabe zurück; ein neuer Satz beginnt mit Kacheln, seine Wiederholung nicht. */
  private startSentence() {
    this.attemptId = crypto.randomUUID();
    this.text.set('');
    this.mode.set('text');
    this.tiles.set(undefined);
    this.picked.set([]);
    this.result.set(undefined);
    this.skipped.set(false);
    this.accepted.set(false);
    const session = this.session();
    const sentence = session?.current();
    if (sentence?.isNew && !session?.isRepeat()) {
      this.mode.set('tiles');
      this.showTiles(sentence.id);
    }
  }

  /** 404 heißt: Der Satz wurde inzwischen gelöscht. Dann geht es mit dem nächsten weiter. */
  private failSentence(error: HttpErrorResponse, message: string) {
    if (error.status !== 404) {
      this.fail(message);
      return;
    }
    // Zuerst entsperren: Der nächste Satz sperrt wieder, solange seine Kacheln laden.
    this.fail('Dieser Satz wurde gelöscht.');
    this.session()?.drop();
    this.startSentence();
  }

  private fail(message: string) {
    this.busy.set(false);
    this.snackBar.open(message, 'OK', { duration: 6000 });
  }
}

function describeDeviation({ kind, expected, given }: DiffPart): string {
  switch (kind) {
    case 'missing':
      return `fehlt: „${expected}“`;
    case 'extra':
      return `zu viel: „${given}“`;
    case 'typo':
      return `Tippfehler: „${given}“ → „${expected}“`;
    default:
      return `„${given}“ → „${expected}“`;
  }
}
