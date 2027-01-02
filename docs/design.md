# Scholarr — Design Doc & Roadmap

Nov 12, 2026

## Summary

Scholarr is a self-hosted \*arr for scholarly papers. It monitors researchers, venues and topics, finds new papers, downloads the best available version, and upgrades preprints to published versions automatically. It looks and is configured like Radarr, Sonarr and Readarr, and works with Prowlarr.

**Name:** Scholarr. Check that the container image names (`ghcr.io/<owner>/scholarr`, Docker Hub `scholarr`) are free before the first release. Fallback names: Paperarr, Citarr.

**Approach in one line:** fork Readarr's GPL-3 codebase, replace its dead metadata layer with OpenAlex, Crossref and arXiv, and rename its domain from books to papers. That reuses the Servarr UI and settings, which a from-scratch rewrite would spend months rebuilding.

## Decision: fork Readarr, don't start from scratch

The GUI and settings must match Radarr, Sonarr and Prowlarr, and the only practical way to get that UI is to reuse the Servarr code. Readarr is the right base because its model (Author → Book → Edition) maps almost one-to-one onto papers.

| Option | What it gives | Cost | Verdict |
| --- | --- | --- | --- |
| Fork [Readarr](https://github.com/Readarr/Readarr) (archived Jun 27, 2025, GPL-3.0) | Servarr UI, settings pages, quality profiles, indexers, download clients, import pipeline, renaming, API | C#/.NET backend; metadata layer must be replaced | **Recommended** |
| Fork a maintained Readarr fork (e.g. Bookshelf) | Same as above plus community fixes since 2025 | Inherits their choices; must confirm license and activity | Evaluated in Phase 0 (ADR 0001) |
| New backend + copy the Servarr React frontend | Free choice of stack (FastAPI or Go) | Every API the UI calls must be re-implemented; months of work | No |
| Clean-room look-alike | No GPL obligation | The whole UI is rebuilt by hand and will never match exactly | No |

**What forking requires:**

- Scholarr must stay GPL-3.0, with the original copyright notices kept.
- Replace all Readarr and Servarr names, logos and icons with Scholarr's own. The code license doesn't cover their branding.
- Strip anything that phones home to Servarr: analytics, the update service, and the dead BookInfo metadata endpoint.

**Free wins from staying API-compatible with Readarr:**

- Prowlarr already syncs indexers to Readarr as a built-in app type. If Scholarr keeps Readarr's indexer API, it may be possible to add it in Prowlarr as a "Readarr" app and get indexer sync with zero Prowlarr changes. Verified in Phase 3 (#66): Prowlarr checks neither the app name nor the version, and sync works ([prowlarr.md](prowlarr.md)).
- Homepage, Homarr and Notifiarr already have Readarr widgets and integrations.

**Known costs:**

- The backend is C#/.NET, so contributors need the .NET toolchain.
- Readarr is an older Servarr base. Sonarr v5 has since moved to .NET 10 and a fully TypeScript frontend. Pulling those upgrades in is optional, later work.

## Concept mapping: Readarr → Scholarr

Every Readarr concept has a paper equivalent, so the rename is mostly mechanical. The one real redesign is quality: for papers, quality means which version you have, not file format alone.

| Readarr | Scholarr | Identified by | Notes |
| --- | --- | --- | --- |
| Author | Researcher | ORCID, OpenAlex author ID | Monitor a person; all their works appear |
| Series | Collection | Venue (journal/conference), arXiv category, saved search | Monitor a venue or topic, not just people |
| Book | Work | DOI, arXiv ID, OpenAlex work ID | One logical paper |
| Edition | Version | arXiv vN, accepted manuscript, published version | OpenAlex tags each copy as submitted, accepted or published |
| Book file | Paper file | Local path + hash | PDF first; HTML and TEI XML later |
| Metadata profile | Metadata profile | — | Filter by work type (article, preprint, thesis, dataset), language, year, min citations |
| Quality profile | Quality profile | — | Version ladder, below |
| Import list | Import list | — | ORCID, OpenAlex query, arXiv category feed, Zotero collection |
| Root folder | Library folder | — | Unchanged |
| Naming tokens | Naming tokens | — | `{Year}` `{First Author}` `{Short Title}` `{DOI}` `{Venue}` `{Citekey}` |

**Quality ladder (default profile, lowest to highest):**

1. PDF (unknown version): a release or file whose name doesn't say which version it is
2. Preprint PDF, with the arXiv version as its revision, so v3 replaces v2; a preprint from elsewhere (preprints.org, SSRN) has no version and any arXiv copy replaces it (#70)
3. Accepted manuscript PDF
4. Published version PDF

The default profile, *Papers*, grabs whatever is available now, sets the cutoff at *Published version*, and keeps upgrading until it gets there. This is the same behavior as Radarr replacing 720p with 1080p, and it is Scholarr's headline feature.

The version comes from the release or file name: an arXiv ID with a version (`2511.02864v3`), or words such as "accepted manuscript", "AAM", "postprint", "published version" or "version of record". A newer arXiv version always replaces an older one, whatever the setting for propers and repacks. PDF validation (#65) will recognise the version from the first page when the name doesn't say. EPUB, MOBI and AZW3 stay available without a version (version-aware formats: #67), and the audio qualities stay for a profile of your own (the ready-made *Audiobook* profile is gone, #124). Naming tokens: `{Version Type}` (Preprint, Accepted or Published) and `{Version}` (a preprint's `v3`).

## Metadata architecture

Readarr died because one closed metadata server was required for everything. Scholarr's rule: **the local database is the source of truth, and no outside provider is ever required.** Providers only fill in and refresh records.

**Providers (as of 2026-11-12):**

| Provider | Role | Access | Limits to respect |
| --- | --- | --- | --- |
| [OpenAlex](https://developers.openalex.org/api-reference/authentication.md) | Primary: researchers, works, venues, open-access copies, version tags | Free API key, required since Feb 13, 2026 | $1/day free usage per key; single lookups by ID or DOI are free; batch up to 100 DOIs per call; free CC0 snapshot for offline use |
| [Crossref](https://community.crossref.org/t/refining-rest-api-limits-for-improved-stability-and-reliability/16137) | Fallback and check on DOI metadata | No key; send `mailto` for the polite pool | Single record 10/s polite (5/s public); searches and filters much lower |
| [arXiv](https://casrai.org/guides/arxiv-api) | Preprints, version history, new submissions by category | No key | 1 request every 3 seconds, one connection, across all machines; CC0 metadata |
| Semantic Scholar | Optional enrichment (citation graph) | Optional key | Tried in Phase 5 and skipped: it filled too few gaps |

Unpaywall is not listed separately: it is now just an older format over the same OpenAlex data ([OpenAlex help](https://help.openalex.org/access/unpaywall.md)).

**Design rules:**

1. **Stub first, fill later.** Adding a researcher or work writes a local record immediately from whatever ID the user gave. Metadata is fetched by a background job. The UI never waits on a provider, so an outage degrades freshness but never blocks use.
2. **One provider interface.** Each provider implements the same interface Readarr's BookInfo proxy implemented (author lookup, book lookup, search). Swapping or adding a provider touches only its own class.
3. **One global rate limiter per provider**, shared by every worker and job. Honor `Retry-After`, back off on 429, and add jitter. arXiv's limit applies across all machines, so this is not optional.
4. **Merge with precedence.** For each field, pick the first available value in a fixed order: OpenAlex → Crossref → arXiv, except that arXiv's abstract wins for preprints. Store which provider each value came from. The order is not a setting: OpenAlex already carries Crossref's data, so the other providers only fill gaps. A switch and order for optional extra providers can come with them.
5. **Budget awareness.** Show the OpenAlex daily usage on the System → Status page (OpenAlex exposes a `/rate-limit` endpoint). Default refresh intervals stay well inside the free tier.
6. **Offline mode (later).** Optional import from the OpenAlex snapshot for heavy users who want zero API dependence.

## Download sources

Most papers come from direct HTTP downloads, not torrents or Usenet. Readarr only knows two download protocols, so Scholarr adds a third, **Direct**. This is the biggest backend change in the project.

| Protocol | Sources | Handled by |
| --- | --- | --- |
| Direct (new) | The **Open Access** indexer: arXiv PDFs and open publisher and repository copies from OpenAlex that Scholarr already stores; PMC copies from NIH's cloud service (#75); OpenAlex's cached PDF when a copy's own link refuses Scholarr (#69) | The built-in **Direct** download client; no external client |
| Torrent | Indexers via Prowlarr (Torznab) | qBittorrent, Transmission, Deluge, etc. (inherited) |
| Usenet | Indexers via Prowlarr (Newznab) | SABnzbd, NZBGet (inherited) |

**How Direct works (#64):** the Open Access indexer offers each open copy that has a direct PDF link as a release, using only the local database. A release names its work by ID, so it is never matched by title, and its title carries the version (so the quality ladder from #52 applies) and the host (so one failed copy is blocklisted without blocking the others). It takes part in searches and in RSS sync, where it offers open copies of monitored works that are missing or below the cutoff, newest first, at most 100 per sync. The Direct client fetches through the safe downloader into its download folder (by default `downloads` in Scholarr's data folder), one folder per download, so finished files survive a restart and an interrupted one starts again. arxiv.org shares the arXiv metadata limit; any other host gets one download at a time, and at most two run at once; 429 and 503 are retried after Retry-After with jitter. A file that doesn't start with `%PDF-` fails and the next copy is tried. The imported file is attached to the Version it came from. Delay profiles have a Direct switch and delay; both the indexer and the client are added and turned on by default.

**PMC copies (#75):** the PMC website answers automated downloads with a reCAPTCHA page, so Direct never uses it. A PMC or Europe PMC link is fetched from NIH's PMC Cloud Service on AWS (`pmc-oa-opendata.s3.amazonaws.com`), which NIH names for automated retrieval; it is free and needs no login. Direct lists the article's version folders, takes the newest, reads its JSON record, downloads the PDF through the safe downloader and checks the MD5 the record gives. A record marked as an author manuscript is the Accepted version, so it is refused for a Published release, and the other way round. OpenAlex often lists an open PMC copy with no PDF link; such a copy gets the PMC link, so the Open Access indexer offers it. When any other copy fails, Direct tries the work's open PMC copy of the same version before OpenAlex's cached copy, because PMC costs nothing.

**Plain http (#76):** some small publishers serve PDFs only over plain http. The Direct client's *Allow downloads over plain http* setting is off by default: an http link is then tried over https on the same host and refused if that fails, as is any redirect to http, with a message naming the setting. On, Direct follows http links and redirects from https to http. Either way every hop is checked against private and cloud-metadata addresses, and the file must pass PDF validation.

**MDPI's file server (#77):** www.mdpi.com refuses Scholarr's downloads (an anti-bot wall), but MDPI's file server serves the same CC BY PDFs at `mdpi-res.com/d_attachment/{name}/{name}-{VV}-{NNNNN}/article_deploy/{name}-{VV}-{NNNNN}.pdf`. The layout is undocumented. Volume and article number come from the DOI (`10.3390/fi17010013` is volume 17, article 13) or the www.mdpi.com link. The journal's web name is guessed: a short built-in list of exceptions (Applied Sciences is `applsci`), then the journal title without spaces (`futureinternet`), then the DOI code (`jsan`); a 404 moves on to the next guess. Requests to the file server are at least 2 seconds apart across the app, as MDPI asks. An open MDPI copy that OpenAlex lists with only its DOI gets the DOI as its link, so it is offered too. If every guess fails, the work's PMC copy and then OpenAlex's cached copy are tried. It is a setting on the Direct client, *Use MDPI's file server*, on by default; off, MDPI links are fetched as they are.

**Crossref text-mining links (#78):** publishers list full-text links on their Crossref records, and the ones offered for text mining sometimes sit on a site without a bot wall (EAI's journal site serves the EUDL papers that eudl.eu hides behind a Cloudflare challenge). When a copy's own link fails and the work's PMC copy doesn't help, Direct looks the work's DOI up on Crossref (free, through the shared Crossref limit, with the contact email) and tries its text-mining PDF link of the same version (`vor` for Published, `am` for Accepted), before OpenAlex's paid cached copy. Only text-mining links are used: similarity-checking links are given to Crossref for its plagiarism checks, not offered for downloading. Only works with an open copy of that version qualify, so nothing that isn't open is fetched. Links on hosts that need a key (Wiley, Elsevier) are skipped; Wiley has its own step (#80) and Elsevier waits for #85. Plain-http links follow the plain-http setting. It is a setting on the Direct client, *Use Crossref text-mining links*, on by default.

**Wiley TDM token (#80):** Wiley's text-and-data-mining API (`api.wiley.com/onlinelibrary/tdm/v1/articles/{DOI}`) serves a paper's published PDF to anyone with a free Wiley token who has accepted Wiley's TDM terms. A user may enter their own token in Settings → Metadata; it is stored in config.xml, hidden in the API and the web UI, and never logged. When a copy's own link fails and the work's DOI is Wiley's (10.1002, 10.1111, 10.1113, 10.1046, 10.1034), Direct asks the API after the PMC copy and before the Crossref link and OpenAlex's paid cached copy, for the published version only. The token header goes only to api.wiley.com over https, never after a redirect to another host, and is never stored with the download. At most one request every 10 seconds, one at a time. 

**Wiley papers that aren't open access (#84):** with a Wiley token and *Also try Wiley papers that aren't open access* (Settings → Metadata, off by default), the Open Access indexer also offers Wiley's published PDF for each wanted Wiley work with no open published copy to download, including works with only an open preprint or accepted manuscript, so it is an upgrade path. The offer links to the TDM API (no token in the link) and is titled `[Published Version, Wiley TDM, needs access]`; the file is attached to the work's published version. Wiley sends it only to a network with access to the paper. A refusal is not retried through other sources (none has an open published copy); the release is blocklisted until removed, with a plain reason ("Wiley refused this paper (403): this network has no access to it…") in Activity → Blocklist and History.

**OpenAlex's cached copy (#69):** some hosts (MDPI, preprints.org) refuse Scholarr's downloads. When a copy's own link fails, Direct looks the work up on OpenAlex (free) and, if the work is open access, OpenAlex holds a cached PDF of it, and the work's best open copy is the same version as the failed copy, downloads `content.openalex.org/works/{id}.pdf` instead, through the safe downloader and the OpenAlex rate limit. A cached PDF costs $0.01 of the daily budget (a free key gets $1, about 100 PDFs), so the fallback is skipped when a PDF would leave less than $0.25, keeping the rest for metadata. arXiv copies are never replaced this way. The file is imported as the copy that failed. It is a setting on the Direct client, on by default, and needs an OpenAlex API key, which never appears in the queue, `download.json` or logs. The PDFs keep their publishers' copyright; OpenAlex grants no extra rights.

**Prepaid OpenAlex credit (#79):** OpenAlex spends the free $1 a day first and bought (prepaid) credit only once it is gone, and reports both (`x-ratelimit-remaining-usd`, `x-ratelimit-prepaid-remaining-usd`). *Prepaid credit per day* in Settings → Metadata caps the bought credit Scholarr may spend a day, for cached PDFs and metadata alike; it is $0 by default, keeping Scholarr to the free budget. What Scholarr may spend today is the free budget left plus prepaid credit within the cap. Cached PDFs stop when one would leave less than $0.25 of that for metadata; OpenAlex calls pause when the free budget is under $0.01 and the cap is used up, until the budget resets. Prepaid spending is counted from the credit going down between reports (a purchase isn't spending) and stored with the day's cached PDF count, so a restart doesn't reset the cap. A health warning shows while cached PDFs are stopped or calls are paused. Settings → Metadata shows prepaid credit left and spent today. System → Status has an *OpenAlex budget* block (#83) with the same figures in dollars, the cached PDFs fetched today, and whether cached PDFs are stopped or calls paused; it refreshes when either changes.

**Which copy a work takes (#64):** Edit work → Version is either **Best available** (the default) or one copy. Best available lets any copy be grabbed and imported, and the work's monitored Version moves to the copy whose file was imported, so later upgrades compare against it. A pinned copy is the only one the Open Access indexer offers and the only one imported. Each work still has exactly one monitored Version.

**Direct downloader requirements:**

- Shows up in Activity → Queue like any other download, with progress, retries and failure handling.
- Validates every file before import: real PDF magic bytes, size limits, and the expected DOI or title on the first page where possible.
- Applies the egress rules in the security section, since provider metadata can contain arbitrary URLs.

**Legal posture:** Scholarr ships with legal sources only: open-access copies, and publisher APIs used with the user's own token and entitlement (#84). Shadow libraries are not built in, named in the README, or configured by default. Users can still add any Torznab/Newznab indexer through Prowlarr, the same way every \*arr works. This keeps the project defensible.

## UI and settings parity

Because Scholarr is a fork, the layout, navigation, settings pages and API shape stay Servarr-identical. What changes is wording, paper-specific fields, and branding.

| Area | Stays the same | Changes |
| --- | --- | --- |
| Navigation | Library, Calendar, Activity, Wanted, Settings, System | Library lists Researchers and Collections instead of Authors and Series |
| Library detail page | Poster grid, table and overview views; monitor toggles; interactive search | Cards show title, authors, venue, year, DOI badge, version badge, citation count; abstract on the detail page |
| Calendar | Same component | Shows new publications and new arXiv versions |
| Wanted | Missing and Cutoff Unmet | Cutoff Unmet = papers you have only as a preprint |
| Settings → Media Management | Root folders, renaming, permissions, recycle bin | Paper naming tokens (concept mapping section) |
| Settings → Profiles | Quality, metadata, delay and release profiles | Version-based quality ladder; metadata profile filters by work type |
| Settings → Indexers / Download Clients | Unchanged | Adds the Direct protocol and the built-in direct downloader |
| Settings → Import Lists | Same pattern | ORCID, OpenAlex saved search, arXiv category, Zotero collection |
| Settings → Connect | Notifications (Discord, ntfy, webhooks, etc.) | Adds Zotero and Paperless-ngx as "on import" targets (Phase 5) |
| Settings → Metadata | — | New section: provider keys (OpenAlex), contact email (Crossref/arXiv User-Agent), the fixed provider order, daily budget |
| Branding | — | New name, logo, favicon and accent color; no Readarr or Servarr marks anywhere |

New screens are built from the existing Servarr components, so they look native without new design work.

## Security-first: what sets Scholarr apart

Security is a design goal from the start, not a later add-on.

| Area | Control |
| --- | --- |
| Egress (SSRF) | Every link from metadata goes through one safe downloader that reaches only public internet addresses: it refuses private, loopback, link-local, cloud-metadata and other special-purpose addresses (RFC 1918, 127/8, 169.254/16, ::1, fc00::/7 and more), connects only to addresses it checked, re-checks after every redirect, allows only http/https, and caps size and time. Download clients and indexers you configure are not affected ([egress.md](egress.md)) |
| File safety | Every import checks the file first (#65): its first bytes must match its type (PDF, EPUB, MOBI/AZW3 and each audio format; raw AAC has none), a PDF must open and not be password-locked, and it must be under Maximum Document Size (200 MB, also the Direct download limit) or Maximum Audio Size (4 GB). A downloaded PDF's first page is also read (PdfPig, time-limited): it is refused only when that page names a different DOI or arXiv ID and the work's title isn't on it; a page that confirms nothing is imported and logged. A download whose files all fail is marked failed, blocklisted and replaced. Downloaded content is never executed; optional ClamAV hook |
| Authentication | Auth on by default (Forms or Basic); external auth via Authentik forward-auth documented; native OIDC in Phase 6 |
| Secrets | API keys stored hashed or encrypted at rest; never logged; redacted in log exports |
| Supply chain | CodeQL, Dependabot, secret scanning, Trivy image scan, SBOM (Syft), cosign-signed images on GHCR |
| Repo hygiene | Branch protection on `main`, required checks, signed commits, `SECURITY.md` with a disclosure contact |
| Container | Non-root user, read-only root filesystem where possible, minimal base image, `HEALTHCHECK` |
| Tests | Every change adds or updates tests; CI fails without them |

The egress rule is a Layer 3 deny list enforced in the app. Deployments should mirror it with a firewall rule for the container's network.

## Roadmap

Seven phases, each ending in a gate that can be demonstrated. Each task becomes a GitHub issue, and each phase is a GitHub milestone. Don't start the next phase until the previous gate passes.

### Phase 0: Foundation

Gate: a rebranded Scholarr builds in CI, runs in Docker on a test host, and shows the Readarr UI under the new name.

- [x] Compare the Readarr archive with active forks (Bookshelf, others). Check license, last commit, .NET version, test health. Write the choice in `docs/adr/0001-base.md`.
- [x] Create the GitHub repo, branch protection on `main`, required checks, issue labels (owner, `phase:N`), and milestones.
- [x] Fork, rename, and rebrand: app name, logo, strings, ports, Docker image name. Keep the GPL headers.
- [x] Remove analytics, the Servarr update service, and the BookInfo metadata calls (stub them).
- [x] GitHub Actions: build, test, CodeQL, Dependabot, multi-arch image to GHCR.
- [x] Write the contributor conventions and templates.
- [ ] Deploy a test instance behind Caddy with Authentik forward-auth (#12, moved to Phase 6).

### Phase 1: Metadata swap

Gate: add a researcher by ORCID and see their real works, with no BookInfo calls anywhere.

- [x] Python script (`scripts/metadata-samples/fetch_samples.py`) that calls OpenAlex, Crossref and arXiv for a few well-known researchers. Save sample JSON responses as test fixtures.
- [x] Write the field-mapping table (OpenAlex field → Scholarr field) in `docs/metadata-mapping.md`.
- [x] OpenAlex provider behind the existing metadata interfaces, with the global rate limiter and fixture-based tests.
- [x] Crossref and arXiv providers, plus merge-with-precedence logic.
- [x] Stub-first add flow with background refresh.
- [x] Settings → Metadata page (keys, contact email, provider order shown, budget display).

### Phase 2: Domain rename

Gate: the UI says Researcher / Work / Version everywhere, and paper fields show on every page.

- [x] Rename Author/Book/Edition to Researcher/Work/Version in the UI and API; database migration for new fields (DOI, arXiv ID, venue, abstract, citation count, OA status).
- [x] Paper naming tokens and the renamer.
- [x] Metadata profiles filtering by work type, year and language.
- [x] Manual QA pass with a checklist; file issues for anything still saying "book" or "author".

Done in December 2026. Moved to later issues: co-authors (#50), paper fields on cards (#51),
version-based quality definitions replacing the e-book and audio qualities (#52), CSL-JSON export
(#53), API v2 names and dropping Readarr's routes (#54), researcher stats (#59), removing the dormant
Calibre, audio-tag and Retag backend (#60, done in Phase 3: files' tags are read to identify them,
never written) and writing metadata into PDFs (#61).

### Phase 3: Acquisition

Gate: a monitored researcher publishes, and Scholarr grabs and imports the PDF with no manual steps.

- [x] Direct download protocol and the built-in downloader, showing up in Activity → Queue.
- [x] Egress (SSRF) protection, with tests that try to reach 10.0.0.1, 169.254.169.254, and redirect chains.
- [x] Version-based quality definitions and the default profile.
- [x] Test adding Scholarr to Prowlarr as a Readarr-type app. If Prowlarr rejects it, adjust the API to satisfy it.
- [x] PDF validation on import (#65; a valid PDF it wrongly rejects: #73).

**Gate shown on the dev instance on 2026-12-11 (#72).** Thaier Hayajneh was monitored for new
works only, his newest open-access work (MalScore, 2025) was deleted, and one researcher refresh
stood in for the daily one. It came back as a new monitored work; Scholarr searched on its own,
MDPI refused the published copy (403), and Direct fetched OpenAlex's cached copy (#69), which was
imported as the published version, 7 seconds after the refresh, with no other step. Then all 93 of
his missing works were monitored and left to RSS sync: 16 open copies grabbed, 15 imported, one
refused by the import check although it is a valid PDF (#73). Only one of the 16 publisher links
served the PDF to Scholarr; the other 15 came from OpenAlex's cache ($0.15 of the daily budget).

**Download sources, after the gate.** The publishers that refused Scholarr (MDPI, Wiley,
ScienceDirect, EUDL, PMC) all sit behind anti-bot walls that refuse any client that is not a real
browser, however it identifies itself. Scholarr never pretends to be a browser. Instead it uses
legal routes that accept automated downloads, in this order (decided 2026-12-12):

- [x] PMC copies from NIH's PMC Cloud Service (#75).
- [x] Optional plain http for Direct's PDF downloads, off by default (#76).
- [x] MDPI PDFs from MDPI's file server, mdpi-res.com (#77).
- [x] Crossref text-mining links, such as EAI's journal site for EUDL papers (#78).
- [x] OpenAlex prepaid credit with a daily cap (#79).
- [x] OpenAlex budget block on System → Status (#83).
- [x] Optional Wiley TDM token for publisher full text (#80).
- [x] Offer Wiley papers with no open published copy through the Wiley token (#84).
- [ ] Optional Elsevier API key for publisher full text (#85).

Then co-authors (#50), before Phase 4. A work keeps one home researcher, who decides its folder and
quality profile; its full author list is stored next to that:

- [x] Store every author of a work and send them through the API (#87).
- [x] Show a work's authors on its page and in lists (#88).
- [x] Naming tokens `{Work FirstAuthor}` and `{Work Citekey}` (#89).
- [x] Show and count shared works under every linked researcher (#90).
- [x] Monitor and search shared works for any linked researcher (#92).
- [x] Hand shared works over when their home researcher goes (#93).
- [x] Choose which researcher's folder holds a shared work's file (#91).
- [x] Say in the delete dialog that shared works go to a co-author (#94).
- [x] Delete the folders when several researchers are deleted with the box ticked (#96).
- [x] Change the home researcher of many works at once (#95).

### Phase 4: Upgrades and import lists

Gate: a paper imported as a preprint is replaced by the published version automatically.

- [x] Upgrade logic and Wanted → Cutoff Unmet for preprint-only papers (#99). arXiv is asked about monitored works weekly, so a new `vN` replaces the old one too.
- [x] Merge a preprint with its published paper when OpenAlex lists them separately (#100).
- [x] Show merged works, and split a wrong merge (#101).
- [x] Researchers with only the works you add, not all of theirs (#106).
- [x] Import list: OpenAlex search, by words, journal, institution or a pasted link (#102).
- [x] New README, changelog and a tidier top folder (#107).
- [x] Wiki with the user guides, copied from `docs/wiki/` (#108).
- [x] Wiki: the basics (#110).
- [x] Wiki: a page for each settings screen (#111).
- [x] Wiki: every health warning explained, and linked from the Status page (#112).
- [x] Remove three settings that did nothing, and correct three help texts (#113).
- [ ] Import list: ORCID (#103), parked: it would add very little. arXiv category feed later (#105).
- [x] Calendar: a list of recent papers, by publication date or day found (#104).
- [x] Calendar: entries for new arXiv versions and journal versions (#114).
- [x] Calendar: working Search for Missing, and two dead options removed (#115).
- [x] Rename Readarr and NzbDrone to Scholarr in the code (#109), in four steps:
  - [x] Setting names, saved screen choices and progress messages.
  - [x] Readarr: the program, projects, build scripts and image.
  - [x] NzbDrone: folders and namespaces.
  - [x] Leftovers, and a test that keeps the old names out.
- [x] Scholarr's own names in the API, code and database (#54, #116). `/api/v1` keeps Readarr's names
  for good; `/api/v2` has the new ones.
- [x] PostgreSQL works again, as an experimental choice (#117).
- [x] Wiki: the API, with every call (#134).

### Phase 5: Integrations

Gate: an imported paper appears in Zotero and in Homepage.

- [x] Zotero (Web API) sync as a Connect target and import list.
- [x] Paperless-ngx Connect target.
- [x] Verify Homepage and Homarr Readarr widgets work against Scholarr; document the setup (#134).
- [x] (Optional) Semantic Scholar enrichment: tried and skipped. Of 166 works without an abstract, it had one for 6.

### Phase 6: Hardening and v0.1.0 release

Gate: tagged v0.1.0 with signed images, SBOM, docs site, and a demo screenshot set.

- [ ] Trivy scan, SBOM, and cosign signing in the release workflow; `SECURITY.md`.
- [ ] Native OIDC login.
- [ ] README, quick-start `docker-compose.yml`, screenshots.
- [ ] Announce the release.

## Risks and open questions

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Readarr's codebase is large and unfamiliar | Slow start; hard-to-review changes | Small, focused changes; Phase 0 ADR compares bases |
| Prowlarr rejects Scholarr as a Readarr-type app | No automatic indexer sync | Tested with Prowlarr 3.1 (#66) and 3.2 (#134): accepted, no changes needed. `ProwlarrSyncFieldsFixture` guards the indexer fields it sets; if a later Prowlarr changes its checks, fall back to querying its search API directly (Librarr does this) |
| OpenAlex pricing or limits change again | Refresh jobs slow down or stop | Stub-first design; Crossref fallback; snapshot import |
| arXiv returns 429s even within limits | Missed new versions | Global limiter, backoff, and OAI-PMH or RSS for bulk category monitoring |
| Name collision with another project called scholarr | Search and image-name confusion | Check container registries before the first release; fallback names ready |

**Open questions:**

- Which base: the Readarr archive or a maintained fork? (Phase 0 ADR)
- Host the repository under a personal account or a GitHub organization?
- Support multiple file types per work (PDF + supplementary data) in v0.1, or later?

## Sources

- [Readarr repository (archived, GPL-3.0)](https://github.com/Readarr/Readarr)
- [Sonarr v5 beta announcement (.NET 10, TypeScript frontend)](https://forums.sonarr.tv/t/sonarr-v5-beta/41099)
- [Prowlarr settings: Apps sync](https://wiki.servarr.com/en/prowlarr/settings)
- [OpenAlex authentication and pricing](https://developers.openalex.org/api-reference/authentication.md)
- [OpenAlex changelog: API keys required Feb 13, 2026](https://help.openalex.org/hc/en-us/articles/38868153578263-Changelog)
- [OpenAlex help: Unpaywall](https://help.openalex.org/access/unpaywall.md)
- [Crossref REST API limits, July 2026](https://community.crossref.org/t/refining-rest-api-limits-for-improved-stability-and-reliability/16137)
- [arXiv API terms and limits (CASRAI guide)](https://casrai.org/guides/arxiv-api)
- [arXiv API group: 429 reports](https://groups.google.com/a/arxiv.org/g/api/c/ycq8giRdZsQ)
