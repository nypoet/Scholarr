# Scholarr

A self-hosted \*arr for scholarly papers.

Scholarr follows the researchers and topics you care about, finds their new papers, downloads the
best copy it can legally get, and replaces preprints with the published version when it appears. It
looks and works like Sonarr and Radarr, and connects to Prowlarr.

[![CI](https://github.com/nypoet/Scholarr/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/nypoet/Scholarr/actions/workflows/ci.yml)
[![Image](https://github.com/nypoet/Scholarr/actions/workflows/image.yml/badge.svg?branch=main)](https://github.com/nypoet/Scholarr/actions/workflows/image.yml)
[![License](https://img.shields.io/badge/license-GPL--3.0-blue.svg)](LICENSE.md)

> **Early, but it works.** Everything under [Features](#features) works today. There is no release
> yet: test builds can break, and you may have to start over with an empty library.

![Papers in the Scholarr library](docs/images/works.png)

## Why Scholarr

Reference managers organize the papers you already have. Scholarr goes and gets them:

- **It keeps watching.** Add a researcher or save a search once, and new papers arrive by
  themselves.
- **It knows a paper has versions.** A preprint, an accepted manuscript and the published article
  are copies of one work. Scholarr keeps the best one you can have, and upgrades it later.
- **It only uses legal sources.** Open-access copies need no account. Publisher access uses your own
  token and what you are entitled to.
- **It keeps your library local.** Metadata is stored in your own database and files in your own
  folders, with names you choose.

It is not a good fit if you want to write citations, annotate PDFs, or get paywalled papers you have
no access to. Use it next to a reference manager, not instead of one.

## Features

- **Researchers:** add someone by name, ORCID or OpenAlex ID and get their works, with citations,
  journals, DOIs and arXiv IDs. Papers with several authors appear under each one in your library.
- **Saved searches:** add new papers that match words, a journal, an institution, or any search link
  from openalex.org.
- **Open-access downloads:** PDFs from publishers, PubMed Central, arXiv and OpenAlex, with nothing
  to set up. Every link is checked before it is opened, and every file before it is imported.
- **Version upgrades:** preprint, newer preprint, accepted manuscript, published version. A preprint
  listed apart from its paper is matched to it, and you can split a wrong match.
- **More sources:** Wiley papers with your own text-mining token, and Torznab and Newznab indexers
  through [Prowlarr](https://github.com/nypoet/Scholarr/wiki/Prowlarr) with the usual download clients.
- **Zotero:** each imported paper can be [added to your Zotero library](https://github.com/nypoet/Scholarr/wiki/Connect-settings#zotero), and
  papers in a Zotero collection can be [added to Scholarr](https://github.com/nypoet/Scholarr/wiki/Import-lists#add-papers-from-zotero).
- **Paperless-ngx:** the PDF of each imported paper and of papers you pick can be [sent to your document archive](https://github.com/nypoet/Scholarr/wiki/Connect-settings#paperless-ngx).
- **Naming:** files and folders named by year, first author, journal, DOI or citation key.
- **The rest of the \*arr toolkit:** calendar, activity queue, wanted list, quality and metadata
  profiles, tags, notifications, [custom scripts](https://github.com/nypoet/Scholarr/wiki/Custom-scripts), backups, an
  [API](https://github.com/nypoet/Scholarr/wiki/API), and [dashboards](https://github.com/nypoet/Scholarr/wiki/Dashboards)
  such as Homepage and Homarr.

Next up is getting ready for the first release, v0.1.0. See the [roadmap](docs/design.md#roadmap).

![A paper's page, with its versions](docs/images/work.png)

## How it works

```
researchers ──┐                                          ┌── open-access copies
saved searches ┴─▶ OpenAlex, Crossref, arXiv ─▶ library ─┼── publisher tokens    ─▶ check ─▶ your folder
                        (metadata)              (wanted) └── indexers (Prowlarr)
```

Scholarr looks up each researcher and search on a schedule and saves what it finds in its own
database, so the web interface never waits for an outside service. Papers you monitor are searched
for, downloaded, checked to be real PDFs, renamed and filed. When a better version appears, it
replaces the old one. Requests stay within the limits OpenAlex, Crossref and arXiv ask for.

![Papers that have a copy, but not yet the published version](docs/images/wanted.png)

## Getting started

You need Docker and a free [OpenAlex](https://openalex.org) API key.

```sh
mkdir -p scholarr/config scholarr/papers
sudo chown -R 1000:1000 scholarr

docker run -d --name scholarr --restart unless-stopped \
  -p 7979:7979 \
  -v "$PWD/scholarr/config:/config" \
  -v "$PWD/scholarr/papers:/papers" \
  ghcr.io/nypoet/scholarr:main
```

1. Open `http://localhost:7979` and choose how to sign in.
2. In **Settings → Metadata**, enter your OpenAlex API key and a contact email.
3. In **Settings → Media Management**, add `/papers` as a root folder.
4. In **Library → Add New**, search for a researcher by name or ORCID. For a topic, journal or
   university, add an **OpenAlex Search** in **Settings → Import Lists**.

The [wiki](https://github.com/nypoet/Scholarr/wiki) covers Compose, Podman, updates, backups, single sign-on and what to do if
you are locked out. To build Scholarr yourself, see [CONTRIBUTING.md](CONTRIBUTING.md).

## Documentation

- [Wiki](https://github.com/nypoet/Scholarr/wiki): installing, running and connecting Scholarr
- [How links from metadata are downloaded safely](docs/egress.md)
- [Design and roadmap](docs/design.md), and [where each field comes from](docs/metadata-mapping.md)
- [Changelog](CHANGELOG.md)

## Contributing

Bug reports and ideas are welcome; code contributions are not open yet. See
[CONTRIBUTING.md](CONTRIBUTING.md). Report security problems privately, as described in
[SECURITY.md](SECURITY.md).

## AI assistance

Parts of this project were written with the help of AI coding tools. All code
is reviewed and tested by the maintainer.

## License and credit

Scholarr is free software under the [GNU General Public License v3.0](LICENSE.md).

Scholarr is a fork of [Readarr](https://github.com/Readarr/Readarr), which the Readarr team
retired in 2025. Scholarr's history starts from Readarr's final commit; Readarr's own history
and the record of everyone who contributed to it are in the Readarr repository, and their
copyright and license notices are kept in the files. See [NOTICE](NOTICE) for details.
Scholarr is an independent project and is not affiliated with or endorsed by the Readarr or
Servarr teams.

Citations are written by [citeproc-js](https://github.com/Juris-M/citeproc-js) (AGPL-3.0 or later) with
styles from the [Citation Style Language project](https://citationstyles.org/) (CC BY-SA 3.0). Because of
citeproc-js, whoever changes Scholarr and lets others use it over a network must offer them the changed
source code.
