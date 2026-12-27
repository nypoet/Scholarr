import React from 'react';
import CheckOptions from 'Components/Form/CheckOptions';

const options = [
  { name: 'showVenue', label: 'ShowVenue', helpText: 'ShowVenueHelpText' },
  { name: 'showCitations', label: 'ShowCitations', helpText: 'ShowWorkCitationsHelpText' },
  { name: 'showVersion', label: 'ShowVersion', helpText: 'ShowVersionHelpText' },
  { name: 'showDoi', label: 'ShowDoi', helpText: 'ShowDoiHelpText' }
];

// The paper fields in the options of the poster and overview cards (#51)
function CardFieldOptions(props) {
  return (
    <CheckOptions
      options={options}
      {...props}
    />
  );
}

export default CardFieldOptions;
