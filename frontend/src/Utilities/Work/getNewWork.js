import getNewResearcher from 'Utilities/Researcher/getNewResearcher';

function getNewWork(work, payload) {
  const {
    searchForNewWork = false
  } = payload;

  if (!('id' in work.researcher) || work.researcher.id === 0) {
    getNewResearcher(work.researcher, payload);

    if (payload.monitor === 'specificWork') {
      delete work.researcher.addOptions.monitor;
      work.researcher.addOptions.worksToMonitor = [work.foreignWorkId];
    }
  }

  work.addOptions = {
    searchForNewWork
  };
  work.monitored = true;

  return work;
}

export default getNewWork;
