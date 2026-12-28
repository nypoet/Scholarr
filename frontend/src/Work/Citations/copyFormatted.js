// Copies text with its italics. The newer clipboard API needs https, which many installs don't have.
export default function copyFormatted(element, { html, text }) {
  const selection = window.getSelection();
  const range = document.createRange();

  // Some browsers copy only when something is selected
  range.selectNodeContents(element);
  selection.removeAllRanges();
  selection.addRange(range);

  const onCopy = (event) => {
    event.preventDefault();
    event.stopPropagation();
    event.clipboardData.setData('text/html', html);
    event.clipboardData.setData('text/plain', text);
  };

  document.addEventListener('copy', onCopy, true);

  try {
    const isCopied = document.execCommand('copy');

    // Left selected if it failed, so that Ctrl+C works
    if (isCopied) {
      selection.removeAllRanges();
    }

    return isCopied;
  } finally {
    document.removeEventListener('copy', onCopy, true);
  }
}
