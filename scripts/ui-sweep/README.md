# UI sweep for QA passes

`sweep.js` visits every page of a running Scholarr, opens the main modals and menus, takes a
screenshot of each screen and flags leftover Readarr wording (book, author, edition, series, Calibre,
audio formats and so on) in visible text, input values, placeholders, tooltips and options. Text that
is library data, such as paper titles and abstracts, is skipped. Flags already tracked by an issue are
marked with it (see `KNOWN` in the script).

Pages that are empty on a test instance (queue, history, blocklist, wanted, files, calendar, search
results) get sample rows by rewriting API responses in the browser. Nothing is saved, and no metadata
provider or indexer is called. The API key and email addresses are masked in screenshots.

## Run it

```sh
cd scripts/ui-sweep
npm ci
npx playwright install chromium
QA_BASE_URL=http://127.0.0.1:7979 QA_RESEARCHER=Hayajneh node sweep.js output/phase-3
```

- The instance needs at least one researcher with a work, and must let the UI load without a login
  (Settings → General → Authentication Required: Disabled for Local Addresses, from the same machine).
- `QA_RESEARCHER` picks whose pages are visited (part of the name); the default is the first researcher.
- The output folder gets one PNG per screen and `report.json` with the flags.

This is a development tool: it is not part of the build or CI. Playwright is Apache-2.0.
Each pass writes its checklist and findings to `docs/qa/phase-<N>.md`.
