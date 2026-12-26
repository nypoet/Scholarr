# Metadata settings

Where Scholarr looks up papers and researchers.

**Everybody needs** the first two settings. Without a key, Scholarr can't search or find new papers.

| Setting | Default | What it does |
|---|---|---|
| **OpenAlex API key** | Empty | Your free key from [openalex.org](https://openalex.org). It is never shown again once saved |
| **Contact email** | Empty | Sent to OpenAlex, Crossref and arXiv, so they can reach you about problems |
| **Prepaid credit per day ($)** | 0 | How much bought OpenAlex credit may be spent a day, after the free budget. 0 spends none |
| **OpenAlex budget** | | What is left today. See [the daily budget](Download-sources.md#openalexs-daily-budget) |
| **Wiley TDM token** | Empty | For downloading [Wiley papers](Download-sources.md#wiley-papers) |
| **Also try Wiley papers that aren't open access** | Off | Works only on a network with access to them, such as a university's |
| **Provider order** | | For information: OpenAlex comes first, and arXiv fills gaps. It can't be changed |

**Metadata Consumers**, each with an **Enable** switch, would write a paper's details to a file beside
it. Scholarr has none at present.
