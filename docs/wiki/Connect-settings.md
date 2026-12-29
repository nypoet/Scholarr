# Connect settings

Send a message, or run a script, when something happens in Scholarr.

**Most people only need** one connection with **On Release Import** and **On Health Issue**. Press **+**
and choose a service, such as Email, Discord, Telegram, ntfy.sh, a [webhook](Webhooks.md) or a
[custom script](Custom-scripts.md). Each asks for its own address or key. Press **Test** before you
save.

## Every connection

| Setting | What it does |
|---|---|
| **Name** | The connection's name |
| **Notification Triggers** | The events below |
| **Tags** | Only for researchers with one of these [tags](Tag-settings.md) |

## Triggers

Not every service offers all of them.

| Trigger | When |
|---|---|
| **On Grab** | A download starts |
| **On Release Import** | A paper is added to your library |
| **On Upgrade** | A better version replaces a file |
| **On Download Failure** | A download fails |
| **On Import Failure** | A finished download can't be added |
| **On Rename** | Files are renamed |
| **On Researcher Added**, **On Researcher Delete** | A researcher is added or deleted. Their works get no messages of their own |
| **On Work Delete** | A work is deleted, also when a preprint is merged into its paper |
| **On Work File Delete** | A file is deleted |
| **On Work File Delete For Upgrade** | A file is deleted because a better one came |
| **On Health Issue** | Scholarr finds a problem with itself |
| **On Application Update** | Scholarr is updated |

## Zotero

Adds each imported paper to your [Zotero](https://www.zotero.org) library: title, authors, journal, volume,
pages, date, DOI, arXiv ID, abstract and citation key. It doesn't send the PDF, so it uses none of your
Zotero storage.

1. On zotero.org, open **Settings → Security** and make a new key. Allow library access and write access. For
   a group's library, also allow read and write for that group.
2. In Scholarr, press **+**, choose **Zotero** and paste the key as **API Key**.
3. Under **Add To**, choose your library, a group's, or a collection.
4. Leave **On Release Import** on. Press **Test**, then **Save**.

For papers that are in Scholarr already, press **Send to Zotero** on a paper's page. On **Library → Works**,
press **Work Editor**, tick some, and press it there. When it is done, Scholarr says how many were added,
filled in or already complete.

Good to know:

- **Papers you already have in Zotero** are found by DOI or arXiv ID, or by title and year when an ID is
  missing. Scholarr fills in only what is empty. It changes nothing you typed and doesn't move the paper to
  another collection.
- **Scholarr never deletes** anything in Zotero, and doesn't update a paper there when its details change
  later.
- **If Zotero can't be reached**, the paper is still imported into Scholarr, but it isn't sent by
  itself later. Use the button for that. **System → Log Files** says which one it was. If it keeps failing, **System → Status** shows a warning and Scholarr waits
  a while before it tries again.
