import React from 'react';
import CheckOptions from 'Components/Form/CheckOptions';

const options = [
  { name: 'showResearcherCitations', label: 'ShowCitations', helpText: 'ResearcherCitationsHint' },
  { name: 'showResearcherHIndex', label: 'ShowHIndex', helpText: 'ShowHIndexHelpText' },
  { name: 'showResearcherI10Index', label: 'ShowI10Index', helpText: 'ShowI10IndexHelpText' },
  { name: 'showResearcherInstitution', label: 'ShowInstitution', helpText: 'ResearcherInstitutionHint' }
];

// The researcher stats in the options of the poster and overview cards (#119)
function ResearcherStatOptions(props) {
  return (
    <CheckOptions
      options={options}
      {...props}
    />
  );
}

export default ResearcherStatOptions;
