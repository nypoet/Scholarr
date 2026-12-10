# Using Prowlarr with Scholarr

Prowlarr can manage Scholarr's Torznab and Newznab indexers for you. Scholarr keeps Readarr's
indexer API, so you add it in Prowlarr as a **Readarr** app. No plugin or Prowlarr change is
needed.

## Adding Scholarr in Prowlarr

1. In Scholarr, copy the API key from Settings → General → Security.
2. In Prowlarr, go to Settings → Apps, press +, and choose **Readarr**.
3. Fill in:
   - **Sync Level:** *Full Sync* keeps Scholarr's indexers matching Prowlarr's, including
     removals. *Add and Remove Only* leaves your edits in Scholarr alone.
   - **Prowlarr Server:** the address at which Scholarr reaches Prowlarr, such as
     `http://prowlarr:9696`.
   - **Readarr Server:** the address at which Prowlarr reaches Scholarr, such as
     `http://scholarr:7979`. Include the URL base if you set one.
   - **API Key:** Scholarr's API key.
   - **Sync Categories:** Prowlarr only syncs indexers that offer at least one of these. The
     Readarr defaults are Audio/Audiobook (3030) and Books (7000 to 7060). Papers usually sit
     under Books, EBook (7020) or Technical (7040). Keep 3030 only if you track audiobooks.
4. Press **Test**, then **Save**.

Each indexer then appears in Scholarr under Settings → Indexers as "*name* (Prowlarr)". It points
at Prowlarr (`http://prowlarr:9696/<id>/`) and uses Prowlarr's API key. Searches go through
Prowlarr to the site.

Before Scholarr saves an indexer, it tests it with one search through Prowlarr. A slow site can
make adding or updating an indexer take a minute or more; in testing, Internet Archive took 99
seconds. Prowlarr waits for it.

Scholarr reaches Prowlarr directly, even on a private address: the
[safe downloader's](egress.md) public-address rule applies only to links from metadata. If you
firewall Scholarr's container, allow Prowlarr's address.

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

On 2026-12-10 (#66), with Prowlarr 3.1.0.5799 and a fresh Scholarr, both on 127.0.0.1:

- The Test button passed.
- With Full Sync, Prowlarr's Internet Archive indexer appeared in Scholarr as a Torznab indexer
  with Prowlarr's address, API key and category 7000.
- An interactive search for one of Thaier Hayajneh's papers went through Prowlarr to
  archive.org. It found nothing there, as expected. When archive.org timed out, Scholarr logged
  the indexer as unavailable and showed the other results.
- Deleting the indexer in Prowlarr removed it from Scholarr within two seconds.

Only use indexers for content you may legally download (see `design.md`, Legal posture).
