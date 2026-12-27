import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createWorkFileSelector from 'Store/Selectors/createWorkFileSelector';
import MediaInfo from './MediaInfo';

function createMapStateToProps() {
  return createSelector(
    createWorkFileSelector(),
    (workFile) => {
      if (workFile) {
        return {
          ...workFile.mediaInfo
        };
      }

      return {};
    }
  );
}

export default connect(createMapStateToProps)(MediaInfo);
