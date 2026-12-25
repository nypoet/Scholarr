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

// A researcher in the library opens their page (its slug is the OpenAlex ID), anyone else a search
// for exactly that person. Null when OpenAlex could not tell who the author is.
export function workAuthorUrl(author: WorkAuthor): string | null {
  if (!author.foreignAuthorId) {
    return null;
  }

  const id = encodeURIComponent(author.foreignAuthorId);

  return author.authorId ? `/author/${id}` : `/add/search?term=${id}`;
}
