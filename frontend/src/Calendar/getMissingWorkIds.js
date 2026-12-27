import isBefore from 'Utilities/Date/isBefore';
import { hasMonitoredResearcher } from 'Work/workAuthors';
import { getEntryDay, getPublicationDay } from './calendarDates';

// The papers from start to end that the calendar marks as missing: monitored, out, without a file
// and not being downloaded. The search itself doesn't check whether a paper is monitored.
function getMissingWorkIds({ start, end, works, researchers, queueDetails }) {
  const monitoredIds = new Set(researchers.filter((a) => a.monitored).map((a) => a.foreignResearcherId));
  const queuedIds = new Set(queueDetails.filter((details) => details.work).map((details) => details.work.id));

  return works
    .filter((work) =>
      work.monitored &&
      hasMonitoredResearcher(work.authors, researchers.find((a) => a.id === work.researcherId), monitoredIds) &&
      !work.statistics?.workFileCount &&
      !work.grabbed &&
      !queuedIds.has(work.id) &&
      isBefore(getPublicationDay(work)) &&
      work.calendarEntries.some((entry) => getEntryDay(entry).isBetween(start, end, undefined, '[]')))
    .map((work) => work.id);
}

export default getMissingWorkIds;
