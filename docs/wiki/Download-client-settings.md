# Download client settings

What fetches the files.

**Most people only need** the **Direct** client, which is there from the start and downloads
open-access PDFs. For torrents or Usenet, add your own client with **+**.
Settings marked † only show after you press **Show Advanced** at the top of the page.

## Every client

| Setting | Default | What it does |
|---|---|---|
| **Name** | | The client's name |
| **Enable** | On | Turns the client on |
| **Client Priority** † | 1 | Clients with a lower number are used first |
| **Tags** | | Only for researchers with one of these tags |
| **Remove Completed** | On | Clears downloads from the client once they are imported |
| **Remove Failed** | On | Clears failed downloads from the client |

## Direct

[Download sources](Download-sources.md) explains the order these are tried in.

| Setting | Default | What it does |
|---|---|---|
| **Download Folder** | Empty | Where files wait to be imported. Empty uses `downloads` in Scholarr's data folder |
| **Use OpenAlex cached copies** | On | Tries OpenAlex's saved copy when the paper's own link refuses. Costs $0.01 of the daily budget |
| **Allow downloads over plain http** | Off | For small publishers without https. Somebody on the network path could then swap the file |
| **Use MDPI's file server** | On | Gets MDPI papers, whose main website refuses programs |
| **Use Crossref text-mining links** | On | Tries the link the publisher gives Crossref for text mining |

## Completed and failed downloads

| Setting | Default | What it does |
|---|---|---|
| **Enable** † | On | Imports finished downloads by itself |
| **Redownload Failed** † | On | Looks for another copy when a download fails |
| **Redownload Failed from Interactive Search** † | On | The same for downloads you picked yourself |

## Remote path mappings

Only needed when a download client on another machine, or in another container, reports a folder that
Scholarr sees under a different name. Giving both the same path is simpler.

| Setting | Example | What it does |
|---|---|---|
| **Host** | `nas.local` | The client's address, as you entered it above |
| **Remote Path** | `/downloads` | The folder as the client names it |
| **Local Path** | `/mnt/nas/downloads` | The same folder as Scholarr sees it |
