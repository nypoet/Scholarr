import PropTypes from 'prop-types';
import React from 'react';
import Alert from 'Components/Alert';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

// Says which co-authors get the shared works of the researchers being deleted (#94)
function HandoverNote({ handovers, deleteFiles }) {
  if (!handovers.length) {
    return null;
  }

  return (
    <Alert kind={deleteFiles ? kinds.WARNING : kinds.INFO}>
      {
        handovers.map(({ id, name, count }) => (
          <div key={id}>
            {translate(count === 1 ? 'SharedWorksMoveOne' : 'SharedWorksMoveMany', { count, name })}
          </div>
        ))
      }

      <div>
        {translate(deleteFiles ? 'SharedWorksFilesDeleted' : 'SharedWorksFilesMove')}
      </div>
    </Alert>
  );
}

HandoverNote.propTypes = {
  handovers: PropTypes.arrayOf(PropTypes.object).isRequired,
  deleteFiles: PropTypes.bool.isRequired
};

export default HandoverNote;
