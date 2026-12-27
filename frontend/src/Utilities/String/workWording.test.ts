import { describe, expect, it } from '@jest/globals';
import fs from 'fs';
import path from 'path';

// The real English strings, as the app serves them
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

// Keys that replaced hard-coded Readarr text on researcher and work pages and settings (#56, #58)
const keys = [
  'CannotToggleMonitoredResearcherUnmonitored',
  'DeleteWorkFilesCount',
  'DeleteWorkFilesHelpText',
  'DeleteResearcherFolder',
  'DeleteResearcherFolderHelpText',
  'WorkFilesTotalingOne',
  'WorkFilesTotalingMany',
  'DeleteSelectedWorksMessage',
  'DeleteSelectedWorksAndFilesMessage',
  'DeleteSelectedResearchersMessage',
  'DeleteSelectedResearchersAndContentsMessage',
  'WorkFileCountOne',
  'WorkFileCountMany',
  'WorkCountNone',
  'WorkCountOne',
  'WorkCountMany',
  'MoveResearcherFoldersQuestion',
  'MoveResearcherFilesQuestion',
  'AllResearchersHiddenByFilter',
  'AllWorksHiddenByFilter',
  'NoResearchersFoundHelpText',
  'NoWorksFoundHelpText',
  'UnableToLoadWorkSearchResults',
  'NoWorkFilesFoundInFolder',
  'AllFilesMatchedToKnownWorks',
  'NoWorkFilesToManage',
  'OrganizeResearchersTip',
  'OrganizeSelectedResearchersMessage',
  'FailedToLoadResearchersFromApi',
  'FailedToLoadWorksFromApi',
  'UnableToLoadVersions',
  'Topics',
  'DefaultDelayProfileHelpText',
  'PublicationDate',
];

describe('researcher and work page wording', () => {
  it.each(keys)('%s exists and uses Scholarr terms', (key) => {
    expect(strings[key]).toBeDefined();
    expect(strings[key]).not.toMatch(
      /\b(works?|researchers?|versions?|genres?)\b/i
    );
  });

  it('fills in counts and sizes', () => {
    expect(strings.WorkFilesTotalingMany).toContain('{count}');
    expect(strings.WorkFilesTotalingMany).toContain('{size}');
    expect(strings.MoveResearcherFilesQuestion).toContain('{originalPath}');
    expect(strings.MoveResearcherFilesQuestion).toContain('{destinationPath}');
  });
});
