# Download sources

Scholarr finds open-access papers without any setup. This page explains where they come from and how
to add more.

## What works from the start

- The **Open Access** indexer offers every open copy that OpenAlex, Crossref and arXiv list for a
  paper.
- The **Direct** download client fetches it and checks it is a real PDF of the right paper.

When a copy's own link refuses Scholarr, Direct tries the same version from these places, in order:

1. PubMed Central's download service
2. Wiley, if you have added a [Wiley token](#wiley-papers)
3. The link the publisher gives Crossref for text mining
4. OpenAlex's saved copy, which uses some of your daily budget

You can turn some of these off in the [Direct client's settings](Download-client-settings.md#direct).

## Why some papers can't be downloaded

- **There is no open copy.** The paper needs a subscription, and Scholarr doesn't get around that.
- **The website refuses programs.** Many publishers only let web browsers download, even for open
  papers. Scholarr says what it is and never pretends to be a browser.

If you can open the PDF yourself, download it and import it with **Wanted → Missing → Manual
Import**.

## OpenAlex's daily budget

A free OpenAlex key comes with $1 of use per day. Looking up papers costs very little; a saved PDF
costs $0.01. Scholarr stops fetching saved PDFs when less than $0.25 is left, so that new papers can
still be found.

**System → Status** shows what is left and when it resets. If you have bought OpenAlex credit, set how
much Scholarr may spend each day under **Prepaid credit per day** in **Settings → Metadata**. It is 0
unless you change it.

## Wiley papers

Wiley gives out free tokens for downloading its papers by program.

1. Get a token from Wiley, and accept its text-and-data-mining terms.
2. Paste it into **Wiley TDM token** in **Settings → Metadata**.

The token is enough for open-access papers. For others, turn on **Also try Wiley papers that aren't
open access**. Wiley only sends those to a network that has access, such as a subscribing
university's.

## Torrents and Usenet

Scholarr also works with Torznab and Newznab indexers, most easily [through Prowlarr](Prowlarr.md).
You need a download client for them, added in **Settings → Download Clients**. Only use indexers for
content you may legally download.
