import { beforeAll, describe, expect, it, jest } from '@jest/globals';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { fetchTranslations } from 'Utilities/String/translate';
import researcherStats, { statsForCard } from './researcherStats';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

beforeAll(async () => {
  window.Scholarr = { isProduction: true } as typeof window.Scholarr;

  jest.mocked(createAjaxRequest).mockReturnValue({
    request: Promise.resolve({
      Strings: {
        CitationCountOne: '{count} citation',
        CitationCountMany: '{count} citations',
        HIndexCount: 'h-index {count}',
        I10IndexCount: 'i10-index {count}',
      },
    }),
  } as unknown as ReturnType<typeof createAjaxRequest>);

  await fetchTranslations();
});

const hayajneh = {
  citationCount: 5319,
  hIndex: 32,
  i10Index: 61,
  disambiguation: 'Fordham University',
};
const everything = {
  showResearcherCitations: true,
  showResearcherHIndex: true,
  showResearcherI10Index: true,
  showResearcherInstitution: true,
};
const texts = (...args: Parameters<typeof researcherStats>) =>
  researcherStats(...args).map((stat) => stat.text);

describe('researcherStats', () => {
  it('shows what is switched on, in a fixed order', () => {
    expect(texts(hayajneh, everything)).toEqual([
      `${(5319).toLocaleString()} citations`,
      'h-index 32',
      'i10-index 61',
      'Fordham University',
    ]);
    expect(texts(hayajneh, { showResearcherHIndex: true })).toEqual([
      'h-index 32',
    ]);
    expect(texts(hayajneh, {})).toEqual([]);
  });

  it('shows nothing before the first refresh, but does show a real 0', () => {
    expect(texts({}, everything)).toEqual([]);
    expect(texts({ citationCount: null, hIndex: null }, everything)).toEqual(
      []
    );
    expect(texts({ citationCount: 0, hIndex: 0 }, everything)).toEqual([
      '0 citations',
      'h-index 0',
    ]);
  });

  it('says one citation', () => {
    expect(texts({ citationCount: 1 }, everything)).toEqual(['1 citation']);
  });

  it('adds the stat a card is sorted by', () => {
    const options = { showResearcherCitations: true };

    expect(texts({ hIndex: 32, i10Index: 61 }, statsForCard(options))).toEqual(
      []
    );
    expect(
      texts({ hIndex: 32, i10Index: 61 }, statsForCard(options, 'hIndex'))
    ).toEqual(['h-index 32']);
    expect(statsForCard(options, 'sortName')).toEqual({
      showResearcherCitations: true,
      showResearcherHIndex: false,
      showResearcherI10Index: false,
      showResearcherInstitution: false,
    });
  });
});
