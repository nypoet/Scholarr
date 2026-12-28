import { describe, expect, it, jest } from '@jest/globals';
import { getFileName } from './exportWorks';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

describe('getFileName', () => {
  it('names the file of one paper after its citation key', () => {
    expect(getFileName([{ 'citation-key': 'lonzettaSecurityVulnerabilitiesBluetooth2018' }])).toBe('lonzettaSecurityVulnerabilitiesBluetooth2018.json');
  });

  it('gives other files one name', () => {
    expect(getFileName([{ 'citation-key': 'a2018' }, { 'citation-key': 'b2019' }])).toBe('scholarr.json');
    expect(getFileName([{ id: 'W1' }])).toBe('scholarr.json');
    expect(getFileName([])).toBe('scholarr.json');
  });
});
