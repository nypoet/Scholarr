// How a work's authors are shown (#88): short form for lists, links for the work page

export interface WorkAuthor {
  position: number;
  name: string;
  lastName: string;
  foreignAuthorId?: string | null;
  authorId?: number | null;
}

// Authors listed on the work page before "Show all"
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
  const names = (authors ?? []).map((author) => author.name).join(', ');

  return isTruncated && names ? `${names}, …` : names;
}

// A work belongs to its home researcher and to every researcher the paper lists (#90). Compared by
// OpenAlex ID, so works loaded before a researcher was added count too.
export function isWorkOf(
  work: { authorId: number; authors?: WorkAuthor[] | null },
  researcher: { id: number; foreignAuthorId?: string }
): boolean {
  return (
    work.authorId === researcher.id ||
    (!!researcher.foreignAuthorId &&
      !!work.authors?.some(
        (author) => author.foreignAuthorId === researcher.foreignAuthorId
      ))
  );
}

// The library researchers a work can be filed under, in the paper's order (#91). A home researcher
// the paper doesn't list comes first.
export function homeOptions(
  work: { authorId: number; authors?: WorkAuthor[] | null },
  researchers: { id: number; foreignAuthorId: string; authorName: string }[]
): { key: number; value: string }[] {
  const position = (foreignAuthorId: string) =>
    (work.authors ?? []).findIndex(
      (author) => author.foreignAuthorId === foreignAuthorId
    );

  return researchers
    .filter((researcher) => isWorkOf(work, researcher))
    .sort((a, b) => position(a.foreignAuthorId) - position(b.foreignAuthorId))
    .map(({ id, authorName }) => ({ key: id, value: authorName }));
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
      ({ foreignAuthorId }) =>
        !!foreignAuthorId && monitoredIds.has(foreignAuthorId)
    )
  );
}

// A researcher in the library opens their page (its slug is the OpenAlex ID), anyone else a search
// for exactly that person. Null when OpenAlex could not tell who the author is.
export function workAuthorUrl(author: WorkAuthor): string | null {
  if (!author.foreignAuthorId) {
    return null;
  }

  const id = encodeURIComponent(author.foreignAuthorId);

  return author.authorId ? `/author/${id}` : `/add/search?term=${id}`;
}
