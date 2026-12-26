# Prowlarr

Prowlarr can manage Scholarr's Torznab and Newznab indexers for you. Scholarr keeps Readarr's
indexer API, so you add it in Prowlarr as a **Readarr** app. No plugin or Prowlarr change is
needed.

## Add Scholarr in Prowlarr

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
[safe downloader's](../egress.md) public-address rule applies only to links from metadata. If you
firewall Scholarr's container, allow Prowlarr's address.

Only use indexers for content you may legally download.
