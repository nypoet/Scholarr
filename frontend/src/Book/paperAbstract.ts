interface Version {
  monitored: boolean;
  overview?: string;
}

// The abstract to show for a paper: the shown version's own, or else another version's (#126).
// The server does the same in EditionExtensions.cs.
export default function paperAbstract(versions: Version[]) {
  const withAbstract = versions.filter((v) => v.overview?.trim());

  return (withAbstract.find((v) => v.monitored) ?? withAbstract[0])?.overview;
}
