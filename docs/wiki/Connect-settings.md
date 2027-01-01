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

## Paperless-ngx

Sends the PDF of each imported paper to [Paperless-ngx](https://docs.paperless-ngx.com), a document archive you
run yourself. It gets the paper's title, publication date and DOI, and the document type *Paper*. Paperless-ngx
2.16 or newer is needed.

1. In Paperless-ngx, click your name at the top right, open **My Profile** and copy the **API Auth Token**.
2. In Scholarr, press **+** and choose **Paperless-ngx**.
3. Fill in the **Address** you use to open Paperless-ngx, and paste the token as **API Token**.
4. Press **Test**, then **Save**.

| Setting | Starts as | What it does |
|---|---|---|
| **Address** | Empty | Where Paperless-ngx is, such as `http://192.0.2.20:8000` |
| **API Token** | Empty | The key of your Paperless-ngx user |
| **Filed Under** | The journal | Who a paper comes from, which Paperless-ngx calls the correspondent. Or the first author, the researcher in Scholarr, or nobody |
| **Document Tag** | Empty | A tag that each paper gets |

For papers that are in Scholarr already, press **Send to Paperless** on a paper's page. On **Library → Works**,
press **Work Editor**, tick some, and press it there. When it is done, Scholarr says how many PDFs were added,
updated or already there.

Good to know:

- **Nothing is added twice.** Scholarr remembers what it sent, and recognises a PDF that is in Paperless-ngx
  already. If you delete a document there, it isn't sent again until a better PDF comes
  or you press the button.
- **Names are made for you.** A journal, person, tag, document type or DOI field that Paperless-ngx doesn't have
  yet is added.
- **A better PDF**, such as the published paper after its preprint, becomes a new version of the same document.
  The title and other details there stay as they are. This needs Paperless-ngx 3.0 or newer; an older one keeps
  the first PDF. Turn **On Upgrade** off if you don't want it.
- **Scholarr never deletes** anything in Paperless-ngx.
- **If Paperless-ngx can't be reached**, the paper is still imported into Scholarr. **System → Log Files** says
  which one wasn't sent, and you can send it with the button later.
