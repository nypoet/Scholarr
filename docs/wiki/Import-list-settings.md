# Import list settings

Lists that add new papers by themselves. [Import lists](Import-lists.md) shows how to set one up.

**Most people only need** to fill in a search and check **What to Add**. New lists start with your
root folder's choices for the rest.

## Every list

| Setting | What it does |
|---|---|
| **Name** | The list's name |
| **Enable Automatic Add** | Adds papers at each check. Off, the list adds nothing |
| **Monitor** | *Specific Work* downloads only the papers on the list, *All Researcher Works* everything by their authors, *None* nothing |
| **Monitor existing works** | Also monitors papers on the list that you already had |
| **Search for New Items** | Starts a download for each added paper |

## Researchers added by the list

| Setting | What it does |
|---|---|
| **Root Folder** | Where they are kept |
| **Monitor New Works** | Which of their later papers are monitored |
| **Quality Profile**, **Metadata Profile** | Their [profiles](Profile-settings.md) |
| **Scholarr Tags** | Their [tags](Tag-settings.md) |

## OpenAlex Search

A paper must match everything you fill in. Fill in at least one of the first four.

| Setting | Starts as | What it does |
|---|---|---|
| **Words** | Empty | Words in the title or abstract. Put a phrase in quotes |
| **Journal** | Empty | Name or ISSN of a journal, conference or repository |
| **Institution** | Empty | Where one of the authors works |
| **OpenAlex Link** | Empty | The address of a [search on openalex.org](Import-lists.md#use-a-search-from-openalexorg) |
| **Published Since** | Today | Only papers from this date on, written as `2026-12-01` |
| **What to Add** | Only the matching paper | Or everything by its researcher |
| **Most Papers per Check** | 100 | The newest come first, and the rest at later checks |

## Zotero Collection

[Add papers from Zotero](Import-lists.md#add-papers-from-zotero) shows how to set it up.

| Setting | Starts as | What it does |
|---|---|---|
| **API Key** | Empty | A key from your Zotero account. It needs library access, but no write access |
| **Collection** | Empty | The collection to follow, without its sub-collections |
| **Add Papers Already There** | On | Off, only papers you put in the collection from now on are added |
| **What to Add** | Only the matching paper | Or everything by its researcher |

## Import list exclusions

Works and researchers that are never added. **Add List Exclusion**, when you delete something, puts it
here.

| Setting | What it does |
|---|---|
| **Entity Name** | Any name you will recognise |
| **Foreign ID** | Its OpenAlex ID, such as `W7240051353` or `A5059809226` |
