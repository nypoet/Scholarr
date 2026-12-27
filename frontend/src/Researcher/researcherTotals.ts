// Totals of several researchers, with each shared work counted once (#90)

interface SharedWork {
  workId: number;
  homeResearcherId: number;
  workCount: number;
  workFileCount: number;
  sizeOnDisk: number;
}

interface Researcher {
  id: number;
  statistics?: {
    workCount?: number;
    workFileCount?: number;
    sizeOnDisk?: number;
    sharedWorks?: SharedWork[] | null;
  };
}

function researcherTotals(researchers: Researcher[]) {
  const ids = new Set(researchers.map((r) => r.id));
  const counted = new Set<number>();
  const totals = { works: 0, workFiles: 0, totalFileSize: 0 };

  researchers.forEach(({ statistics = {} }) => {
    totals.works += statistics.workCount ?? 0;
    totals.workFiles += statistics.workFileCount ?? 0;
    totals.totalFileSize += statistics.sizeOnDisk ?? 0;

    statistics.sharedWorks?.forEach((work) => {
      // Counted already, by its home researcher or by another co-author in the list
      if (ids.has(work.homeResearcherId) || counted.has(work.workId)) {
        totals.works -= work.workCount;
        totals.workFiles -= work.workFileCount;
        totals.totalFileSize -= work.sizeOnDisk;
      }

      counted.add(work.workId);
    });
  });

  return totals;
}

export default researcherTotals;
