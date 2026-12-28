import { describe, expect, it, jest } from '@jest/globals';
import { getFileName } from './exportWorks';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

describe('getFileName', () => {
  it('names the file of one paper after its citation key', () => {
    expect(getFileName('[{ "id": "a2018",\n "citation-key": "a2018" }]', 'json')).toBe('a2018.json');
    expect(getFileName('@article{a2018,\n  title = {{A}},\n}\n', 'bib')).toBe('a2018.bib');
  });

  it('gives other files one name', () => {
    expect(getFileName('[{ "citation-key": "a2018" }, { "citation-key": "b2019" }]', 'json')).toBe('scholarr.json');
    expect(getFileName('@article{a2018,\n}\n\n@misc{b2019,\n}\n', 'bib')).toBe('scholarr.bib');
    expect(getFileName('[]', 'json')).toBe('scholarr.json');
    expect(getFileName('', 'bib')).toBe('scholarr.bib');
  });
});
