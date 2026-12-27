import { describe, expect, it } from '@jest/globals';
import migrateStorageKey from './migrateStorageKey';

function createStorage(items) {
  const values = new Map(Object.entries(items));

  return {
    getItem: (key) => values.get(key) ?? null,
    setItem: (key, value) => values.set(key, value),
    removeItem: (key) => values.delete(key),
    all: () => Object.fromEntries(values)
  };
}

describe('migrateStorageKey', () => {
  it('moves saved choices to the new name', () => {
    const storage = createStorage({ readarr: '{"a":1}' });

    migrateStorageKey(storage, 'readarr', 'scholarr');

    expect(storage.all()).toEqual({ scholarr: '{"a":1}' });
  });

  it('keeps newer choices', () => {
    const storage = createStorage({ readarr: '{"a":1}', scholarr: '{"a":2}' });

    migrateStorageKey(storage, 'readarr', 'scholarr');

    expect(storage.all()).toEqual({ scholarr: '{"a":2}' });
  });

  it('does nothing in a new browser', () => {
    const storage = createStorage({});

    migrateStorageKey(storage, 'readarr', 'scholarr');

    expect(storage.all()).toEqual({});
  });
});
