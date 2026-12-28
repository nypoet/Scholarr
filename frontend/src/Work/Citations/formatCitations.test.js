import { describe, expect, it } from '@jest/globals';
import CSL from 'citeproc';
import fs from 'fs';
import path from 'path';
import formatCitations from './formatCitations';

const read = (name) => fs.readFileSync(path.join(__dirname, 'csl', name), 'utf8');
const locale = read('locales-en-US.xml');
const format = (items, style) => formatCitations(CSL, items, read(`${style}.csl`), locale);

const bluetooth = {
  id: 'lonzettaSecurityVulnerabilitiesBluetooth2018',
  type: 'article-journal',
  title: 'Security Vulnerabilities in Bluetooth Technology as Used in IoT',
  author: [{ family: 'Lonzetta', given: 'Angela M.' }, { family: 'Hayajneh', given: 'Thaier S.' }],
  issued: { 'date-parts': [[2018, 7, 19]] },
  'container-title': 'Journal of Sensor and Actuator Networks',
  volume: '7',
  issue: '3',
  page: '28',
  DOI: '10.3390/jsan7030028'
};

const other = { ...bluetooth, id: 'abed2022', title: 'Runtime Trojan Detection', author: [{ family: 'Abed', given: 'Sa\'ed' }] };

describe('formatCitations', () => {
  it.each([
    ['apa', 'Lonzetta, A. M., & Hayajneh, T. S. (2018). Security Vulnerabilities in Bluetooth Technology as Used in IoT. Journal of Sensor and Actuator Networks, 7(3), 28. https://doi.org/10.3390/jsan7030028'],
    ['modern-language-association', 'Lonzetta, Angela M., and Thaier S. Hayajneh. “Security Vulnerabilities in Bluetooth Technology as Used in IoT.” Journal of Sensor and Actuator Networks, vol. 7, no. 3, July 2018, p. 28, https://doi.org/10.3390/jsan7030028.'],
    ['chicago-author-date', 'Lonzetta, Angela M., and Thaier S. Hayajneh. 2018. “Security Vulnerabilities in Bluetooth Technology as Used in IoT.” Journal of Sensor and Actuator Networks 7 (3): 28. https://doi.org/10.3390/jsan7030028.'],
    ['chicago-notes-bibliography', 'Lonzetta, Angela M., and Thaier S. Hayajneh. “Security Vulnerabilities in Bluetooth Technology as Used in IoT.” Journal of Sensor and Actuator Networks 7, no. 3 (2018): 28. https://doi.org/10.3390/jsan7030028.'],
    ['ieee', 'A. M. Lonzetta and T. S. Hayajneh, “Security Vulnerabilities in Bluetooth Technology as Used in IoT,” Journal of Sensor and Actuator Networks, vol. 7, no. 3, p. 28, Jul. 2018, doi: 10.3390/jsan7030028.']
  ])('writes a paper in %s', (style, expected) => {
    expect(format([bluetooth], style).text).toBe(expected);
  });

  it('keeps the italics', () => {
    expect(format([bluetooth], 'apa').html).toContain('<i>Journal of Sensor and Actuator Networks</i>');
  });

  it('sorts a list as the style asks', () => {
    expect(format([bluetooth, other], 'apa').text.split('\n').map((line) => line.slice(0, 4))).toEqual(['Abed', 'Lonz']);
  });

  it('keeps a last name of several words together', () => {
    const author = [{ family: 'de Gier', given: 'Jan' }];

    expect(format([{ ...bluetooth, author }], 'chicago-notes-bibliography').text).toMatch(/^de Gier, Jan\./);
  });

  it('numbers a list in IEEE', () => {
    expect(format([bluetooth, other], 'ieee').text.split('\n').map((line) => line.slice(0, 8))).toEqual(['[1] A. M', '[2] S. A']);
  });

  it('lets no other HTML through', () => {
    const title = '<img src=x onerror=alert(1)> <a href="javascript:alert(1)">R&D</a> &lt;script&gt; <i onclick="x">E. coli</i> H<sub>2</sub>O';
    const { html } = format([{ ...bluetooth, title }], 'apa');

    expect(html.match(/<[^>]*>/g).filter((tag) => !(/^<\/?(p|i|b|sub|sup)>$/).test(tag))).toEqual([]);
    expect(html).toContain('H<sub>2</sub>O');
  });
});
