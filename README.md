# Scholarr

A self-hosted \*arr for scholarly papers. Scholarr monitors researchers, venues and topics,
finds new papers, downloads the best open-access version available, and replaces preprints
with published versions as they appear.

> **Status: early development.** Scholarr is not usable yet. There are no releases or
> Docker images. Follow the [roadmap](docs/design.md#roadmap) and the
> [milestones](https://github.com/nypoet/Scholarr/milestones) for progress.

## Planned features

- Monitor researchers (by ORCID), venues, arXiv categories and saved searches.
- Metadata from OpenAlex, Crossref and arXiv, stored locally; no single required metadata server.
- Built-in downloads of legal open-access copies, plus indexers and download clients through Prowlarr.
- Automatic upgrades: preprint → accepted manuscript → published version.
- The familiar \*arr interface: library, calendar, activity queue, wanted list and settings.

See [`docs/design.md`](docs/design.md) for the full design.

## License and credit

Scholarr is free software under the [GNU General Public License v3.0](LICENSE.md).

Scholarr is a fork of [Readarr](https://github.com/Readarr/Readarr), which the Readarr team
retired in 2025. Its git history and the copyright of everyone who contributed to it are kept
in this repository. Scholarr is an independent project and is not affiliated with or endorsed
by the Readarr or Servarr teams.
