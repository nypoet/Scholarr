# Troubleshooting

Start with **System → Status**. It lists problems Scholarr has noticed itself, and
[Health warnings](Health-warnings.md) explains each one.

## Nothing is downloaded

1. **Is the paper monitored?** The bookmark beside it must be filled in, and so must the
   researcher's.
2. **Is there an open copy?** Open the paper and look at **Versions**. If none is marked *Open*, see
   [why some papers can't be downloaded](Download-sources.md#why-some-papers-cant-be-downloaded).
3. **Did it fail?** Open **Activity → History** and click the info button beside the event for the
   reason.
4. **What does a search say?** On the paper's page, open the **Search** tab. Every copy found is
   listed; hover over the warning icon to see why one wasn't taken.

## A file was refused

Scholarr checks a file before adding it to your library. The reason is in **Activity → Queue** or
**History**:

| Reason | What to do |
|---|---|
| The file isn't a real PDF file | The website sent a page instead of the paper. Nothing to fix; another copy is tried if there is one |
| Page 1 names another paper | The link led to the wrong paper. If it is the right one after all, use **Manual Import** |
| More than the MB limit | Raise **Maximum Document Size** in the [media management settings](Media-management-settings.md#importing) |
| Locked with a password, or damaged | Get the paper elsewhere and use **Manual Import** |

A copy that failed is put on **Activity → Blocklist** and not tried again. Remove it there to retry.

## A paper is missing from a researcher

- OpenAlex may not have it yet. New papers can take days or weeks to appear.
- The researcher may be set to **Only Works I Add**. See
  [Researchers](Researchers.md#all-their-papers-or-only-some).
- Their **Metadata Profile** may leave out that type of work, year or language.
- OpenAlex may list it under another entry for the same person. Search for the paper's DOI in
  **Library → Add New**.

## The wrong person was added

Delete the researcher, then add the right one by [ORCID iD](Researchers.md#find-the-right-person).

## Searches fail or new papers stop appearing

- **Settings → Metadata** must have an OpenAlex API key.
- **System → Status** shows whether [today's OpenAlex budget](Download-sources.md#openalexs-daily-budget)
  is used up, and when it resets.

## I can't sign in

See [Locked out](Reverse-proxy-and-sign-in.md#locked-out).

## Report a problem

Open **System → Log Files** and find the lines from when it happened. Then
[open an issue](https://github.com/nypoet/Scholarr/issues/new/choose) with those lines and the version
shown on **System → Status**. Remove API keys, email addresses and passwords first.
