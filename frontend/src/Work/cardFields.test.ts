import { beforeAll, describe, expect, it, jest } from '@jest/globals';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { fetchTranslations } from 'Utilities/String/translate';
import cardFields, { CardWork, fieldsForCard } from './cardFields';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

beforeAll(async () => {
  window.Scholarr = { isProduction: true } as typeof window.Scholarr;

  jest.mocked(createAjaxRequest).mockReturnValue({
    request: Promise.resolve({
      Strings: {
        CitationCountOne: '{count} citation',
        CitationCountMany: '{count} citations',
        VersionTypeAccepted: 'Accepted manuscript',
      },
    }),
  } as unknown as ReturnType<typeof createAjaxRequest>);

  await fetchTranslations();
});

const everything = {
  showVenue: true,
  showCitations: true,
  showVersion: true,
  showDoi: true,
};
const paper: CardWork = {
  venueName: 'Future Internet',
  releaseDate: '2026-01-01T00:00:00Z',
  citationCount: 12,
  versionType: 'accepted',
  doi: '10.3390/fi17120554',
};
const texts = (...args: Parameters<typeof cardFields>) =>
  cardFields(...args).map((field) => field.text);

describe('cardFields', () => {
  it('shows what is switched on, in a fixed order', () => {
    expect(texts(paper, everything)).toEqual([
      'Future Internet, 2026',
      '12 citations',
      'Accepted manuscript',
      '10.3390/fi17120554',
    ]);
    expect(texts(paper, { showCitations: true })).toEqual(['12 citations']);
    expect(texts(paper, {})).toEqual([]);
  });

  it('links the DOI', () => {
    expect(cardFields(paper, { showDoi: true })[0].url).toBe(
      'https://doi.org/10.3390/fi17120554'
    );
  });

  it('leaves out what is not known', () => {
    expect(texts({ versionType: 'unknown' }, everything)).toEqual([
      '0 citations',
    ]);
    expect(texts({ releaseDate: '2026-05-01' }, { showVenue: true })).toEqual([
      '2026',
    ]);
    expect(texts({ venueName: 'arXiv' }, { showVenue: true })).toEqual([
      'arXiv',
    ]);
  });

  it('adds the field a card is sorted by', () => {
    expect(texts(paper, fieldsForCard({}, 'citationCount'))).toEqual([
      '12 citations',
    ]);
    expect(texts(paper, fieldsForCard({}, 'title'))).toEqual([]);
  });
});
