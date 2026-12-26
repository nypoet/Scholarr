// What deleting researchers does to shared works (#94), by the same rule as the server
// (HandOverSharedWorksService): a work goes to the co-author who was added first
import { isWorkOf, WorkAuthor } from 'Book/workAuthors';

interface Work {
  authorId: number;
  authors?: WorkAuthor[] | null;
}

interface Researcher {
  id: number;
  foreignAuthorId: string;
  authorName: string;
  added: string;
}

export interface Handover {
  id: number;
  name: string;
  count: number;
}

interface Statistics {
  bookFileCount?: number;
  sizeOnDisk?: number;
  sharedBooks?: { bookFileCount: number; sizeOnDisk: number }[] | null;
}

// The researchers who get works when deletedIds are deleted, most works first
export function handovers(
  works: Work[],
  researchers: Researcher[],
  deletedIds: number[]
): Handover[] {
  const deleted = new Set(deletedIds);
  const staying = researchers
    .filter(({ id }) => !deleted.has(id))
    .sort((a, b) => Date.parse(a.added) - Date.parse(b.added) || a.id - b.id);
  const counts = new Map<Researcher, number>();

  works.forEach((work) => {
    const to =
      deleted.has(work.authorId) &&
      staying.find((researcher) => isWorkOf(work, researcher));

    if (to) {
      counts.set(to, (counts.get(to) ?? 0) + 1);
    }
  });

  return [...counts]
    .map(([{ id, authorName }, count]) => ({ id, name: authorName, count }))
    .sort((a, b) => b.count - a.count);
}

// Files filed under the researcher. sharedBooks are under a co-author, who keeps them.
export function ownFiles({
  bookFileCount = 0,
  sizeOnDisk = 0,
  sharedBooks,
}: Statistics) {
  return (sharedBooks ?? []).reduce(
    (own, shared) => ({
      bookFileCount: own.bookFileCount - shared.bookFileCount,
      sizeOnDisk: own.sizeOnDisk - shared.sizeOnDisk,
    }),
    { bookFileCount, sizeOnDisk }
  );
}

// Each file has one home, so no file is counted twice (#96)
export function totalOwnFiles(researchers: { statistics?: Statistics }[]) {
  return researchers
    .map(({ statistics }) => ownFiles(statistics ?? {}))
    .reduce(
      (total, own) => ({
        bookFileCount: total.bookFileCount + own.bookFileCount,
        sizeOnDisk: total.sizeOnDisk + own.sizeOnDisk,
      }),
      { bookFileCount: 0, sizeOnDisk: 0 }
    );
}
