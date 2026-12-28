# API

Other programs and your own scripts can use Scholarr through its API: web addresses that answer
with JSON instead of a page.

## Which version

| Version | Names | Use it for |
|---|---|---|
| `/api/v2` | Researcher, work, version, collection | Anything new |
| `/api/v1` | Author, book, edition, series, as in Readarr | Programs made for Readarr, such as [Prowlarr](Prowlarr.md) and [dashboards](Dashboards.md) |

Both do the same things, and both stay. The [API list](API-list.md) has every call of `/api/v2`.

## Connect

Copy your API key from **[Settings → General](General-settings.md)**. The key gives full control of
Scholarr, so keep it secret. Send it in the `X-Api-Key` header with every call.

To try the examples below, set these two first:

```bash
SCHOLARR=http://localhost:7979
KEY=your-api-key
```

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/system/status"
```

If you set a URL base in Settings → General, add it to the address: `http://localhost:7979/scholarr`.

## Examples

List your researchers. Each one's `id` is what the other calls ask for:

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/researcher"
```

List the works of researcher 3:

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/work?researcherId=3"
```

Look up a researcher who isn't in your library:

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/researcher/lookup?term=Thaier%20Hayajneh"
```

Show the wanted works, 20 at a time, newest first:

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/wanted/missing?page=1&pageSize=20&sortKey=releaseDate&sortDirection=descending"
```

Show the files imported since a date:

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/history/since?date=2026-01-01&eventType=workFileImported"
```

Save your whole library for [citation tools](Citations.md). Add `?workIds=801&workIds=802` for only
some works, or use `/work/export/bibtex` for BibTeX:

```bash
curl -s -H "X-Api-Key: $KEY" "$SCHOLARR/api/v2/work/export" > scholarr.json
```

Stop monitoring work 801:

```bash
curl -s -X PUT -H "X-Api-Key: $KEY" -H "Content-Type: application/json" \
  -d '{"workIds": [801], "monitored": false}' "$SCHOLARR/api/v2/work/monitor"
```

## Start a job

A search, a refresh or a backup runs in the background. Send its name to `/api/v2/command`:

```bash
curl -s -X POST -H "X-Api-Key: $KEY" -H "Content-Type: application/json" \
  -d '{"name": "WorkSearch", "workIds": [801]}' "$SCHOLARR/api/v2/command"
```

The reply has the job's `id`. If it is 5, ask for `/api/v2/command/5` until its `status` is `completed` or
`failed`.

| Name | What it does | Also send |
|---|---|---|
| `WorkSearch` | Searches for works and downloads the best result | `workIds` |
| `ResearcherSearch` | Searches for a researcher's monitored works | `researcherId` |
| `MissingWorkSearch` | Searches for all wanted works | |
| `RefreshResearcher` | Updates a researcher's works, or everyone's | `researcherId`, or nothing |
| `RssSync` | Checks the indexers for new releases | |
| `Backup` | Makes a backup | |

## When a call fails

| Reply | Meaning |
|---|---|
| `400` | Something you sent is wrong. The reply says what |
| `401` | The API key is missing or wrong |
| `404` | Nothing has that address or `id` |

To be told when something happens instead of asking, use a [webhook](Webhooks.md).
