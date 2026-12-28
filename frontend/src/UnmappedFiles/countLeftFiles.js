// How many files stay on Unmapped Files when only the chosen researchers are added
export default function countLeftFiles({ items, leftFiles }, selectedIds) {
  return items
    .filter((item) => !selectedIds.includes(item.foreignResearcherId))
    .reduce((total, item) => total + item.fileCount, leftFiles);
}
