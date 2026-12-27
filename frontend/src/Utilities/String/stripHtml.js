function stripHtml(html) {
  if (!html) {
    return html;
  }

  const fiddled = html.replace(/<br\/>/g, ' ');

  const doc = new DOMParser().parseFromString(fiddled, 'text/html');
  const text = doc.body.textContent || '';
  // A digit is left alone, so numbers such as 98.56 stay whole
  return text.replace(/([;,.])([^\s.\d])/g, '$1 $2').replace(/\s{2,}/g, ' ').replace(/s+…/g, '…');
}

export default stripHtml;
