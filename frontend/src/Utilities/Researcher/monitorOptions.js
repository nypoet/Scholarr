import translate from 'Utilities/String/translate';

// Labels are looked up when shown: translations load after this module
const monitorOptions = [
  { key: 'all', get value() {
    return translate('AllBooks');
  } },
  { key: 'future', get value() {
    return translate('FutureBooks');
  } },
  { key: 'missing', get value() {
    return translate('MissingBooks');
  } },
  { key: 'existing', get value() {
    return translate('ExistingBooks');
  } },
  { key: 'first', get value() {
    return translate('FirstBook');
  } },
  { key: 'latest', get value() {
    return translate('LatestBook');
  } },
  { key: 'none', get value() {
    return translate('None');
  } }
];

export default monitorOptions;
