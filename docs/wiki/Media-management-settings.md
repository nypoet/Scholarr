# Media management settings

Where papers are kept, how files are named, and what happens to them on import.

**Most people only need** a root folder, **Rename Works** and a **Recycling Bin**. The defaults suit
the rest. Settings marked † only show after you press **Show Advanced** at the top of the page.

## Root folders

The folders your library lives in. You need at least one. Press **+** to add one.

| Setting | What it does |
|---|---|
| **Name** | A name for you to recognise it by |
| **Path** | The folder. It must not be the one your download client saves to |
| **Monitor** | Which papers are monitored when a researcher is found in this folder |
| **Monitor New Works** | Which later papers are monitored |
| **Quality Profile**, **Metadata Profile** | The [profiles](Profile-settings.md) for researchers found here |
| **Default Scholarr Tags** | Tags given to researchers found here |

New import lists start with these choices too.

## Work naming

See [Files and naming](Files-and-naming.md) for examples.

| Setting | Default | What it does |
|---|---|---|
| **Rename Works** | On | Names files by the format below. Off, they keep the name they came with |
| **Replace Illegal Characters** | On | Replaces characters a file name can't have. Off, they are removed |
| **Colon Replacement** | Smart Replace | What a `:` becomes. Smart picks a dash or a spaced dash |
| **Standard Work Format** | Short title and year | How files are named. Shown when **Rename Works** is on |
| **Researcher Folder Format** † | The name | How researchers' folders are named |

## Folders

| Setting | Default | What it does |
|---|---|---|
| **Delete empty folders** † | Off | Removes a researcher's folder when its last file goes |

## Importing

| Setting | Default | What it does |
|---|---|---|
| **Skip Free Space Check** † | Off | For drives whose free space Scholarr can't read |
| **Minimum Free Space** † | 100 MB | Stops an import that would leave less than this |
| **Maximum Document Size** † | 200 MB | Larger PDFs and e-books are not downloaded or imported |
| **Maximum Audio Size** † | 4096 MB | The same for audio files |
| **Use Hardlinks instead of Copy** † | On | Keeps seeding torrents without a second copy. Works when both folders are on one drive |
| **Import Extra Files** † | Off | Also imports files with the endings you list, such as `txt` |

## File management

| Setting | Default | What it does |
|---|---|---|
| **Ignore Deleted Works** | Off | Stops monitoring a paper when its file is deleted outside Scholarr, so it isn't downloaded again |
| **Propers and Repacks** † | Prefer and Upgrade | Whether a corrected release replaces the first one. A newer arXiv version always replaces an older one |
| **Watch Root Folders for file changes** † | On | Notices files you add or remove yourself |
| **Rescan researcher folder after Refresh** † | Always | Off means changed files may go unnoticed |
| **Write Details into PDFs** | Never | [Adds the title, authors, journal, date and DOI](#details-in-pdfs) to each PDF Scholarr imports. It can also update them when details change |
| **If a PDF Already Has Details** | Replace them | Or fill only the gaps, which keeps wrong titles too |
| **Change File Date** † | None | Can set a file's date to the publication date |
| **Recycling Bin** † | Empty | Folder for deleted and replaced files. Empty means they are deleted for good |
| **Recycling Bin Cleanup** † | 7 days | How long files stay in the bin. 0 keeps them |

## Details in PDFs

Some PDFs come without a title, or with a wrong one. With **Write Details into PDFs**, PDF readers and
reference managers can show the right title, authors, journal, date, DOI and arXiv ID.

- The details are added at the end of the file. The original stays inside it unchanged, and so do the pages.
- Other details, such as keywords, stay. So does an abstract, which some publishers put in the *Subject*.
- Encrypted and signed PDFs are left alone. So is a damaged one; **System → Log Files** says why.
- If a download client still shares the same file (a hard link), its copy isn't changed. The one in your
  library then takes up its own disk space.

For papers you already have, press **PDF Details** on a paper's page, or on **Library → Works** press
**Work Editor**, tick some, and press it there. It lists what would change in each PDF, and you tick which
ones to write. This works even if the setting is **Never**.

With **When imported and when details change**, Scholarr also looks after each refresh whether a paper's
details have changed, such as a corrected title, and updates its PDF. It only does this for PDFs it wrote
details into before, and it replaces details or fills gaps the same way as it did then.

To undo it, press **PDF Details** again and choose **Take Scholarr's Details Out of PDFs**. You get back the
exact file from before. A PDF that another program has changed since is left alone. Scholarr won't write into
a restored PDF again unless you ask it to with the same button.

**Activity → History** shows what was written and taken out.

## Permissions

Not shown on Windows. Leave these alone unless another program can't read your files.

| Setting | Default | What it does |
|---|---|---|
| **Set Permissions** † | Off | Sets the permissions below on import and rename |
| **chmod Folder** † | 755 | Permissions for folders. Files get the same without the execute bits |
| **chown Group** † | Empty | Group name or number that should own them |
