import PropTypes from 'prop-types';
import React from 'react';
import monitorOptions from 'Utilities/Researcher/monitorOptions';
import translate from 'Utilities/String/translate';
import SelectInput from './SelectInput';

function MonitorWorksSelectInput(props) {
  const {
    includeNoChange,
    includeMixed,
    includeSpecificWork,
    ...otherProps
  } = props;

  const values = [...monitorOptions];

  if (includeNoChange) {
    values.unshift({
      key: 'noChange',
      value: translate('NoChange'),
      isDisabled: true
    });
  }

  if (includeMixed) {
    values.unshift({
      key: 'mixed',
      value: '(Mixed)',
      isDisabled: true
    });
  }

  if (includeSpecificWork) {
    values.push({
      key: 'specificWork',
      value: translate('OnlyThisBook')
    });
  }

  return (
    <SelectInput
      values={values}
      {...otherProps}
    />
  );
}

MonitorWorksSelectInput.propTypes = {
  includeNoChange: PropTypes.bool.isRequired,
  includeMixed: PropTypes.bool.isRequired,
  includeSpecificWork: PropTypes.bool.isRequired,
  onChange: PropTypes.func.isRequired
};

MonitorWorksSelectInput.defaultProps = {
  includeNoChange: false,
  includeMixed: false,
  includeSpecificWork: false
};

export default MonitorWorksSelectInput;
