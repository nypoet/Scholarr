# First steps

From an empty Scholarr to a first downloaded paper, in about ten minutes. If Scholarr isn't running
yet, start with [Install](Install.md).

## 1. Connect OpenAlex

OpenAlex is the free catalogue of papers and researchers that Scholarr looks everything up in.

1. Create an account on [openalex.org](https://openalex.org) and copy your API key.
2. In **Settings → Metadata**, paste it into **OpenAlex API key**.
3. Fill in **Contact email**. OpenAlex, Crossref and arXiv ask for one, so they can reach you about
   problems.

## 2. Choose a folder

In **Settings → Media Management**, under **Root Folders**, add the folder your papers should go in.
In a container, that is the folder you mounted, such as `/papers`.

## 3. Add a researcher

1. Go to **Library → Add New** and type a name, for example `Thaier Hayajneh`.
2. Check the result is the right person: several people can share a name. See
   [finding the right person](Researchers.md#find-the-right-person).
3. Click the result and choose what to **Monitor**. Scholarr only downloads papers it monitors.
   **Latest Work** is a good first try; **All Works** can be hundreds of papers.
4. Tick **Start search for missing works** and add the researcher.

## 4. Watch it arrive

Open-access downloads work without any setup.

- **Activity → Queue** shows downloads in progress.
- **Activity → History** shows what was downloaded, and what failed and why.
- A work's own page shows its file, and every version Scholarr knows of.

No paper after a few minutes? See [Troubleshooting](Troubleshooting.md#nothing-is-downloaded).

## What happens from now on

- Scholarr looks for new papers by your researchers once a day.
- It checks every 15 minutes whether an open copy of a wanted paper is available.
- It replaces a preprint when a better version appears.
  See [Versions and upgrades](Versions-and-upgrades.md).

## Next

- Follow a topic, journal or university with an [import list](Import-lists.md).
- Choose how [files and folders are named](Files-and-naming.md).
- Set up [backups](Updates-and-backups.md#back-up).
