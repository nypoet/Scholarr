
function getNewResearcher(researcher, payload) {
  const {
    rootFolderPath,
    monitor,
    monitorNewItems,
    qualityProfileId,
    metadataProfileId,
    tags,
    searchForMissingWorks = false
  } = payload;

  const addOptions = {
    monitor,
    searchForMissingWorks
  };

  researcher.addOptions = addOptions;
  researcher.monitored = true;
  researcher.monitorNewItems = monitorNewItems;
  researcher.qualityProfileId = qualityProfileId;
  researcher.metadataProfileId = metadataProfileId;
  researcher.rootFolderPath = rootFolderPath;
  researcher.tags = tags;

  return researcher;
}

export default getNewResearcher;
