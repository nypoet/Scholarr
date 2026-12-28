import createAjaxRequest from 'Utilities/createAjaxRequest';

export const CSL_JSON = 'CSL-JSON';
export const BIBTEX = 'BibTeX';

const formats = {
  [CSL_JSON]: { url: '/work/export', extension: 'json', type: 'application/json' },
  [BIBTEX]: { url: '/work/export/bibtex', extension: 'bib', type: 'application/x-bibtex' }
};

export function getFileName(text, extension) {
  // One paper's file is named after its citation key, which holds only letters and digits
  const keys = text.match(extension === 'bib' ? /^@\w+\{(\w+),$/gm : /"citation-key": *"\w+"/g) || [];

  return keys.length === 1 ? `${keys[0].match(/(\w+)\W*$/)[1]}.${extension}` : `scholarr.${extension}`;
}

// Saves the works as a file for citation tools (#53) or LaTeX (#151)
export default function exportWorks(workIds, format) {
  const { url, extension, type } = formats[format];

  return createAjaxRequest({
    url,
    method: 'POST',
    contentType: 'application/json',
    dataType: 'text',
    data: JSON.stringify({ workIds })
  }).request.then((text) => {
    const objectUrl = window.URL.createObjectURL(new Blob([text], { type }));
    const link = document.createElement('a');

    link.href = objectUrl;
    link.download = getFileName(text, extension);
    document.body.appendChild(link);
    link.click();
    link.remove();

    setTimeout(() => window.URL.revokeObjectURL(objectUrl), 10000);
  });
}
