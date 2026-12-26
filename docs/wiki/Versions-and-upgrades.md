# Versions and upgrades

One paper can exist as several copies: a preprint on arXiv, the author's accepted manuscript in a
university repository, and the journal's published article. Scholarr treats them as versions of one
work, downloads the best one it can get, and replaces it when a better one appears.

## Which version is better

From lowest to highest:

1. **PDF (unknown version)**
2. **Preprint PDF**. A newer arXiv version replaces an older one.
3. **Accepted manuscript PDF**: after peer review, before the journal's layout.
4. **Published version PDF**

The *Papers* quality profile takes whatever is available now and keeps upgrading until it has the
published version. To change that, edit the [profile](Profile-settings.md#quality-profiles) in **Settings → Profiles**.

**Wanted → Cutoff Unmet** lists the papers you have, but not yet as the published version.

## When a file is replaced

Scholarr keeps one version of a paper, so an upgrade removes the old file. To keep replaced files for
a while, set a **Recycling Bin** folder in **Settings → Media Management** (turn on **Show
Advanced**).

It asks arXiv once a week about new versions of the papers you monitor.

## Keep one particular version

Open the work, choose **Edit** and pick a copy under **Version**. Scholarr then stays with that copy.
**Best available** goes back to upgrading.

## Preprints merged with their paper

OpenAlex sometimes lists a preprint and its published paper as two works. When Scholarr is sure they
are the same, because they have the same arXiv number or the same title and authors, it merges the
preprint into the paper. The paper's page then says "Includes the preprint…".

A preprint's file is replaced during a merge only if you have a recycling bin.

To see every merged paper, open **Library → Works** and choose **Merged** under **Filter**.

## Undo a wrong merge

Open the paper and press **Split** beside the note about the preprint. The preprint becomes a work of
its own again, with its versions, its history and its file if you still have it. Scholarr won't merge
that preprint again.
