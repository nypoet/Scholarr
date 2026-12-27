// Scholarr UI sweep for QA passes (#47).
//
// Visits every page and the main modals and menus, screenshots each screen, and flags leftover
// Readarr wording in the visible text, placeholders and tooltips. Pages that would be empty on a
// test instance (queue, history, blocklist, wanted, unmapped files, calendar, searches) get sample
// rows by rewriting API responses in the browser: nothing is saved and no metadata provider or
// indexer is called.
//
// Usage: QA_BASE_URL=http://127.0.0.1:7979 QA_RESEARCHER=Hayajneh node sweep.js [output folder]
// QA_RESEARCHER picks the researcher whose pages are visited (part of the name; default: the first).
// The instance must allow the UI without login (Authentication Required: Disabled for Local
// Addresses). Writes <output>/<nn>-<screen>.png and <output>/report.json.

const fs = require('fs');
const path = require('path');
const { chromium } = require('playwright');

const NEW_NAME = 'Sample New Researcher';
const NEW_TITLE = 'A Sample Paper Not Yet in the Library';
const BASE = (process.env.QA_BASE_URL || 'http://127.0.0.1:7979').replace(/\/$/, '');
const OUT = process.argv[2] || path.join(__dirname, 'output');

// Words that should not appear in Scholarr's English UI. Matched as whole words, any case.
const TERMS = /\b(books?|authors?|editions?|series|readarr|goodreads|isbn(?:13)?|asin|audio(?:books?)?|e-?books?|calibre|mp3|flac|m4b|tracks?|albums?|artists?|retag)\b/gi;

// Words reported but marked with the issue that explains them. #52 kept the e-book and audio
// formats on purpose, with an Audiobook profile for researchers' books (version-aware e-books: #67).
const KNOWN = [
  { issue: 52, why: 'E-book and audio formats, kept on purpose', pattern: /^(e-?books?|mp3|flac|m4b|audiobooks?)$/i },
  { issue: 52, why: 'E-book and audio formats, kept on purpose', pattern: /Unknown Audio/i, context: true }
];

function known(term, context) {
  const k = KNOWN.find((x) => x.pattern.test(x.context ? context : term));

  return k ? `#${k.issue}` : null;
}

function paged(records) {
  return { page: 1, pageSize: 20, sortKey: 'date', sortDirection: 'descending', totalRecords: records.length, records };
}

