# Metadata provider fixtures

Real responses from OpenAlex, Crossref and arXiv for three researchers, used to test Scholarr's
metadata providers without calling the services. `manifest.json` lists the researchers (with their
ORCIDs), every request made and every file.

| Folder | Source | What is in it |
|---|---|---|
| `openalex/` | [OpenAlex API](https://docs.openalex.org) | Author search, author by ORCID, most-cited and most recent works, one batched DOI lookup |
| `crossref/` | [Crossref REST API](https://api.crossref.org) | Single works by DOI |
| `arxiv/` | [arXiv API](https://info.arxiv.org/help/api/) | Author searches (Atom XML); `search-doudna.xml` is a real search with few or no matches |

## Changes from the raw responses

- **Trimmed:** long lists (references, related works, yearly counts, authors, locations, topics,
  MeSH terms) keep their first few entries, and each author keeps at most two affiliations, so the
  files stay small but keep their shape.
- **Abstracts replaced:** abstracts belong to their publishers, so OpenAlex's
  `abstract_inverted_index` and Crossref's `abstract` hold the placeholder "Abstract omitted from
  this test fixture." in the same format. arXiv abstracts are kept: arXiv publishes its metadata
  under CC0.
- No API key or contact address appears in any file; the tests check this.

## Licenses

- OpenAlex data: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).
- Crossref metadata: free to reuse without restriction (abstracts excepted, which is why they are
  replaced).
- arXiv metadata: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

## Regenerating

```sh
python3 scripts/metadata-samples/fetch_samples.py --mailto you@example.org
```

The script reads the OpenAlex API key from `~/.config/scholarr/openalex.key` (change it with
`--key-file`), keeps to each provider's rate limit (arXiv: one request every 3 seconds) and makes
about 22 requests. Live data changes, so tests should check the shape and mapping of these
records, not that they match today's values.
