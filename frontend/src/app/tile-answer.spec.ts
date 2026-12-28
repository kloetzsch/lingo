import { CdkDragDrop, CdkDropList } from '@angular/cdk/drag-drop';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { TileAnswer } from './tile-answer';

describe('TileAnswer', () => {
  let fixture: ComponentFixture<TileAnswer>;
  let element: HTMLElement;

  beforeEach(async () => {
    fixture = TestBed.createComponent(TileAnswer);
    fixture.componentRef.setInput('tiles', ['de', 'en', 'man', 'de', 'vrouw']);
    fixture.componentRef.setInput('picked', []);
    element = fixture.nativeElement;
    document.body.append(element);
    await fixture.whenStable();
  });

  afterEach(() => element.remove());

  const sentence = () => [...element.querySelectorAll<HTMLButtonElement>('.sentence button')];
  const pool = () => [...element.querySelectorAll<HTMLButtonElement>('.pool button')];
  const words = () => sentence().map((button) => button.textContent?.trim());
  const hidden = () => pool().map((button) => button.style.visibility === 'hidden');
  const picked = () => fixture.componentInstance.picked();

  async function click(button: HTMLButtonElement) {
    button.click();
    await fixture.whenStable();
  }

  async function pick(...indexes: number[]) {
    for (const index of indexes) {
      await click(pool()[index]);
    }
  }

  /** jsdom kennt kein Layout; deshalb wird das Ablegen direkt gemeldet. */
  async function drop(previousIndex: number, currentIndex: number) {
    const list = fixture.debugElement.query(By.directive(CdkDropList)).injector.get(CdkDropList);
    list.dropped.emit({ previousIndex, currentIndex } as CdkDragDrop<unknown>);
    await fixture.whenStable();
  }

  it('hängt angetippte Wörter an und lässt eine Lücke', async () => {
    await pick(2, 0);
    expect(words()).toEqual(['man', 'de']);
    expect(hidden()).toEqual([true, false, true, false, false]);
  });

  it('legt ein Wort aus dem Satz zurück', async () => {
    await pick(0, 2, 3);
    await click(sentence()[0]);
    expect(words()).toEqual(['man', 'de']);
    expect(picked()).toEqual([2, 3]);
    expect(hidden()).toEqual([false, false, true, true, false]);
  });

  it('sortiert per Ziehen um', async () => {
    await pick(0, 2, 3);
    await drop(2, 0);
    expect(picked()).toEqual([3, 0, 2]);
    expect(words()).toEqual(['de', 'de', 'man']);
  });

  it('lässt die Reihenfolge beim Ablegen an gleicher Stelle', async () => {
    await pick(0, 2);
    await drop(1, 1);
    expect(picked()).toEqual([0, 2]);
  });

  it('hält den Fokus auf einer sichtbaren Kachel', async () => {
    expect(document.activeElement).toBe(pool()[0]);
    await pick(0);
    expect(document.activeElement).toBe(pool()[1]);
    await click(sentence()[0]);
    expect(document.activeElement).toBe(pool()[0]);
    await pick(4);
    expect(document.activeElement).toBe(pool()[0]);
    await pick(0, 1, 2, 3);
    expect(document.activeElement).toBe(sentence()[4]);
  });

  it('setzt den Fokus nach dem Ziehen auf das verschobene Wort', async () => {
    await pick(0, 2, 3);
    await drop(2, 0);
    expect(document.activeElement).toBe(sentence()[0]);
  });
});
