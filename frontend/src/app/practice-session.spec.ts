import { PracticeSession } from './practice-session';

describe('PracticeSession', () => {
  const a = { id: 1, source: 'a', isNew: false };
  const b = { id: 2, source: 'b', isNew: false };

  it('wiederholt falsche Sätze, bis sie richtig sind', () => {
    const session = new PracticeSession([a, b]);
    session.record(false);
    session.next();
    session.record(true);
    session.next();
    expect(session.current()).toBe(a);
    expect(session.isRepeat()).toBe(true);
    expect(session.repeatsLeft()).toBe(1);
    session.record(false);
    session.next();
    expect(session.current()).toBe(a);
    session.record(true);
    session.next();
    expect(session.current()).toBeUndefined();
    expect(session.firstTryCorrect()).toBe(1);
    expect(session.wrong()).toEqual([a]);
  });

  it('übernimmt ein nachträglich anerkanntes Ergebnis', () => {
    const session = new PracticeSession([a]);
    session.record(false);
    session.record(true);
    session.next();
    expect(session.current()).toBeUndefined();
    expect(session.firstTryCorrect()).toBe(1);
    expect(session.wrong()).toEqual([]);
  });

  it('zählt Position und offene Wiederholungen', () => {
    const session = new PracticeSession([a, b]);
    expect([session.position(), session.total()]).toEqual([1, 2]);
    session.record(false);
    session.next();
    expect(session.position()).toBe(2);
    session.record(false);
    session.next();
    expect(session.repeatsLeft()).toBe(2);
    session.record(true);
    session.next();
    expect(session.repeatsLeft()).toBe(1);
  });

  it('nimmt einen gelöschten Satz aus dem ersten Durchgang', () => {
    const session = new PracticeSession([a, b]);
    session.drop();
    expect(session.current()).toBe(b);
    expect([session.position(), session.total()]).toEqual([1, 1]);
    session.record(true);
    session.next();
    expect(session.current()).toBeUndefined();
    expect(session.firstTryCorrect()).toBe(1);
  });

  it('nimmt einen gelöschten Satz aus den Wiederholungen', () => {
    const session = new PracticeSession([a, b]);
    session.record(false);
    session.next();
    session.record(false);
    session.next();
    session.drop();
    expect(session.current()).toBe(b);
    expect(session.isRepeat()).toBe(true);
    expect(session.repeatsLeft()).toBe(1);
    session.record(true);
    session.next();
    expect([session.firstTryCorrect(), session.total()]).toEqual([0, 1]);
    expect(session.wrong()).toEqual([b]);
  });

  it('ist ohne Sätze sofort fertig', () => {
    expect(new PracticeSession([]).current()).toBeUndefined();
  });
});
