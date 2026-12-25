import { describe, expect, it } from '@jest/globals';
import {
  allAuthors,
  shortAuthors,
  WorkAuthor,
  workAuthorUrl,
} from './workAuthors';

const author = (
  position: number,
  name: string,
  foreignAuthorId: string | null = null,
  authorId: number | null = null
): WorkAuthor => ({
  position,
  name,
  lastName: name.split(' ').pop() as string,
  foreignAuthorId,
  authorId,
});

const hayajneh = author(1, 'Thaier S. Hayajneh', 'A5059809226', 3);
const mohd = author(2, 'Bassam J. Mohd', 'A5012345678');
const unknown = author(3, 'K. Yousef');

describe('work authors (#88)', () => {
  it('shortens the list the way papers are cited', () => {
    expect(shortAuthors([hayajneh])).toBe('Hayajneh');
    expect(shortAuthors([hayajneh, mohd])).toBe('Hayajneh & Mohd');
    expect(shortAuthors([hayajneh, mohd, unknown])).toBe('Hayajneh et al.');
    expect(shortAuthors([hayajneh, mohd], true)).toBe('Hayajneh et al.');
    expect(shortAuthors([])).toBe('');
    expect(shortAuthors(null)).toBe('');
  });

  it('lists every name for the tooltip and marks a cut list', () => {
    expect(allAuthors([hayajneh, mohd])).toBe(
      'Thaier S. Hayajneh, Bassam J. Mohd'
    );
    expect(allAuthors([hayajneh], true)).toBe('Thaier S. Hayajneh, …');
    expect(allAuthors(undefined, true)).toBe('');
  });

  it('links library researchers to their page and others to Add New', () => {
    expect(workAuthorUrl(hayajneh)).toBe('/author/A5059809226');
    expect(workAuthorUrl(mohd)).toBe('/add/search?term=A5012345678');
    expect(workAuthorUrl(unknown)).toBeNull();
  });
});
