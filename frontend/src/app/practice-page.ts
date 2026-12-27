import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, ElementRef, inject, signal, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AttemptResult, DiffPart, PracticeService } from './practice.service';
import { PracticeSession } from './practice-session';

@Component({
  imports: [MatButtonModule, MatInputModule, RouterLink],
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

  private readonly tileList = viewChild<ElementRef<HTMLElement>>('tileList');

  protected readonly title = signal('');
  protected readonly session = signal<PracticeSession | undefined>(undefined);
  protected readonly loadFailed = signal(false);
  /** Eine Anfrage läuft; solange ist jede weitere Eingabe gesperrt. */
  protected readonly busy = signal(false);

  // Zustand des aktuellen Satzes
  private attemptId = crypto.randomUUID();
  protected readonly text = signal('');
  protected readonly tiles = signal<string[] | undefined>(undefined);
  /** Angetippte Kacheln als Index, damit gleiche Wörter unterscheidbar bleiben. */
  protected readonly picked = signal<number[]>([]);
  protected readonly result = signal<AttemptResult | undefined>(undefined);
  protected readonly skipped = signal(false);
  protected readonly accepted = signal(false);

  protected readonly answer = computed(() => {
    const tiles = this.tiles();
    return tiles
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
    effect(() => this.tileList()?.nativeElement.querySelector('button')?.focus());
    effect(() => this.nextButton()?.nativeElement.focus());
  }

  protected load() {
    this.session.set(undefined);
    this.loadFailed.set(false);
    this.service.unit(this.lessonId === null ? undefined : Number(this.lessonId)).subscribe({
      next: (unit) => {
        this.title.set(unit.title ?? 'Zufällige Einheit');
        this.resetSentence();
        this.session.set(new PracticeSession(unit.sentences));
      },
      error: () => this.loadFailed.set(true),
    });
  }

  protected showTiles(sentenceId: number) {
    this.busy.set(true);
    this.service.tiles(sentenceId).subscribe({
      next: (tiles) => {
        this.busy.set(false);
        this.tiles.set(tiles);
      },
      error: (error) => this.failSentence(error, 'Die Kacheln konnten nicht geladen werden.'),
    });
  }

  protected toggleTile(index: number) {
    this.picked.update((picked) =>
      picked.includes(index) ? picked.filter((other) => other !== index) : [...picked, index],
    );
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
    this.service.accept(this.attemptId).subscribe({
      next: () => this.setAccepted(true),
      error: () => this.fail('Die Antwort konnte nicht gespeichert werden.'),
    });
  }

  protected undoAccept() {
    this.busy.set(true);
    this.service.undoAccept(this.attemptId).subscribe({
      next: () => this.setAccepted(false),
      error: () => this.fail('Das konnte nicht rückgängig gemacht werden.'),
    });
  }

  protected next() {
    if (this.busy()) {
      return;
    }
    this.session()?.next();
    this.resetSentence();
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
      .attempt({
        id: this.attemptId,
        sentenceId: sentence.id,
        answer,
        usedTiles: this.tiles() !== undefined,
        isRepeat: session.isRepeat(),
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

  private resetSentence() {
    this.attemptId = crypto.randomUUID();
    this.text.set('');
    this.tiles.set(undefined);
    this.picked.set([]);
    this.result.set(undefined);
    this.skipped.set(false);
    this.accepted.set(false);
  }

  /** 404 heißt: Der Satz wurde inzwischen gelöscht. Dann geht es mit dem nächsten weiter. */
  private failSentence(error: HttpErrorResponse, message: string) {
    if (error.status !== 404) {
      this.fail(message);
      return;
    }
    this.session()?.drop();
    this.resetSentence();
    this.fail('Dieser Satz wurde gelöscht.');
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
