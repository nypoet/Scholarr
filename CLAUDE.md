# Scholarr

Scholarr is a self-hosted *arr for scholarly papers, forked from Readarr (GPL-3.0).
It monitors researchers, venues and topics; finds new papers; downloads the best
available version; and upgrades preprints to published versions.

The full design and roadmap live in the design doc. Read it before planning any change:

@docs/design.md

## How we work

- One GitHub issue = one branch = one pull request. Never mix unrelated changes.
- Branch names: `phase-<N>/<short-name>` (e.g. `phase-0/rebrand-ui-strings`).
- Before writing code, post your plan (files to touch, approach, tests) and wait for approval.
- Keep PRs small: aim for under ~400 changed lines. Split larger work into follow-up issues.
- Every PR adds or updates tests. Run the full build and test suite before opening the PR.
- PR description: link the issue (`Closes #N`), summarize what changed and why, list how it was tested.
- Never push to `main` directly. Never merge your own PRs; the maintainer reviews and merges.
- Explain unfamiliar areas of the codebase to the maintainer when asked.

## Build and test

<!-- Fill this section in with /init after the first clone; verify every command runs. -->
- Backend build: TODO
- Frontend build: TODO
- Tests: TODO
- Run locally: TODO

## Rules that always apply

### Licensing and branding
- Scholarr is GPL-3.0. Keep every existing copyright and license header.
- No Readarr or Servarr names, logos, icons or URLs in user-facing text, images or docs.
  Internal namespaces (e.g. `NzbDrone.*`) may stay until a dedicated rename issue says otherwise.
- Remove anything that contacts Servarr infrastructure: analytics, update checks, the BookInfo
  metadata service.

### Domain language (Phase 2 onward)
- Author → Researcher, Book → Work, Edition → Version, Series → Collection.
- Until Phase 2 lands, do not rename domain types unless the issue asks for it.

### Metadata providers
- The local database is the source of truth. The UI never waits on an outside provider.
- Every provider call goes through one shared rate limiter per provider:
  - arXiv: at most 1 request every 3 seconds, one connection, across the whole app.
  - Crossref: send `mailto` (polite pool); stay under 10 requests/second for single records.
  - OpenAlex: API key required; batch DOI lookups (up to 100 per call); respect the daily budget.
- Honor `Retry-After`, back off on 429/503, add jitter.
- Set a User-Agent: `Scholarr/<version> (+<repo URL>; mailto:<configured email>)`.

### Security
- Downloads from URLs found in metadata must refuse private, loopback, link-local and
  cloud-metadata addresses (10/8, 172.16/12, 192.168/16, 127/8, 169.254/16, ::1, fc00::/7),
  re-check after every redirect, and allow only http/https.
- Validate downloaded files (PDF magic bytes, size cap) before import. Never execute them.
- Never log API keys or secrets. Redact them in log exports.
- Only legal open-access sources are built in. Do not add shadow-library sources.

### Dependencies
- Do not add a new dependency without saying why in the PR and checking its license is
  GPL-3.0-compatible.
