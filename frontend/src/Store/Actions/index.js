import * as app from './appActions';
import * as blocklist from './blocklistActions';
import * as calendar from './calendarActions';
import * as captcha from './captchaActions';
import * as collections from './collectionActions';
import * as commands from './commandActions';
import * as customFilters from './customFilterActions';
import * as history from './historyActions';
import * as interactiveImportActions from './interactiveImportActions';
import * as monitoring from './monitoringActions';
import * as oAuth from './oAuthActions';
import * as organizePreview from './organizePreviewActions';
import * as paths from './pathActions';
import * as providerOptions from './providerOptionActions';
import * as queue from './queueActions';
import * as releases from './releaseActions';
import * as researcher from './researcherActions';
import * as researcherDetails from './researcherDetailsActions';
import * as researcherHistory from './researcherHistoryActions';
import * as researcherIndex from './researcherIndexActions';
import * as search from './searchActions';
import * as settings from './settingsActions';
import * as system from './systemActions';
import * as tags from './tagActions';
import * as versions from './versionActions';
import * as wanted from './wantedActions';
import * as works from './workActions';
import * as workFiles from './workFileActions';
import * as workHistory from './workHistoryActions';
import * as workIndex from './workIndexActions';

export default [
  app,
  researcher,
  researcherDetails,
  researcherHistory,
  researcherIndex,
  blocklist,
  workFiles,
  workHistory,
  workIndex,
  works,
  monitoring,
  calendar,
  captcha,
  commands,
  customFilters,
  versions,
  history,
  interactiveImportActions,
  oAuth,
  organizePreview,
  paths,
  providerOptions,
  queue,
  releases,
  search,
  collections,
  settings,
  system,
  tags,
  wanted
];