// Sample rows built from the instance's own first researcher and work
function samples(researcher, work) {
  const now = new Date();
  const quality = { quality: { id: 5, name: 'Preprint PDF' }, revision: { version: 3, real: 0, isRepack: false } };
  const release = {
    guid: 'qa-release-1', quality, qualityWeight: 1, age: 3, ageHours: 72, ageMinutes: 4320, size: 2400000,
    indexerId: 1, indexer: 'Sample indexer', title: `${researcher.researcherName} - ${work.title} (PDF)`,
    researcherName: researcher.researcherName, workTitle: work.title, approved: true, temporarilyRejected: false, rejected: false,
    rejections: [], publishDate: now.toISOString(), downloadAllowed: true, releaseWeight: 1, customFormats: [],
    customFormatScore: 0, protocol: 'torrent', seeders: 12, leechers: 1, indexerFlags: 0
  };
  const fileBase = { id: 1, researcherId: researcher.id, workId: work.id, path: `${researcher.path}/${work.title}.pdf`, size: 2400000, dateAdded: now.toISOString(), quality, qualityWeight: 1, mediaInfo: {}, qualityCutoffNotMet: false };

  return {
    release: [release],
    queue: paged([{
      id: 1, researcherId: researcher.id, workId: work.id, researcher, work, quality, customFormats: [], size: 2400000,
      title: release.title, sizeleft: 1200000, timeleft: '00:02:00', estimatedCompletionTime: new Date(now.getTime() + 120000).toISOString(),
      status: 'downloading', trackedDownloadStatus: 'ok', trackedDownloadState: 'downloading', statusMessages: [],
      downloadId: 'qa1', protocol: 'torrent', downloadClient: 'Sample client', indexer: 'Sample indexer', outputPath: '/downloads/sample'
    }]),
    history: paged(['grabbed', 'workFileImported', 'downloadFailed', 'workFileDeleted', 'workFileRenamed', 'downloadImported', 'workImportIncomplete', 'workFileRetagged'].map((eventType, i) => ({
      id: i + 1, researcherId: researcher.id, workId: work.id, researcher, work, sourceTitle: release.title, quality, customFormats: [],
      qualityCutoffNotMet: false, date: now.toISOString(), downloadId: 'qa1', eventType,
      data: { indexer: 'Sample indexer', downloadClient: 'Sample client', reason: 'Manual', message: 'Sample message', sourcePath: '/downloads/sample.pdf', path: fileBase.path }
    }))),
    blocklist: paged([{ id: 1, researcherId: researcher.id, workIds: [work.id], researcher, sourceTitle: release.title, quality, customFormats: [], date: now.toISOString(), protocol: 'torrent', indexer: 'Sample indexer', message: 'Sample reason' }]),
    wanted: paged([{ ...work, researcher, monitored: true }]),
    calendar: [{ ...work, researcher, monitored: true, releaseDate: now.toISOString() }],
    unmapped: [{ ...fileBase, id: 99, researcherId: 0, workId: 0, path: '/library/unsorted/s10916-018-0982-x.pdf' }],
    workFiles: [{ ...fileBase }],
    researcherLookup: [researcher],
    workLookup: [work],
    search: [{ foreignId: researcher.foreignResearcherId, researcher, id: 1 }, { foreignId: work.foreignWorkId, work: { ...work, researcher }, id: 2 }],
    // Not in the library, so clicking opens the add modal
    newSearch: [
      { foreignId: 'A0000000001', id: 3, researcher: { ...researcher, id: undefined, foreignResearcherId: 'A0000000001', researcherName: NEW_NAME, titleSlug: 'A0000000001' } },
      { foreignId: 'W0000000001', id: 4, work: { ...work, id: undefined, foreignWorkId: 'W0000000001', title: NEW_TITLE, titleSlug: 'W0000000001', researcher: { ...researcher, id: undefined, foreignResearcherId: 'A0000000001', researcherName: NEW_NAME } } }
    ]
  };
}

async function fake(page, pattern, body) {
  await page.route(pattern, (route) => {
    if (route.request().method() !== 'GET') {
      return route.continue();
    }

    return route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(body) });
  });
}

// Flags terms in visible text, placeholders, tooltips and options. Text that is library data
// (titles, names, abstracts, venues) is skipped: a paper about "Fourier series" is not a leftover.
async function scan(page, data) {
  const found = await page.evaluate(({ source, library: values }) => {
    const terms = new RegExp(source, 'gi');
    const library = values.join('\n');
    const isData = (text) => {
      const t = (text || '').trim().replace(/…$/, '').replace(/^\((.*)\)$/s, '$1').trim();

      return t.length >= 4 && library.includes(t);
    };
    const results = [];
    const add = (kind, text) => {
      if (!text || isData(text)) {
        return;
      }

      for (const m of text.matchAll(terms)) {
        const start = Math.max(0, m.index - 50);
        results.push({ kind, term: m[0], context: text.slice(start, m.index + m[0].length + 50).replace(/\s+/g, ' ').trim() });
      }
    };

    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    while (walker.nextNode()) {
      const node = walker.currentNode;
      const el = node.parentElement;

      if (el && el.offsetParent !== null && !['SCRIPT', 'STYLE', 'OPTION'].includes(el.tagName)) {
        add('text', node.textContent);
      }
    }

    document.querySelectorAll('input:not([type=checkbox]), textarea').forEach((el) => add('value', el.value));
    document.querySelectorAll('[placeholder],[title],[aria-label],option').forEach((el) => {
      add('attribute', el.getAttribute('placeholder'));
      add('attribute', el.getAttribute('title'));
      add('attribute', el.getAttribute('aria-label'));
      if (el.tagName === 'OPTION') {
        add('option', el.textContent);
      }
    });

    return results;
  }, { source: TERMS.source, library: data });

  // One finding per distinct wording on a screen
  const seen = new Map();
  for (const f of found) {
    const key = `${f.kind}|${f.term.toLowerCase()}|${f.context}`;
    if (seen.has(key)) {
      seen.get(key).count += 1;
    } else {
      seen.set(key, { ...f, count: 1, known: known(f.term, f.context) });
    }
  }

  return [...seen.values()];
}

