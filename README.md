# Scholarr

A self-hosted \*arr for scholarly papers. Scholarr monitors researchers, venues and topics,
finds new papers, downloads the best open-access version available, and replaces preprints
with published versions as they appear.

> **Status: early development.** Scholarr is not usable yet and there are no releases.
> Follow the [roadmap](docs/design.md#roadmap) and the
> [milestones](https://github.com/nypoet/Scholarr/milestones) for progress.

## Trying the development build

Every change to `main` builds a Docker image, `ghcr.io/nypoet/scholarr:main`, for amd64 and
arm64. It is for testing only and may lose your data between builds.

```sh
docker run -d --name scholarr -p 7979:7979 -v /path/to/scholarr-config:/config ghcr.io/nypoet/scholarr:main
```

Then open `http://localhost:7979`. Outside Docker, Scholarr keeps its data in `~/.config/Scholarr`
(Linux and macOS) or `C:\ProgramData\Scholarr` (Windows).

## Planned features

- Monitor researchers (by ORCID), venues, arXiv categories and saved searches.
- Metadata from OpenAlex, Crossref and arXiv, stored locally; no single required metadata server.
- Built-in downloads of legal open-access copies, plus indexers and download clients through Prowlarr.
- Automatic upgrades: preprint → accepted manuscript → published version.
- The familiar \*arr interface: library, calendar, activity queue, wanted list and settings.

See [`docs/design.md`](docs/design.md) for the full design.

## Locked out of the web interface

1. Stop Scholarr.
2. In Scholarr's data folder (`/config` in Docker), open `config.xml` and change
   `<AuthenticationMethod>` to `External`.
3. Start Scholarr. The web interface no longer asks for a password, so do this only where
   nobody else can reach it.
4. In **Settings → General → Security**, choose **Forms (Login Page)**, set a new username and
   password, and save.

## License and credit

Scholarr is free software under the [GNU General Public License v3.0](LICENSE.md).

Scholarr is a fork of [Readarr](https://github.com/Readarr/Readarr), which the Readarr team
retired in 2025. Scholarr's history starts from Readarr's final commit; Readarr's own history
and the record of everyone who contributed to it are in the Readarr repository, and their
copyright and license notices are kept in the files. See [NOTICE](NOTICE) for details.
Scholarr is an independent project and is not affiliated with or endorsed by the Readarr or
Servarr teams.

## AI assistance

Parts of this project were written with the help of AI coding tools. All code
is reviewed and tested by the maintainer.
