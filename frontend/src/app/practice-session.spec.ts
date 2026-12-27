import { PracticeSession } from './practice-session';

describe('PracticeSession', () => {
  const a = { id: 1, source: 'a' };
  const b = { id: 2, source: 'b' };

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
    expect([session.position(), session.total]).toEqual([1, 2]);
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

  it('ist ohne Sätze sofort fertig', () => {
    expect(new PracticeSession([]).current()).toBeUndefined();
  });
});
