# Scholarr

Scholarr is a self-hosted *arr for scholarly papers, forked from Readarr (GPL-3.0).
It monitors researchers, venues and topics; finds new papers; downloads the best
available version; and upgrades preprints to published versions.

The full design and roadmap live in `docs/design.md`. Read it before planning any change.

## How we work

- No pull requests.
- One GitHub issue = one branch. Never mix unrelated changes.
- Branch names: `phase-<N>/<short-name>` (e.g. `phase-0/rebrand-ui-strings`).
- Before writing code, post your plan (files to touch, approach, tests) and wait for approval.
- Keep each change small: aim for under ~400 changed lines. Split larger work into follow-up issues.
- Every change adds or updates tests. Run the full build and test suite before merging.
- Commit messages: summarize what changed and why, and how it was tested. Put `Closes #N` in the
  last commit so the issue closes when it reaches `main`.
- Push the branch and wait for CI to pass. `main` requires the "Build and test" check, so GitHub
  rejects a push of any commit that has not passed it on its branch. Amending or rebasing makes a
  new commit, which must pass again.
- When the work is done and CI passes, summarize it and wait for the maintainer's go-ahead, then
  fast-forward `main` to the branch, push `main`, and delete the branch.
- Push with the maintainer's GitHub account (the git and `gh` login already on this machine).
  Do not set up other accounts, bots or tokens.
- Force-pushing is allowed on work branches. Force-push `main` only when the maintainer asks.
- Explain unfamiliar areas of the codebase to the maintainer when asked.

## Build and test

- Toolchain: .NET SDK 6.0.427 in `~/.dotnet` (from Microsoft's `dotnet-install.sh`) and Yarn 1.22
  via `corepack enable --install-directory ~/.local/bin`. If `dotnet` is not found, prefix commands
  with `export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"`.
- Backend build: `./build.sh --backend -r linux-x64 -f net6.0` (a few minutes; output in `_output/`,
  test package in `_tests/`). Without `-r`/`-f` it builds for 10 platforms and can fill the disk.
  If a build fails with "invalid data" in `project.assets.json`, delete `_temp/` and rebuild.
- Frontend build: `./build.sh --frontend` (about 1 minute; output in `_output/UI/`). Works on Node 22
  although the repo pins Node 20.
- Tests: `TEST_DIR=./_tests/net6.0/linux-x64 ./test.sh Linux Unit Test` after a backend build.
  Results in `TestResult.xml`. All tests should pass; any failure is a real regression.
- Frontend tests: `yarn test` (Jest; files named `*.test.js`/`*.test.ts(x)` next to the code, importing
  `describe`, `it`, `expect` and `jest` from `@jest/globals`).
- Run long builds and test runs in the background; they can outlast a session.
- Run locally: build the backend, then the frontend (a backend build wipes `_output/UI`), link
  `_output/UI` into `_output/net6.0/linux-x64/`, and start
  `./_output/net6.0/linux-x64/Readarr -nobrowser -data=<folder>`. Put a `config.xml` with
  `<BindAddress>127.0.0.1</BindAddress>` and a free `<Port>` in the data folder first. The app makes
  no outbound requests until a metadata provider, indexer or download client is configured.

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
- Do not add a new dependency without saying why in the commit message and checking its license is
  GPL-3.0-compatible.
