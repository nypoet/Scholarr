# Indexer settings

Where Scholarr looks for papers.

**Most people only need** the **Open Access** indexer, which is there from the start and finds every
open copy Scholarr knows of. Add others [through Prowlarr](Prowlarr.md) or with **+**.
Settings marked † only show after you press **Show Advanced** at the top of the page.

## Every indexer

| Setting | Default | What it does |
|---|---|---|
| **Name** | | The indexer's name |
| **Enable RSS** | On | Checks it regularly for new papers |
| **Enable Automatic Search** | On | Uses it when Scholarr searches |
| **Enable Interactive Search** | On | Uses it when you search on a paper's **Search** tab |
| **Indexer Priority** † | 25 | From 1 (first) to 50 (last), when two downloads are equally good |
| **Download Client** † | Any | Always sends its downloads to this client |
| **Tags** | | Only for researchers with one of these tags |

Indexers other than Open Access also ask for an address and usually an API key.

## Options

These apply to all indexers.

| Setting | Default | What it does |
|---|---|---|
| **Minimum Age** | 0 | Usenet only: minutes to wait before downloading something new |
| **Maximum Size** | 0 | Refuses larger downloads, in MB. 0 means no limit |
| **Retention** | 0 | Usenet only: how many days back your provider goes. 0 means no limit |
| **RSS Sync Interval** † | 15 | Minutes between checks. **0 stops all automatic downloads** |
