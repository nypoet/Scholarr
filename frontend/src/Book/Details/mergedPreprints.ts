// The note about a preprint merged into its published paper (#101)
import translate from 'Utilities/String/translate';

export interface MergedPreprint {
  foreignBookId: string;
  title: string;
  releaseDate?: string | null;
}

// Its title is only worth saying when it isn't the paper's
export function mergedNote(preprint: MergedPreprint, workTitle: string) {
  const year = preprint.releaseDate?.slice(0, 4);
  const hasOwnTitle =
    preprint.title.trim().toLowerCase() !== workTitle.trim().toLowerCase();

  if (hasOwnTitle) {
    return year
      ? translate('MergedPreprintTitleYear', { title: preprint.title, year })
      : translate('MergedPreprintTitle', { title: preprint.title });
  }

  return year
    ? translate('MergedPreprintYear', { year })
    : translate('MergedPreprint');
}
