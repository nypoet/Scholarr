import { describe, expect, it } from '@jest/globals';
import headerTitleSize from './headerTitleSize';

describe('headerTitleSize', () => {
  it('keeps short titles and names large', () => {
    expect(headerTitleSize('Thaier S. Hayajneh')).toBe('large');
    expect(headerTitleSize('')).toBe('large');
  });

  it('shrinks long paper titles so they fit in three lines', () => {
    expect(
      headerTitleSize(
        'Protecting the Whisper: A Security Assessment of Amazon CodeWhisperer'
      )
    ).toBe('medium');
    expect(
      headerTitleSize(
        'WiFi CSI-Driven Biometric Authentication for Human Identification and Re-Identification in Smart Environments'
      )
    ).toBe('small');
  });
});
