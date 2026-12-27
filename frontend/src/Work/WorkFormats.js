import PropTypes from 'prop-types';
import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';

function WorkFormats({ formats }) {
  return (
    <div>
      {
        formats.map((format) => {
          return (
            <Label
              key={format.id}
              kind={kinds.INFO}
            >
              {format.name}
            </Label>
          );
        })
      }
    </div>
  );
}

WorkFormats.propTypes = {
  formats: PropTypes.arrayOf(PropTypes.object).isRequired
};

WorkFormats.defaultProps = {
  formats: []
};

export default WorkFormats;
