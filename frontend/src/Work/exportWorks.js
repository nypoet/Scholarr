import createAjaxRequest from 'Utilities/createAjaxRequest';

export function getFileName(items) {
  // A citation key holds only letters and digits, so it is safe as a file name
  return items.length === 1 && items[0]['citation-key'] ? `${items[0]['citation-key']}.json` : 'scholarr.json';
}

// Saves the works as a CSL-JSON file, which citation tools read (#53)
export default function exportWorks(workIds) {
  return createAjaxRequest({
    url: '/work/export',
    method: 'POST',
    dataType: 'json',
    data: JSON.stringify({ workIds })
  }).request.then((items) => {
    const url = window.URL.createObjectURL(new Blob([JSON.stringify(items, null, 2)], { type: 'application/json' }));
    const link = document.createElement('a');

    link.href = url;
    link.download = getFileName(items);
    document.body.appendChild(link);
    link.click();
    link.remove();

    setTimeout(() => window.URL.revokeObjectURL(url), 10000);
  });
}
