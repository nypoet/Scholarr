// Posters of works showed too many lines (#122). Browsers saved the old defaults as if they were
// chosen, so these two are switched off once. linesVersion is saved too, so later choices stay.
export default function migratePosterLines(persistedState) {
  const posterOptions = persistedState?.bookIndex?.posterOptions;

  if (posterOptions && !posterOptions.linesVersion) {
    posterOptions.showQualityProfile = false;
    posterOptions.showCitations = false;
    posterOptions.linesVersion = 2;
  }
}
