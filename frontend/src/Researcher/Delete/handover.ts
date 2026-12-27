// What deleting researchers does to shared works (#94), by the same rule as the server
// (HandOverSharedWorksService): a work goes to the co-author who was added first
import { isWorkOf, WorkAuthor } from 'Work/workAuthors';

interface Work {
  researcherId: number;
  authors?: WorkAuthor[] | null;
}

interface Researcher {
  id: number;
  foreignResearcherId: string;
  researcherName: string;
  added: string;
}

export interface Handover {
  id: number;
  name: string;
  count: number;
}

interface Statistics {
  workFileCount?: number;
  sizeOnDisk?: number;
  sharedWorks?: { workFileCount: number; sizeOnDisk: number }[] | null;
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
      deleted.has(work.researcherId) &&
      staying.find((researcher) => isWorkOf(work, researcher));

    if (to) {
      counts.set(to, (counts.get(to) ?? 0) + 1);
    }
  });

  return [...counts]
    .map(([{ id, researcherName }, count]) => ({
      id,
      name: researcherName,
      count,
    }))
    .sort((a, b) => b.count - a.count);
}

// Files filed under the researcher. sharedWorks are under a co-author, who keeps them.
export function ownFiles({
  workFileCount = 0,
  sizeOnDisk = 0,
  sharedWorks,
}: Statistics) {
  return (sharedWorks ?? []).reduce(
    (own, shared) => ({
      workFileCount: own.workFileCount - shared.workFileCount,
      sizeOnDisk: own.sizeOnDisk - shared.sizeOnDisk,
    }),
    { workFileCount, sizeOnDisk }
  );
}

// Each file has one home, so no file is counted twice (#96)
export function totalOwnFiles(researchers: { statistics?: Statistics }[]) {
  return researchers
    .map(({ statistics }) => ownFiles(statistics ?? {}))
    .reduce(
      (total, own) => ({
        workFileCount: total.workFileCount + own.workFileCount,
        sizeOnDisk: total.sizeOnDisk + own.sizeOnDisk,
      }),
      { workFileCount: 0, sizeOnDisk: 0 }
    );
}
