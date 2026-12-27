// How a work's authors are shown (#88): short form for lists, links for the work page

export interface WorkAuthor {
  position: number;
  name: string;
  lastName: string;
  foreignResearcherId?: string | null;
  researcherId?: number | null;
}

// Researchers listed on the work page before "Show all"
export const collapsedAuthorCount = 10;

// "Hayajneh", "Hayajneh & Mohd" or "Hayajneh et al."
export function shortAuthors(
  authors?: WorkAuthor[] | null,
  isTruncated = false
): string {
  if (!authors?.length) {
    return '';
  }

  const [first, second] = authors;

  if (authors.length > 2 || isTruncated) {
    return `${first.lastName} et al.`;
  }

  return second ? `${first.lastName} & ${second.lastName}` : first.lastName;
}

export function allAuthors(
  authors?: WorkAuthor[] | null,
  isTruncated = false
): string {
  const names = (authors ?? []).map((researcher) => researcher.name).join(', ');

  return isTruncated && names ? `${names}, …` : names;
}

// A work belongs to its home researcher and to every researcher the paper lists (#90). Compared by
// OpenAlex ID, so works loaded before a researcher was added count too.
export function isWorkOf(
  work: { researcherId: number; authors?: WorkAuthor[] | null },
  researcher: { id: number; foreignResearcherId?: string }
): boolean {
  return (
    work.researcherId === researcher.id ||
    (!!researcher.foreignResearcherId &&
      !!work.authors?.some(
        (researcher) =>
          researcher.foreignResearcherId === researcher.foreignResearcherId
      ))
  );
}

// The library researchers a work can be filed under, in the paper's order (#91). A home researcher
// the paper doesn't list comes first.
export function homeOptions(
  work: { researcherId: number; authors?: WorkAuthor[] | null },
  researchers: {
    id: number;
    foreignResearcherId: string;
    researcherName: string;
  }[]
): { key: number; value: string }[] {
  const position = (foreignResearcherId: string) =>
    (work.authors ?? []).findIndex(
      (researcher) => researcher.foreignResearcherId === foreignResearcherId
    );

  return researchers
    .filter((researcher) => isWorkOf(work, researcher))
    .sort(
      (a, b) =>
        position(a.foreignResearcherId) - position(b.foreignResearcherId)
    )
    .map(({ id, researcherName }) => ({ key: id, value: researcherName }));
}

// A work is wanted only while one of its library researchers is monitored: its home or a
// co-author (#92). monitoredIds are the OpenAlex IDs of the monitored researchers.
export function hasMonitoredResearcher(
  authors: WorkAuthor[] | null | undefined,
  home: { monitored: boolean } | undefined,
  monitoredIds: Set<string>
): boolean {
  return (
    !!home?.monitored ||
    !!authors?.some(
      ({ foreignResearcherId }) =>
        !!foreignResearcherId && monitoredIds.has(foreignResearcherId)
    )
  );
}

// A researcher in the library opens their page (its slug is the OpenAlex ID), anyone else a search
// for exactly that person. Null when OpenAlex could not tell who the researcher is.
export function workAuthorUrl(researcher: WorkAuthor): string | null {
  if (!researcher.foreignResearcherId) {
    return null;
  }

  const id = encodeURIComponent(researcher.foreignResearcherId);

  return researcher.researcherId
    ? `/researcher/${id}`
    : `/add/search?term=${id}`;
}
