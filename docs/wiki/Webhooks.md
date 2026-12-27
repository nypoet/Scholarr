# Webhooks

A webhook sends a JSON message to another program when something happens in Scholarr.

Add one in **[Settings → Connect](Connect-settings.md) → Webhook** and press **Test**.

| Setting | What it does |
|---|---|
| **URL** | Where the message is sent |
| **Method** | `POST` for most programs, or `PUT` |
| **Names** | The words in the message, see below |
| **Username**, **Password** | If the other program asks for them |

## Which names

- **Scholarr**: researcher and work. Use this for anything new.
- **Readarr**: author and book. Use this for a program made for Readarr.

New webhooks start with *Scholarr*. Webhooks from before this setting existed keep sending the
*Readarr* names, so they work as they did.

| Scholarr | Readarr |
|---|---|
| `researcher` | `author` |
| `work`, `works` | `book`, `books` |
| `workVersion` | `edition` |
| `workFile`, `workFiles` | `bookFile`, `bookFiles` |
| `renamedWorkFiles` | `renamedBookFiles` |

All other fields have the same name in both.

## Example

```json
{
  "researcher": {
    "id": 3,
    "name": "Thaier S. Hayajneh",
    "path": "/papers/Thaier S. Hayajneh",
    "openAlexId": "A5059809226"
  },
  "works": [
    {
      "id": 801,
      "openAlexId": "W2782522152",
      "title": "Security Vulnerabilities in Bluetooth Technology as Used in IoT"
    }
  ],
  "eventType": "Grab",
  "instanceName": "Scholarr"
}
```

## Events

Every message has `eventType` and `instanceName`.

| `eventType` | With Readarr names | When | Fields |
|---|---|---|---|
| `Grab` | the same | A download starts | `researcher`, `works`, `release`, `downloadClient`, `downloadClientType`, `downloadId` |
| `Download` | the same | A paper is added or upgraded | `researcher`, `work`, `workFiles`, `deletedFiles` (the files it replaced), `isUpgrade`, `downloadClient`, `downloadClientType`, `downloadId` |
| `Rename` | the same | Files are renamed | `researcher`, `renamedWorkFiles` |
| `ResearcherAdded` | `AuthorAdded` | A researcher is added | `researcher` |
| `ResearcherDelete` | `AuthorDelete` | A researcher is deleted | `researcher`, `deletedFiles` (true or false) |
| `WorkDelete` | `BookDelete` | A work is deleted | `researcher`, `work`, `deletedFiles` (true or false) |
| `WorkFileDelete` | `BookFileDelete` | A file is deleted | `researcher`, `work`, `workFile` |
| `Health` | the same | Scholarr finds a problem with itself | `level`, `message`, `type`, `wikiUrl` |
| `ApplicationUpdate` | the same | Scholarr is updated | `message`, `previousVersion`, `newVersion` |
| `Test` | the same | You press **Test** | `researcher`, `works` |

## Fields

A field without a value is left out.

| Part | Fields |
|---|---|
| `researcher` | `id`, `name`, `path`, `openAlexId` |
| `work` | `id`, `openAlexId`, `title`, `releaseDate`, `workVersion` |
| `workVersion` | `title`, `openAlexId`, `asin`, `isbn13` |
| `release` | `quality`, `qualityVersion`, `releaseGroup`, `releaseTitle`, `indexer`, `size`, `customFormatScore`, `customFormats` |
| `workFile` | `id`, `path`, `quality`, `qualityVersion`, `releaseGroup`, `sceneName`, `size`, `dateAdded`; a renamed file also has `previousPath` |
