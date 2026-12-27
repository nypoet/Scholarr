import { createSelector } from 'reselect';

function createQueueItemSelector() {
  return createSelector(
    (state, { workId }) => workId,
    (state) => state.queue.details.items,
    (workId, details) => {
      if (!workId || !details) {
        return null;
      }

      return details.find((item) => {
        if (item.work) {
          return item.work.id === workId;
        }

        return false;
      });
    }
  );
}

export default createQueueItemSelector;
