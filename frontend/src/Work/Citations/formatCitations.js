const KEPT_TAGS = ['B', 'I', 'SUB', 'SUP'];

function escapeHtml(text) {
  return text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
}

// Titles come from outside, so only plain text and these few tags get through
function clean(node, isNumbered) {
  if (node.nodeType === Node.TEXT_NODE) {
    return escapeHtml(node.data);
  }

  if (node.className === 'csl-left-margin') {
    return isNumbered ? `${escapeHtml(node.textContent.trim())} ` : '';
  }

  const content = Array.from(node.childNodes).map((child) => clean(child, isNumbered)).join('');
  const tag = node.tagName.toLowerCase();

  return KEPT_TAGS.includes(node.tagName) ? `<${tag}>${content}</${tag}>` : content;
}

function parse(html) {
  // A parsed document runs no scripts and loads nothing
  return new DOMParser().parseFromString(html, 'text/html').body;
}

// Writes the entries of a reference list with citeproc, in the order of the style
export default function formatCitations(CSL, items, style, locale) {
  const byId = new Map(items.map((item) => [item.id, item]));

  const engine = new CSL.Engine({
    retrieveLocale: () => locale,
    retrieveItem: (id) => byId.get(id)
  }, style, 'en-US');

  // Scholarr has already split the names, so "de Gier" stays together
  engine.opt.development_extensions.parse_names = false;

  engine.updateItems(Array.from(byId.keys()));

  const entries = engine.makeBibliography()[1].map((entry) => {
    return clean(parse(entry), items.length > 1).replace(/\s+/g, ' ').trim();
  });

  return {
    html: entries.map((entry) => `<p>${entry}</p>`).join(''),
    text: entries.map((entry) => parse(entry).textContent).join('\n')
  };
}
