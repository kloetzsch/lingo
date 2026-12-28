import { CdkDrag, CdkDropList, moveItemInArray } from '@angular/cdk/drag-drop';
import {
  afterNextRender,
  Component,
  ElementRef,
  inject,
  Injector,
  input,
  model,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';

/** Antwort aus Wortkacheln: oben der Satz zum Umsortieren, unten der Vorrat. */
@Component({
  imports: [CdkDrag, CdkDropList, MatButtonModule],
  selector: 'app-tile-answer',
  styleUrl: './tile-answer.scss',
  templateUrl: './tile-answer.html',
})
export class TileAnswer {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  readonly tiles = input.required<string[]>();
  /** Kacheln im Satz als Index, damit gleiche Wörter unterscheidbar bleiben. */
  readonly picked = model.required<number[]>();

  constructor() {
    this.focusPoolFrom(0);
  }

  protected pick(tile: number) {
    this.picked.update((picked) => [...picked, tile]);
    this.focusPoolFrom(tile);
  }

  protected putBack(tile: number) {
    this.picked.update((picked) => picked.filter((other) => other !== tile));
    this.focusPoolFrom(tile);
  }

  protected move(from: number, to: number) {
    const picked = [...this.picked()];
    moveItemInArray(picked, from, to);
    this.picked.set(picked);
    // Das CDK hängt das Element beim Ziehen um; dabei geht der Fokus verloren.
    afterNextRender(() => this.focus('.sentence', to), { injector: this.injector });
  }

  /** Fokus auf die nächste freie Kachel; ist der Vorrat leer, auf das letzte Wort im Satz. */
  private focusPoolFrom(start: number) {
    afterNextRender(
      () => {
        const picked = this.picked();
        const free = this.tiles()
          .map((_, tile) => tile)
          .filter((tile) => !picked.includes(tile));
        const next = free.find((tile) => tile >= start) ?? free[0];
        if (next === undefined) {
          this.focus('.sentence', picked.length - 1);
        } else {
          this.focus('.pool', next);
        }
      },
      { injector: this.injector },
    );
  }

  private focus(area: '.sentence' | '.pool', index: number) {
    this.host.nativeElement.querySelectorAll<HTMLElement>(`${area} button`)[index]?.focus();
  }
}
