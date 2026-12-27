import { beforeAll, describe, expect, it, jest } from '@jest/globals';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import translate, { fetchTranslations } from './translate';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

const strings: Record<string, string> = {
  AddNewResearcher: 'Add New Researcher',
  CountResearchersSelected: '{selectedCount} researcher(s) selected',
  WorkGrabbedHistoryTooltip:
    'Work grabbed from {indexer} and sent to {downloadClient}',
  SelectedCountResearchersSelectedInterp: '{0} Researcher(s) Selected',
  WorkIsDownloadingInterp: 'Work is downloading - {0}% {1}',
  NotificationsSettingsUpdateMapPathsToHelpText:
    '{serviceName} path, used when {serviceName} sees paths differently from {appName}',
};

beforeAll(async () => {
  window.Scholarr = { isProduction: true } as typeof window.Scholarr;

  jest.mocked(createAjaxRequest).mockReturnValue({
    request: Promise.resolve({ Strings: strings }),
  } as unknown as ReturnType<typeof createAjaxRequest>);

  expect(await fetchTranslations()).toBe(true);
});

describe('translate', () => {
  it('returns the string for a key', () => {
    expect(translate('AddNewAuthor')).toBe('Add New Researcher');
  });

  it('returns the key when there is no string', () => {
    expect(translate('NoSuchKey')).toBe('NoSuchKey');
  });

  it('fills in named tokens', () => {
    expect(translate('CountAuthorsSelected', { selectedCount: 3 })).toBe(
      '3 researcher(s) selected'
    );
    expect(
      translate('WorkGrabbedHistoryTooltip', {
        indexer: 'arXiv',
        downloadClient: 'Direct',
      })
    ).toBe('Work grabbed from arXiv and sent to Direct');
  });

  it('fills in numbered tokens in the order given', () => {
    expect(translate('SelectedCountAuthorsSelectedInterp', { count: 2 })).toBe(
      '2 Researcher(s) Selected'
    );
    expect(
      translate('BookIsDownloadingInterp', {
        progress: 40,
        estimate: 'about a minute',
      })
    ).toBe('Work is downloading - 40% about a minute');
  });

  it('always fills in the app name and repeats tokens', () => {
    expect(
      translate('NotificationsSettingsUpdateMapPathsToHelpText', {
        serviceName: 'Plex',
      })
    ).toBe('Plex path, used when Plex sees paths differently from Scholarr');
  });

  it('leaves tokens it was not given', () => {
    expect(translate('WorkGrabbedHistoryTooltip', { indexer: 'arXiv' })).toBe(
      'Work grabbed from arXiv and sent to {downloadClient}'
    );
  });
});