// Screenshots may be shared: hide the API key (settings, iCal link) and email addresses
async function maskSecrets(page) {
  await page.evaluate(() => {
    const key = window.Scholarr.apiKey;
    const mask = (text) => text.split(key).join('x'.repeat(32)).replace(/[\w.+-]+@[\w-]+(\.[\w-]+)+/g, 'contact@example.org');

    document.querySelectorAll('input, textarea').forEach((input) => {
      input.value = mask(input.value);
    });

    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    while (walker.nextNode()) {
      const masked = mask(walker.currentNode.textContent);
      if (masked !== walker.currentNode.textContent) {
        walker.currentNode.textContent = masked;
      }
    }
  });
}

async function clickText(page, text, options = {}) {
  await page.getByText(text, { exact: true }).locator('visible=true').first().click({ timeout: 5000, ...options });
  await page.waitForTimeout(1200);
}

async function clickTexts(page, ...texts) {
  for (const text of texts) {
    await clickText(page, text);
  }
}

// Searches on Add New; with `open`, clicks that result to open its add modal
async function addSearch(page, term, open) {
  await page.locator('input').first().fill(term);
  await page.keyboard.press('Enter');
  await page.waitForTimeout(2000);

  if (open) {
    await page.getByText(open).first().click({ force: true });
    await page.waitForTimeout(1200);
  }
}

async function closeModal(page) {
  await page.keyboard.press('Escape');
  await page.waitForTimeout(600);
}

