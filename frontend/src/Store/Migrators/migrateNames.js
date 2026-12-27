// Browsers saved columns, sorting and filters under the names from before #132. This knows no list of
// settings: it changes the words, the way the code was changed. A paper's own authors stay authors.
const words = [
  [/book(shelf|Studio)/g, 'monitoring'],
  [/edition/g, 'version'],
  [/Edition/g, 'Version'],
  [/author(?!s$|sTruncated$)/g, 'researcher'],
  [/Author/g, 'Researcher'],
  [/book/g, 'work'],
  [/Book/g, 'Work'],
  [/series/g, 'collection'],
  [/Series/g, 'Collection']
];

const nameFields = ['name', 'sortKey', 'secondarySortKey', 'selectedFilterKey'];

function rename(name) {
  return words.reduce((result, [from, to]) => result.replace(from, to), name);
}

function renameAll(value) {
  if (Array.isArray(value)) {
    return value.map(renameAll);
  }

  if (value === null || typeof value !== 'object') {
    return value;
  }

  return Object.fromEntries(Object.entries(value).map(([key, item]) => [
    rename(key),
    nameFields.includes(key) && typeof item === 'string' ? rename(item) : renameAll(item)
  ]));
}

export default function migrateNames(persistedState) {
  return renameAll(persistedState);
}
