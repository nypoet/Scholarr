# Changelog

All notable changes to Scholarr are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases will use
[Semantic Versioning](https://semver.org/).

## [Unreleased]

There is no release yet. This is what the development builds can do so far.

### Added

- Researchers, works and versions in place of authors, books and editions, with metadata from
  OpenAlex, Crossref and arXiv.
- Downloads of open-access PDFs without any setup, plus Wiley papers with your own text-mining
  token, and indexers and download clients through Prowlarr.
- Upgrades: a preprint is replaced by a newer arXiv version, then by the accepted or published
  version.
- A preprint that OpenAlex lists apart from its published paper is merged into it. The paper's page
  shows this, with a button to split a wrong match.
- Papers shared by several researchers in the library appear under each of them.
- A copy of the database is saved before an update changes it.
- An import list for OpenAlex searches: words, a journal, an institution, or a search link.
- Researchers can list all of their works, or only the ones you add.
- An API with Scholarr's own names, `/api/v2`. `/api/v1` keeps Readarr's names for programs that expect
  them.
- Webhooks with Scholarr's own names, or Readarr's for programs that expect them.
- Page addresses with Scholarr's own names, such as `/researcher` and `/work`. Old bookmarks still work.
- Citations, h-index, i10-index and current institution of a researcher, from OpenAlex. You choose
  which ones to show, and can sort and filter researchers by them.
- Venue, year, citations, version and DOI on the poster and overview cards of works, and a red label
  on retracted papers.
- The overview of works shows each abstract, on phones too, and says when there is none. If the shown
  version has no abstract, another version's is used.
- A card drawn for each paper from its title, authors, venue and year, in three designs.
- A figure from a downloaded paper's PDF on its card, with a button to pick another one or none.
- Citation keys and paper details in file and folder names.
- A daily budget for OpenAlex requests, shown on the Status page.
- Container images for amd64 and arm64.
- A wiki with the user guides, linked from the Status page.

### Changed

- Server settings given as environment variables now start with `Scholarr__` instead of
  `Readarr__`. Scholarr doesn't start while an old name is set, and the log says what to rename.
- The program is called `Scholarr` instead of `Readarr`. The container image starts it for you; if
  you run your own build from a script or service, change the name there.
- The database's tables and columns, and the background jobs and settings saved in it, have Scholarr's
  own names, so an older build can't read it. The wiki explains how to go back with the copy that is
  saved before the update.

### Removed

- Readarr's update check, analytics and metadata service, its Goodreads and Calibre features, and
  its Windows and macOS installers.

[Unreleased]: https://github.com/nypoet/Scholarr/commits/main
