# Import lists

An import list adds new papers by itself. Use one to follow a topic, a journal or a university
rather than a person, or a collection in Zotero.

## Add an OpenAlex search

1. In **Settings → Import Lists**, press **+** and choose **OpenAlex Search**.
2. Give it a name and fill in at least one of these. A paper must match everything you fill in.

   | Field | Example |
   |---|---|
   | **Words** in the title or abstract | `"smart contract" security` |
   | **Journal**, conference or repository | `Future Internet` |
   | **Institution** of one of the authors | `Fordham University` |
   | **OpenAlex Link** | See [below](#use-a-search-from-openalexorg) |

3. Set **Published Since**. It starts at today, so only new papers are added. Choose an earlier date
   to bring in older ones.
4. Press **Test**. It says how many papers match, before anything is added.
5. Press **Save**.

## Add papers from Zotero

Put a paper in a Zotero collection, and Scholarr adds it to your library.

1. On zotero.org, [make a key](https://www.zotero.org/settings/keys/new) with **Allow library access**. For a
   group's collection, give it read access to the group too.
2. In **Settings → Import Lists**, press **+** and choose **Zotero Collection**.
3. Paste the key as **API Key**, then choose the **Collection**.
4. Untick **Add Papers Already There** if you only want papers that you put in from now on.
5. Press **Test**, then **Save**.

Good to know:

- **Papers are found by DOI or arXiv number.** One without either is added only if its title, year and an
  author all match a paper in OpenAlex. Otherwise Scholarr skips it, names it in **System → Log Files**, and
  tries again after a week, or sooner if you change it in Zotero.
- **At most 100 papers** are added per check. The rest follow at later checks.
- **Sub-collections are not included.** Add a list for each one you want.
- **Scholarr changes nothing in Zotero**, and taking a paper out of the collection doesn't delete it
  from Scholarr.
- **A paper you delete in Scholarr comes back** at a later check while it is in the collection, unless
  you tick **Add List Exclusion** when you delete it.

To send papers the other way, see [Zotero under Connect](Connect-settings.md#zotero).

## Avoid adding too much

- **What to Add** is **Only the matching paper** unless you change it. **The researcher with all
  works** adds everything else that person has written too.
- **Most Papers per Check**, for OpenAlex searches, limits how many are added at a time, 100 unless you
  change it. The newest come first and the rest follow at later checks.
- **Search for New Items** starts a download for each added paper. Without it, papers are still
  picked up by the regular check for open copies if they are monitored.

Scholarr checks each list once a day.

## Use a search from openalex.org

For filters the form doesn't have, such as open access or a research field:

1. Search for works on [openalex.org](https://openalex.org) and set the filters there.
2. Copy the address, which looks like `https://openalex.org/works?filter=...`.
3. Paste it into **OpenAlex Link**.

Leave your API key out of the address. Scholarr uses the one in **Settings → Metadata**.

## The list adds nothing

- **Test says no papers match:** put fewer words in, or check **Published Since**.
- **Papers match but none are added:** check that **Enable Automatic Add** is on.
- **One paper is never added:** it may be on the exclusion list, at the bottom of
  **Settings → Import Lists**.
- **It worked before:** see whether [OpenAlex's daily budget](Download-sources.md#openalexs-daily-budget)
  is used up.
