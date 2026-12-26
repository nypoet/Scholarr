# Profile settings

Profiles decide which papers are listed, which version is good enough, and which downloads are taken.

**Most people only need** the *Papers* quality profile and the *Standard* metadata profile, which are
there from the start.

## Quality profiles

Which versions to download and when to stop upgrading. See
[Versions and upgrades](Versions-and-upgrades.md).

*Papers* takes any PDF and upgrades until it has the published version. *Audiobook* is for
researchers who also have audiobooks.

| Setting | What it does |
|---|---|
| **Name** | The profile's name |
| **Upgrades Allowed** | Off, the first file found is kept |
| **Upgrade Until** | Scholarr stops looking once it has this version |
| **Minimum Custom Format Score** | Downloads that score lower are refused |
| **Upgrade Until Custom Format Score** | Scholarr stops upgrading at this score |
| **Custom Formats** | The score each [custom format](Custom-format-settings.md) gives |
| **Qualities** | Tick the versions you accept. Higher in the list is better; drag to reorder |

## Metadata profiles

Which of a researcher's works are listed at all. *Standard* leaves out errata, retractions and
similar. *None* lists nothing by itself.

| Setting | *Standard* | What it does |
|---|---|---|
| **Name** | | The profile's name |
| **Minimum Pages** | 0 | Leaves out works with fewer pages |
| **Earliest Year**, **Latest Year** | Empty | Leaves out works published before or after |
| **Minimum Citations** | 0 | Leaves out works cited less often |
| **Citation Grace Period** | 2 years | New works are let through while they gather citations |
| **Skip works with missing publication date** | On | Leaves out works without a date |
| **Allowed Languages** | All | Three-letter codes with commas between them, such as `eng, ger` |
| **Must Not Contain** | Empty | Leaves out works whose title has one of these words |
| **Skip Work Types** | Errata and similar | Leaves out these types, such as `dataset` or `dissertation` |

## Delay profiles

Wait a while before downloading, in case something better appears. There is no delay unless you set
one. Profiles further up win.

| Setting | Default | What it does |
|---|---|---|
| **Protocol** | Prefer Usenet | Which kinds of download to use, and which to prefer |
| **Usenet Delay**, **Torrent Delay** | 0 | Minutes to wait |
| **Direct Downloads** | On | Downloads open-access copies from their own links |
| **Direct Delay** | 0 | Minutes to wait before that |
| **Bypass if Highest Quality** | On | Doesn't wait when the best quality is available |
| **Bypass if Above Custom Format Score** | Off | Doesn't wait when the score is high enough |
| **Minimum Custom Format Score** | | That score |
| **Tags** | | Only for researchers with one of these tags |

## Release profiles

Accept or refuse downloads by the words in their name.

| Setting | What it does |
|---|---|
| **Enable Profile** | Turns the profile on |
| **Must Contain** | Refuses downloads that have none of these words |
| **Must Not Contain** | Refuses downloads that have any of these words |
| **Indexer** | Only for this indexer |
| **Tags** | Only for researchers with one of these tags |
