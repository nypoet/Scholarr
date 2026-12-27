import { createSelector } from 'reselect';

function createWorkFileSelector() {
  return createSelector(
    (state, { workFileId }) => workFileId,
    (state) => state.workFiles,
    (workFileId, workFiles) => {
      if (!workFileId) {
        return;
      }

      return workFiles.items.find((workFile) => workFile.id === workFileId);
    }
  );
}

export default createWorkFileSelector;
