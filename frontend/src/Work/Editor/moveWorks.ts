// Filing many works under another of their library researchers (#95)
import { isWorkOf, WorkAuthor } from 'Work/workAuthors';

interface Work {
  id: number;
  researcherId: number;
  authors?: WorkAuthor[] | null;
  statistics?: { workFileCount?: number };
}

interface Researcher {
  id: number;
  foreignResearcherId: string;
  researcherName: string;
}

// What moving the works to the researcher does: the IDs that move, their files, and how many stay
// because the researcher has them already or isn't an researcher
export function movePlan(works: Work[], researcher: Researcher) {
  const plan = { moving: [] as number[], files: 0, already: 0, notAuthor: 0 };

  works.forEach((work) => {
    if (work.researcherId === researcher.id) {
      plan.already++;
    } else if (isWorkOf(work, researcher)) {
      plan.moving.push(work.id);
      plan.files += work.statistics?.workFileCount ?? 0;
    } else {
      plan.notAuthor++;
    }
  });

  return plan;
}

// The researchers who can take at least one of the works, those who can take most first
export function moveOptions(works: Work[], researchers: Researcher[]) {
  return researchers
    .map((researcher) => ({
      researcher,
      count: movePlan(works, researcher).moving.length,
    }))
    .filter(({ count }) => count > 0)
    .sort((a, b) => b.count - a.count)
    .map(({ researcher, count }) => ({
      key: String(researcher.id),
      value: `${researcher.researcherName} (${count})`,
    }));
}
