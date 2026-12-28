import { LESSON_PROMPT } from './lesson-prompt';

describe('LESSON_PROMPT', () => {
  it('zeigt gültiges JSON mit kurzen, mittleren und langen Sätzen', () => {
    const example = JSON.parse(LESSON_PROMPT.slice(LESSON_PROMPT.indexOf('{')));
    const sentences: { de: string; nl: string[] }[] = example.sentences;
    const lengths = sentences.map(({ de }) => de.split(' ').length);
    expect(lengths.some((length) => length <= 6)).toBe(true);
    expect(lengths.some((length) => length >= 7 && length <= 12)).toBe(true);
    expect(lengths.some((length) => length >= 13)).toBe(true);
    expect(sentences.some(({ de }) => de.endsWith('?'))).toBe(true);
    expect(sentences.every(({ nl }) => nl.length > 0)).toBe(true);
    expect(LESSON_PROMPT).toContain('Thema: [THEMA]');
  });

  it('macht im Beispiel die verlangten Varianten we und wij vor', () => {
    const example = LESSON_PROMPT.slice(LESSON_PROMPT.indexOf('{'));
    expect(example).toMatch(/\bwe\b/);
    expect(example).toMatch(/\bwij\b/);
  });
});
