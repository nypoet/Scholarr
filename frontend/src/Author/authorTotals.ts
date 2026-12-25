// Totals of several researchers, with each shared work counted once (#90)

interface SharedBook {
  bookId: number;
  homeAuthorId: number;
  bookCount: number;
  bookFileCount: number;
  sizeOnDisk: number;
}

interface Researcher {
  id: number;
  statistics?: {
    bookCount?: number;
    bookFileCount?: number;
    sizeOnDisk?: number;
    sharedBooks?: SharedBook[] | null;
  };
}

function authorTotals(researchers: Researcher[]) {
  const ids = new Set(researchers.map((r) => r.id));
  const counted = new Set<number>();
  const totals = { books: 0, bookFiles: 0, totalFileSize: 0 };

  researchers.forEach(({ statistics = {} }) => {
    totals.books += statistics.bookCount ?? 0;
    totals.bookFiles += statistics.bookFileCount ?? 0;
    totals.totalFileSize += statistics.sizeOnDisk ?? 0;

    statistics.sharedBooks?.forEach((book) => {
      // Counted already, by its home researcher or by another co-author in the list
      if (ids.has(book.homeAuthorId) || counted.has(book.bookId)) {
        totals.books -= book.bookCount;
        totals.bookFiles -= book.bookFileCount;
        totals.totalFileSize -= book.sizeOnDisk;
      }

      counted.add(book.bookId);
    });
  });

  return totals;
}

export default authorTotals;
