import PropTypes from 'prop-types';
import React from 'react';
import FormGroup from 'Components/Form/FormGroup';
import FormInputGroup from 'Components/Form/FormInputGroup';
import FormLabel from 'Components/Form/FormLabel';
import { inputTypes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

const options = [
  { name: 'showResearcherCitations', label: 'ShowCitations', helpText: 'ResearcherCitationsHint' },
  { name: 'showResearcherHIndex', label: 'ShowHIndex', helpText: 'ShowHIndexHelpText' },
  { name: 'showResearcherI10Index', label: 'ShowI10Index', helpText: 'ShowI10IndexHelpText' },
  { name: 'showResearcherInstitution', label: 'ShowInstitution', helpText: 'ResearcherInstitutionHint' }
];

// The researcher stats in the options of the poster and overview cards (#119)
function ResearcherStatOptions({ values, onChange }) {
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

ResearcherStatOptions.propTypes = {
  values: PropTypes.object.isRequired,
  onChange: PropTypes.func.isRequired
};

export default ResearcherStatOptions;
