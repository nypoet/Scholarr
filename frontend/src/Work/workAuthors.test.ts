import { describe, expect, it } from '@jest/globals';
import {
  allAuthors,
  hasMonitoredResearcher,
  homeOptions,
  isWorkOf,
  shortAuthors,
  WorkAuthor,
  workAuthorUrl,
} from './workAuthors';

const researcher = (
  position: number,
  name: string,
  foreignResearcherId: string | null = null,
  researcherId: number | null = null
): WorkAuthor => ({
  position,
  name,
  lastName: name.split(' ').pop() as string,
  foreignResearcherId,
  researcherId,
});

const hayajneh = researcher(1, 'Thaier S. Hayajneh', 'A5059809226', 3);
const mohd = researcher(2, 'Bassam J. Mohd', 'A5012345678');
const unknown = researcher(3, 'K. Yousef');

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
    expect(workAuthorUrl(hayajneh)).toBe('/researcher/A5059809226');
    expect(workAuthorUrl(mohd)).toBe('/add/search?term=A5012345678');
    expect(workAuthorUrl(unknown)).toBeNull();
  });

  it('puts a work under its home researcher and every researcher it lists (#90)', () => {
    const work = { researcherId: 3, authors: [mohd, hayajneh, unknown] };

    expect(isWorkOf(work, { id: 3, foreignResearcherId: 'A5059809226' })).toBe(
      true
    );
    expect(isWorkOf(work, { id: 9, foreignResearcherId: 'A5012345678' })).toBe(
      true
    );
    expect(isWorkOf(work, { id: 4, foreignResearcherId: 'A1' })).toBe(false);
    expect(isWorkOf(work, { id: 4 })).toBe(false);
    expect(isWorkOf({ researcherId: 3 }, { id: 3 })).toBe(true);
  });

  it('offers the library researchers a work can be filed under (#91)', () => {
    const researcher = (id: number, foreignResearcherId: string) => ({
      id,
      foreignResearcherId,
      researcherName: `Researcher ${id}`,
    });
    const library = [
      researcher(1, 'A1'),
      researcher(2, 'A5012345678'),
      researcher(3, 'A5059809226'),
    ];
    const keys = (researcherId: number, authors: WorkAuthor[] | null) =>
      homeOptions({ researcherId, authors }, library).map(({ key }) => key);

    expect(keys(2, [hayajneh, mohd, unknown])).toEqual([3, 2]);
    expect(keys(1, [hayajneh, unknown])).toEqual([1, 3]);
    expect(keys(3, [hayajneh, unknown])).toEqual([3]);
    expect(keys(3, null)).toEqual([3]);
    expect(homeOptions({ researcherId: 1 }, library)).toEqual([
      { key: 1, value: 'Researcher 1' },
    ]);
  });

  it('knows whether any library researcher of a work is monitored (#92)', () => {
    const authors = [mohd, hayajneh, unknown];
    const off = { monitored: false };
    const none = new Set<string>();

    expect(hasMonitoredResearcher(authors, { monitored: true }, none)).toBe(
      true
    );
    expect(hasMonitoredResearcher(authors, off, new Set(['A5012345678']))).toBe(
      true
    );
    expect(hasMonitoredResearcher(authors, off, new Set(['A1']))).toBe(false);
    expect(hasMonitoredResearcher(null, undefined, none)).toBe(false);
  });
});