function screens(researcher, work) {
  const researcherPage = `/researcher/${researcher.titleSlug}`;
  const workPage = `/work/${work.titleSlug}`;

  return [
    { name: 'researchers', path: '/researchers' },
    { name: 'researchers-table-options', path: '/researchers', act: (p) => clickText(p, 'Options') },
    { name: 'researchers-view-menu', path: '/researchers', act: (p) => clickText(p, 'View') },
    { name: 'researchers-sort-menu', path: '/researchers', act: (p) => clickText(p, 'Sort') },
    { name: 'researchers-filter-menu', path: '/researchers', act: (p) => clickText(p, 'Filter') },
    { name: 'researchers-editor', path: '/researchers', act: (p) => clickText(p, 'Researcher Editor').catch(() => clickText(p, 'Mass Editor')) },
    { name: 'add-new', path: '/add/search' },
    { name: 'add-new-results', path: '/add/search', act: (p) => addSearch(p, researcher.researcherName) },
    { name: 'add-new-researcher-modal', path: '/add/search', act: (p) => addSearch(p, 'new researcher', NEW_NAME) },
    { name: 'add-new-work-modal', path: '/add/search', act: (p) => addSearch(p, 'new researcher', NEW_TITLE) },
    { name: 'monitoring', path: '/monitoring' },
    { name: 'works', path: '/works' },
    { name: 'works-table', path: '/works', act: (p) => clickTexts(p, 'View', 'Table') },
    { name: 'works-overview', path: '/works', act: (p) => clickTexts(p, 'View', 'Overview') },
    { name: 'works-filter-menu', path: '/works', act: (p) => clickText(p, 'Filter') },
    { name: 'works-custom-filter', path: '/works', act: (p) => clickTexts(p, 'Filter', 'Custom Filters') },
    { name: 'unmapped-files', path: '/unmapped' },
    { name: 'researcher', path: researcherPage },
    { name: 'researcher-collections', path: researcherPage, act: (p) => clickText(p, 'Collections', { force: true }).catch(() => {}) },
    { name: 'researcher-history', path: researcherPage, act: (p) => clickText(p, 'History') },
    { name: 'researcher-search', path: researcherPage, act: (p) => clickText(p, 'Search') },
    { name: 'researcher-files', path: researcherPage, act: (p) => clickText(p, 'Files', { force: true }).catch(() => p.locator('text=/^Files/').first().click()) },
    { name: 'researcher-edit', path: researcherPage, act: (p) => clickText(p, 'Edit') },
    { name: 'researcher-delete', path: researcherPage, act: (p) => clickText(p, 'Delete') },
    { name: 'researcher-preview-rename', path: researcherPage, act: (p) => clickText(p, 'Preview Rename') },
    { name: 'researcher-manual-import', path: researcherPage, act: (p) => clickText(p, 'Manual Import') },
    { name: 'researcher-work-monitoring', path: researcherPage, act: (p) => clickText(p, 'Work Monitoring') },
    { name: 'researcher-work-editor', path: researcherPage, act: (p) => clickText(p, 'Work Editor') },
    { name: 'work', path: workPage },
    { name: 'work-search', path: workPage, act: (p) => clickText(p, 'Search') },
    { name: 'work-files', path: workPage, act: (p) => p.locator('text=/^Files/').first().click() },
    { name: 'work-edit', path: workPage, act: (p) => clickText(p, 'Edit') },
    { name: 'work-delete', path: workPage, act: (p) => clickText(p, 'Delete') },
    { name: 'calendar', path: '/calendar' },
    { name: 'calendar-ical', path: '/calendar', act: (p) => clickText(p, 'iCal Link') },
    { name: 'calendar-options', path: '/calendar', act: (p) => clickText(p, 'Options') },
    { name: 'queue', path: '/activity/queue' },
    { name: 'queue-options', path: '/activity/queue', act: (p) => clickText(p, 'Options') },
    { name: 'history', path: '/activity/history' },
    { name: 'history-details', path: '/activity/history', act: (p) => p.locator('[class*="details"] svg, [title="Details"]').first().click().then(() => p.waitForTimeout(1200)) },
    { name: 'history-filter-menu', path: '/activity/history', act: (p) => clickText(p, 'Filter') },
    { name: 'blocklist', path: '/activity/blocklist' },
    { name: 'wanted-missing', path: '/wanted/missing' },
    { name: 'wanted-cutoff-unmet', path: '/wanted/cutoffunmet' },
    ...['mediamanagement', 'profiles', 'quality', 'customformats', 'indexers', 'downloadclients', 'importlists', 'connect', 'metadata', 'tags', 'general', 'ui'].flatMap((s) => [
      { name: `settings-${s}`, path: `/settings/${s}`, advanced: true }
    ]),
    { name: 'settings', path: '/settings' },
    { name: 'settings-quality-profile', path: '/settings/profiles', act: (p) => p.locator('[class*="name"]:visible').first().click({ force: true }).then(() => p.waitForTimeout(1500)) },
    { name: 'settings-metadata-profile', path: '/settings/profiles', act: (p) => p.locator('div:text-is("Standard"):visible').first().click({ force: true }).then(() => p.waitForTimeout(1500)) },
    { name: 'settings-delay-profile', path: '/settings/profiles', act: (p) => p.locator('[class*="DelayProfile"] [title="Edit"], [class*="delayProfile"] button').first().click({ force: true }).then(() => p.waitForTimeout(1500)) },
    { name: 'settings-add-custom-format', path: '/settings/customformats', act: (p) => p.locator('[class*="addCustomFormat"], [class*="center"] svg').first().click({ force: true }).then(() => p.waitForTimeout(1500)) },
    ...['indexers', 'downloadclients', 'importlists', 'connect'].map((s) => ({
      name: `settings-${s}-add`, path: `/settings/${s}`, act: (p) => p.locator('[class*="add"]:visible').first().click({ force: true }).then(() => p.waitForTimeout(1500))
    })),
    { name: 'system-status', path: '/system/status' },
    { name: 'system-tasks', path: '/system/tasks' },
    { name: 'system-backup', path: '/system/backup' },
    { name: 'system-updates', path: '/system/updates' },
    { name: 'system-events', path: '/system/events' },
    { name: 'system-log-files', path: '/system/logs/files' },
    { name: 'not-found', path: '/no-such-page' }
  ];
}

