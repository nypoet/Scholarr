# How Prowlarr syncs with Scholarr

Scholarr keeps Readarr's indexer API, so Prowlarr treats it as a Readarr app. The wiki explains
[how to set it up](wiki/Prowlarr.md).

## What Prowlarr checks

Prowlarr doesn't check the app's name or version. It only uses these API routes:

| When | Request |
| --- | --- |
| Test button, and when the app is saved | `POST /api/v1/indexer/test` with a Newznab indexer pointing at Prowlarr |
| Sync | `GET /api/v1/indexer/schema`, `GET /api/v1/indexer`, then `POST`, `PUT` or `DELETE /api/v1/indexer` |

From the schema it takes the **Newznab** and **Torznab** entries and sets these fields by name:
`baseUrl`, `apiPath`, `apiKey` and `categories`. For Torznab it also sets `minimumSeeders`,
`seedCriteria.seedRatio`, `seedCriteria.seedTime`, `seedCriteria.discographySeedTime` and
`rejectBlocklistedTorrentHashesWhileGrabbing`. Renaming any of these breaks sync. A test
(`ProwlarrSyncFieldsFixture`) guards them.

## Tested

On 2026-12-28 (#134), with Prowlarr 3.2.1.5871, after the API, code and database got Scholarr's own
names. archive.org didn't answer that day, so a small local Torznab feed stood in for the site.

- The Test button passed.
- With Full Sync, an indexer added in Prowlarr appeared in Scholarr after three seconds, with
  Prowlarr's address and its Books categories.
- A new name and priority arrived within a second.
- A search for one of Thaier Hayajneh's papers went through Prowlarr with the title and researcher,
  and the result came back.
- Deleting the indexer in Prowlarr removed it from Scholarr within a second.

On 2026-12-10 (#66), with Prowlarr 3.1.0.5799 and a fresh Scholarr, both on 127.0.0.1:

- The Test button passed.
- With Full Sync, Prowlarr's Internet Archive indexer appeared in Scholarr as a Torznab indexer
  with Prowlarr's address, API key and category 7000.
- An interactive search for one of Thaier Hayajneh's papers went through Prowlarr to
  archive.org. It found nothing there, as expected. When archive.org timed out, Scholarr logged
  the indexer as unavailable and showed the other results.
- Deleting the indexer in Prowlarr removed it from Scholarr within two seconds.
