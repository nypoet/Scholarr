// Filing many works under another of their library researchers (#95)
import { isWorkOf, WorkAuthor } from 'Book/workAuthors';

interface Work {
  id: number;
  authorId: number;
  authors?: WorkAuthor[] | null;
  statistics?: { bookFileCount?: number };
}

interface Researcher {
  id: number;
  foreignAuthorId: string;
  authorName: string;
}

// What moving the works to the researcher does: the IDs that move, their files, and how many stay
// because the researcher has them already or isn't an author
export function movePlan(works: Work[], researcher: Researcher) {
  const plan = { moving: [] as number[], files: 0, already: 0, notAuthor: 0 };

  works.forEach((work) => {
    if (work.authorId === researcher.id) {
      plan.already++;
    } else if (isWorkOf(work, researcher)) {
      plan.moving.push(work.id);
      plan.files += work.statistics?.bookFileCount ?? 0;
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
      value: `${researcher.authorName} (${count})`,
    }));
}