(async() => {
  fs.mkdirSync(OUT, { recursive: true });

  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 1400, height: 1000 } });

  // The researcher and work used for links and sample rows: the first of each on the instance
  await page.goto(`${BASE}/`);
  await page.waitForTimeout(3000);
  const { researcher, work, data } = await page.evaluate(async(wanted) => {
    const get = (p) => fetch(`${window.Scholarr.apiRoot}/${p}`, { headers: { 'X-Api-Key': window.Scholarr.apiKey } }).then((r) => r.json());
    const researchers = await get('researcher');
    const chosen = researchers.find((a) => !wanted || a.researcherName.toLowerCase().includes(wanted.toLowerCase()));
    const works = await get('work');
    const mine = works.filter((b) => chosen && b.researcherId === chosen.id);
    const values = [
      ...researchers.flatMap((a) => [a.researcherName, a.sortName, a.disambiguation, a.overview]),
      ...works.flatMap((b) => [b.title, b.disambiguation, b.overview, b.collectionTitle, ...(b.versions || []).flatMap((e) => [e.title, e.publisher, e.overview])])
    ].filter(Boolean);

    return { researcher: chosen, work: mine[0], data: values };
  }, process.env.QA_RESEARCHER || '');

  if (!researcher || !work) {
    throw new Error('The instance needs at least one researcher with a work');
  }

  const sample = samples(researcher, work);

  // Sample data for empty pages; searches never reach a provider or indexer
  await fake(page, '**/api/v2/queue?*', sample.queue);
  await fake(page, '**/api/v2/history?*', sample.history);
  await fake(page, '**/api/v2/history/researcher?*', sample.history.records);
  await fake(page, '**/api/v2/history/work?*', sample.history.records);
  await fake(page, '**/api/v2/blocklist?*', sample.blocklist);
  await fake(page, '**/api/v2/wanted/missing?*', sample.wanted);
  await fake(page, '**/api/v2/wanted/cutoff?*', sample.wanted);
  await fake(page, '**/api/v2/calendar?*', sample.calendar);
  // The UI asks for /workFile; match any case
  await fake(page, /\/api\/v2\/workfile\?unmapped=true/i, sample.unmapped);
  await fake(page, /\/api\/v2\/workfile\?(researcherId|workId)=/i, sample.workFiles);
  await fake(page, '**/api/v2/release?*', sample.release);
  await fake(page, '**/api/v2/researcher/lookup?*', sample.researcherLookup);
  await fake(page, '**/api/v2/work/lookup?*', sample.workLookup);
  await page.route('**/api/v2/search?*', (route) => route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(route.request().url().includes('new%20researcher') || route.request().url().includes('new+researcher') ? sample.newSearch : sample.search) }));

  await page.route('**/api/v2/command', (route) => (route.request().method() === 'POST' ? route.fulfill({ status: 201, contentType: 'application/json', body: '{"id":0,"status":"queued"}' }) : route.continue()));

  const report = [];
  const list = screens(researcher, work);

  for (const [i, screen] of list.entries()) {
    const file = `${String(i + 1).padStart(2, '0')}-${screen.name}.png`;
    const entry = { name: screen.name, path: screen.path, screenshot: file, findings: [], error: null };

    for (let attempt = 1; attempt <= 2; attempt++) {
      entry.error = null;
      try {
        await page.goto(`${BASE}${screen.path}`);
        await page.waitForTimeout(3500);

        if (screen.advanced) {
          await clickText(page, 'Show Advanced').catch(() => {});
        }

        if (screen.act) {
          await screen.act(page);
        }

        await maskSecrets(page);
        await page.screenshot({ path: path.join(OUT, file), fullPage: true });
        entry.findings = await scan(page, data);

        if (screen.advanced) {
          await clickText(page, 'Hide Advanced').catch(() => {});
        }

        await closeModal(page);
      } catch (e) {
        entry.error = e.message.split('\n')[0];
        await page.screenshot({ path: path.join(OUT, file), fullPage: true }).catch(() => {});
        await closeModal(page);
      }

      if (!entry.error) {
        break;
      }
    }

    report.push(entry);
    console.log(`${file}: ${entry.error ? `ERROR ${entry.error}` : `${entry.findings.filter((f) => !f.known).length} findings, ${entry.findings.filter((f) => f.known).length} known`}`);
  }

  fs.writeFileSync(path.join(OUT, 'report.json'), JSON.stringify({ base: BASE, date: new Date().toISOString(), researcher: researcher.researcherName, screens: report }, null, 2));
  await browser.close();
})();
