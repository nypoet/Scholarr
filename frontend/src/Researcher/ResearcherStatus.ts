import { icons } from 'Helpers/Props';
import { ResearcherStatus } from 'Researcher/Researcher';
import translate from 'Utilities/String/translate';

export function getResearcherStatusDetails(status: ResearcherStatus) {
  let statusDetails = {
    icon: icons.RESEARCHER_CONTINUING,
    title: translate('StatusEndedContinuing'),
    message: translate('ContinuingMoreBooksAreExpected'),
  };

  if (status === 'ended') {
    statusDetails = {
      icon: icons.RESEARCHER_ENDED,
      title: translate('StatusEndedEnded'),
      message: translate('ContinuingNoAdditionalBooksAreExpected'),
    };
  }

  return statusDetails;
}
