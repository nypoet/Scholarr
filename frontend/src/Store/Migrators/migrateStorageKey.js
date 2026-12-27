// Screen choices were saved under Readarr's name (#109). Move them, unless there are newer ones.
export default function migrateStorageKey(storage, oldKey, newKey) {
  const saved = storage.getItem(oldKey);

  if (saved === null) {
    return;
  }

  if (storage.getItem(newKey) === null) {
    storage.setItem(newKey, saved);
  }

  storage.removeItem(oldKey);
}
