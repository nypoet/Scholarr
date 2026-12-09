// Long paper titles wrap in page headers instead of scrolling sideways (#56); longer ones get a
// smaller font so most fit in three lines
export type HeaderTitleSize = 'large' | 'medium' | 'small';

export default function headerTitleSize(text: string): HeaderTitleSize {
  const length = (text || '').length;

  if (length > 90) {
    return 'small';
  }

  if (length > 45) {
    return 'medium';
  }

  return 'large';
}
