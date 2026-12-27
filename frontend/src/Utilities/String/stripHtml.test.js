import { beforeAll, describe, expect, it } from '@jest/globals';
import stripHtml from './stripHtml';

describe('stripHtml', () => {
  beforeAll(() => {
    // Enough of a browser for text without tags
    global.DOMParser ??= class {
      parseFromString(text) {
        return { body: { textContent: text } };
      }
    };
  });

  it('keeps numbers whole', () => {
    expect(stripHtml('F1 fell from 98.56% on 18,650 emails.')).toBe('F1 fell from 98.56% on 18,650 emails.');
  });

  it('adds a missing space after a sentence', () => {
    expect(stripHtml('One.Two')).toBe('One. Two');
  });
});
