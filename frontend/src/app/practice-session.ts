import { computed, signal } from '@angular/core';
import { UnitSentence } from './practice.service';

/** Ablauf einer Einheit: erst alle Sätze, dann die falschen, bis sie richtig sind. */
export class PracticeSession {
  readonly total: number;

  private readonly index = signal(0);
  private readonly repeats = signal<UnitSentence[]>([]);
  private readonly failed = signal<UnitSentence[]>([]);
  private result: boolean | undefined;

  readonly isRepeat = computed(() => this.index() >= this.total);
  readonly current = computed<UnitSentence | undefined>(() =>
    this.isRepeat() ? this.repeats()[0] : this.sentences[this.index()],
  );
  readonly position = computed(() => Math.min(this.index() + 1, this.total));
  /** Offene Wiederholungen einschließlich der aktuellen. */
  readonly repeatsLeft = computed(() => this.repeats().length);
  /** Sätze, die im ersten Versuch falsch waren. */
  readonly wrong = this.failed.asReadonly();
  readonly firstTryCorrect = computed(
    () => Math.min(this.index(), this.total) - this.failed().length,
  );

  constructor(private readonly sentences: UnitSentence[]) {
    this.total = sentences.length;
  }

  /** Merkt das Ergebnis des aktuellen Satzes; bis `next` lässt es sich überschreiben. */
  record(correct: boolean) {
    this.result = correct;
  }

  next() {
    const sentence = this.current();
    if (!sentence || this.result === undefined) {
      return;
    }
    const correct = this.result;
    this.result = undefined;
    if (this.isRepeat()) {
      this.repeats.update(([, ...others]) => (correct ? others : [...others, sentence]));
      return;
    }
    if (!correct) {
      this.repeats.update((repeats) => [...repeats, sentence]);
      this.failed.update((failed) => [...failed, sentence]);
    }
    this.index.update((index) => index + 1);
  }
}
