import { describe, expect, it, jest } from '@jest/globals';
import { cardAuthors, cardContent, titleSize, venueColor } from './cardDesign';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

const people = (...names: string[]) =>
  names.map((name, position) => ({ position, name, lastName: name }));

describe('venueColor', () => {
  it('is always the same for a venue', () => {
    expect(venueColor('Future Internet')).toBe(venueColor(' future internet'));
    expect(venueColor('Future Internet')).not.toBe(venueColor('IEEE Access'));
  });

  it('changes only the hue between venues', () => {
    ['arXiv', 'Sensors', 'Journal d’Analyse Mathématique'].forEach((venue) => {
      expect(venueColor(venue)).toMatch(/^oklch\(0\.42 0\.062 \d{1,3}\)$/);
    });
  });

  it('is grey without a venue', () => {
    expect(venueColor(null)).toBe('oklch(0.42 0.01 250)');
  });
});

describe('titleSize', () => {
  it('gets smaller as titles get longer', () => {
    const sizes = [10, 60, 100, 150, 209, 400].map((n) =>
      titleSize('x'.repeat(n))
    );

    expect(sizes).toEqual([1.7, 1.5, 1.3, 1.15, 1, 0.8]);
  });
});

describe('cardContent', () => {
  it('leaves out what does not fit', () => {
    expect([162, 101, 24].map(cardContent)).toEqual([
      'full',
      'title',
      'design',
    ]);
  });
});

describe('cardAuthors', () => {
  it('names up to three authors', () => {
    expect(cardAuthors(people('A', 'B', 'C'))).toBe('A, B, C');
    expect(cardAuthors(null)).toBe('');
  });

  it('shortens longer lists', () => {
    window.Scholarr = { isProduction: true } as typeof window.Scholarr;

    // Without loaded translations the key itself is returned
    expect(cardAuthors(people('A', 'B', 'C', 'D'))).toBe(
      'PaperCardAuthorsMore'
    );
    expect(cardAuthors(people('A', 'B', 'C'), true)).toBe('A, B et al.');
  });
});
