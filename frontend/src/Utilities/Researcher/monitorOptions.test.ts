import { beforeAll, describe, expect, it, jest } from '@jest/globals';
import fs from 'fs';
import path from 'path';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { fetchTranslations } from 'Utilities/String/translate';
import importListMonitorOptions from './importListMonitorOptions';
import monitorNewItemsOptions from './monitorNewItemsOptions';
import monitorOptions from './monitorOptions';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

// The real English strings, as the app serves them (#55)
const strings: Record<string, string> = JSON.parse(
  fs
    .readFileSync(
      path.join(
        __dirname,
        '../../../../src/Scholarr.Core/Localization/Core/en.json'
      ),
      'utf8'
    )
    .replace(new RegExp(`^${String.fromCharCode(0xfeff)}`), '')
);

beforeAll(async () => {
  window.Scholarr = { isProduction: true } as typeof window.Scholarr;

  jest.mocked(createAjaxRequest).mockReturnValue({
    request: Promise.resolve({ Strings: strings }),
  } as unknown as ReturnType<typeof createAjaxRequest>);

  expect(await fetchTranslations()).toBe(true);
});

const lists = {
  monitorOptions,
  monitorNewItemsOptions,
  importListMonitorOptions,
};

describe('monitor options', () => {
  it.each(Object.entries(lists))(
    '%s show translated work wording',
    (_name, options) => {
      for (const option of options) {
        // A missing key would show the key itself
        expect(Object.values(strings)).toContain(option.value);
        expect(option.value).not.toMatch(/\b(works?|researchers?)\b/i);
      }
    }
  );

  it('keep the keys the API and saved settings use', () => {
    expect(monitorOptions.map((o) => o.key)).toEqual([
      'all',
      'future',
      'missing',
      'existing',
      'first',
      'latest',
      'none',
    ]);
    expect(monitorNewItemsOptions.map((o) => o.key)).toEqual([
      'all',
      'none',
      'new',
    ]);
    expect(importListMonitorOptions.map((o) => o.key)).toEqual([
      'none',
      'specificWork',
      'entireResearcher',
    ]);
  });

  it('read the descriptions that match what each option does', () => {
    expect(strings.DataExistingWorks).toBe('Monitor works that have files');
    expect(strings.DataLatestWork).toBe('Monitor only the most recent work');
    expect(strings.OnlyThisWork).toBe('Only This Work');
  });
});
