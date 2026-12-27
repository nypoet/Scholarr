import { describe, expect, it } from '@jest/globals';
import fs from 'fs';
import path from 'path';

// Calibre, tag writing and Retag did nothing for PDFs: the UI lost them in #57 and the backend in
// #60. This keeps the controls from coming back.
const REMOVED_KEYS = [
  'CalibreMetadata',
  'SendMetadataToCalibre',
  'UpdateCoversHelpText',
  'EmbedMetadataHelpText',
  'AudioFileMetadata',
  'WriteAudioTags',
  'WriteAudioTagsScrub',
  'CalibreSettings',
  'UseCalibreContentServer',
  'IsCalibreLibraryHelpText',
  'PreviewRetag',
  'WriteMetadataTags',
  'OnWorkRetagHelpText',
  'OnWorkTagUpdate',
];

function sourceFiles(dir: string): string[] {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(dir, entry.name);

    if (entry.isDirectory()) {
      return sourceFiles(full);
    }

    return /\.(js|ts|tsx)$/.test(entry.name) && !/\.test\./.test(entry.name)
      ? [full]
      : [];
  });
}

const sources = sourceFiles(path.join(__dirname, '../..')).map((file) => ({
  file,
  text: fs.readFileSync(file, 'utf8'),
}));

describe('removed Calibre, audio-tag and Retag controls', () => {
  it.each(REMOVED_KEYS)('%s is not shown anywhere', (key) => {
    const users = sources
      .filter(({ text }) => text.includes(`translate('${key}'`))
      .map(({ file }) => path.relative(__dirname, file));

    expect(users).toEqual([]);
  });

  it('offers no retag trigger, retag command or Calibre root folder field', () => {
    const users = sources
      .filter(({ text }) =>
        /name="(onWorkRetag|isCalibreLibrary)"|RETAG_(FILES|RESEARCHER)/.test(
          text
        )
      )
      .map(({ file }) => path.relative(__dirname, file));

    expect(users).toEqual([]);
  });
});
