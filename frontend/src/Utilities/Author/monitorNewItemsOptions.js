import translate from 'Utilities/String/translate';

// Labels are looked up when shown: translations load after this module
const monitorNewItemsOptions = [
  { key: 'all', get value() {
    return translate('AllBooks');
  } },
  { key: 'none', get value() {
    return translate('None');
  } },
  { key: 'new', get value() {
    return translate('NewBooks');
  } }
];

export default monitorNewItemsOptions;
