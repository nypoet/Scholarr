# Import lists

An import list adds new papers by itself. Use one to follow a topic, a journal or a university
rather than a person.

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

## Avoid adding too much

- **What to Add** is **Only the matching paper** unless you change it. **The researcher with all
  works** adds everything else that person has written too.
- **Most Papers per Check** limits how many are added at a time, 100 unless you change it. The newest
  come first and the rest follow at later checks.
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
