import { describe, expect, it } from '@jest/globals';
import fs from 'fs';
import path from 'path';

function files(folder) {
  return fs.readdirSync(folder, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(folder, entry.name);

    return entry.isDirectory() ? files(full) : full;
  });
}

// The overview options of the Works page used to be those of the Researchers page (#51)
describe('Works page options', () => {
  it('are its own, not those of the Researchers page', () => {
    const wrong = files(__dirname)
      .filter((file) => file.endsWith('.js') && file !== __filename)
      .filter((file) => (/researcherIndex\b|setResearcher\w+Option/).test(fs.readFileSync(file, 'utf8')));

    expect(wrong).toEqual([]);
  });
});
