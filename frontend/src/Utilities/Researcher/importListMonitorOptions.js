import translate from 'Utilities/String/translate';

// Labels are looked up when shown: translations load after this module
const importListMonitorOptions = [
  { key: 'none', get value() {
    return translate('None');
  } },
  { key: 'specificWork', get value() {
    return translate('SpecificBook');
  } },
  { key: 'entireResearcher', get value() {
    return translate('AllAuthorBooks');
  } }
];

export default importListMonitorOptions;
