import { beforeAll, describe, expect, it, jest } from '@jest/globals';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { fetchTranslations } from 'Utilities/String/translate';
import {
  arxivUrl,
  citationCount,
  doiUrl,
  openAccess,
  workTypeName,
} from './paperFields';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

beforeAll(async () => {
  window.Scholarr = { isProduction: true } as typeof window.Scholarr;

  jest.mocked(createAjaxRequest).mockReturnValue({
    request: Promise.resolve({
      Strings: {
        WorkTypeConferencePaper: 'Conference paper',
        WorkTypeBookChapter: 'Book chapter',
        OpenAccessGreen: 'Open access: green',
        ClosedAccess: 'Closed access',
        CitationCountOne: '{count} citation',
        CitationCountMany: '{count} citations',
      },
    }),
  } as unknown as ReturnType<typeof createAjaxRequest>);

  await fetchTranslations();
});

describe('paper fields', () => {
  it('links DOIs and arXiv IDs, and nothing when missing', () => {
    expect(doiUrl('10.3390/fi17120554')).toBe(
      'https://doi.org/10.3390/fi17120554'
    );
    expect(arxivUrl('math/0409186')).toBe('https://arxiv.org/abs/math/0409186');
    expect(doiUrl(null)).toBeNull();
    expect(arxivUrl('')).toBeNull();
  });

  it('shows readable work types and the code for unknown ones', () => {
    expect(workTypeName('conference-paper')).toBe('Conference paper');
    expect(workTypeName('book-chapter')).toBe('Book chapter');
    expect(workTypeName('libguides')).toBe('libguides');
    expect(workTypeName(undefined)).toBeNull();
  });

  it('labels open-access statuses and ignores unknown ones', () => {
    expect(openAccess('green')).toEqual({
      status: 'green',
      label: 'Open access: green',
    });
    expect(openAccess('closed')).toEqual({
      status: 'closed',
      label: 'Closed access',
    });
    expect(openAccess('platinum')).toBeNull();
    expect(openAccess(null)).toBeNull();
  });

  it('counts citations with a singular and thousands separators', () => {
    expect(citationCount(1)).toBe('1 citation');
    expect(citationCount(0)).toBe('0 citations');
    expect(citationCount(1070)).toBe(`${(1070).toLocaleString()} citations`);
  });
});
