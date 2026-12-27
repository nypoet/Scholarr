import PropTypes from 'prop-types';
import React from 'react';
import { inputTypes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import FormGroup from './FormGroup';
import FormInputGroup from './FormInputGroup';
import FormLabel from './FormLabel';

// A tick box for each option of a view: options is a list of { name, label, helpText }, with
// translation keys for the texts
function CheckOptions({ options, values, onChange }) {
  return options.map(({ name, label, helpText }) => (
    <FormGroup key={name}>
      <FormLabel>
        {translate(label)}
      </FormLabel>

      <FormInputGroup
        type={inputTypes.CHECK}
        name={name}
        value={values[name]}
        helpText={translate(helpText)}
        onChange={onChange}
      />
    </FormGroup>
  ));
}

CheckOptions.propTypes = {
  options: PropTypes.arrayOf(PropTypes.object).isRequired,
  values: PropTypes.object.isRequired,
  onChange: PropTypes.func.isRequired
};

export default CheckOptions;
