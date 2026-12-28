# Metadata field mapping

Where each Scholarr field comes from in OpenAlex, Crossref and arXiv, and where it is stored.
Written from real responses in
[`src/Scholarr.Core.Test/Files/Metadata`](../src/Scholarr.Core.Test/Files/Metadata/README.md);
`MetadataMappingDocFixture` checks that every OpenAlex and Crossref path and every arXiv element
in the tables below appears in those fixtures.

## How to read the tables

- **Stored in** is the existing model property the value goes into. A Version is the
  class `WorkVersion`, and the database uses the same names.
  **New** means the model has no place for it yet: a column to add when the provider
  that fills it is built.
- **OpenAlex** paths are relative to an author object (Researcher table) or a work object (all
  other tables). **Crossref** paths are relative to `message` in a single-work response.
  **arXiv** names are elements of an Atom `<entry>`.
- `a.b` is a nested field; `a[]` means any element of the list `a`; `—` means the provider does
  not have it.
- **Precedence** follows the design rule: the first provider with a value wins, in the fixed
  order OpenAlex → Crossref → arXiv, and the provider of each value is stored. Exceptions are
  noted per row.

## Identifiers

Stored in one normal form so records from different providers can be matched:

| Identifier | Providers send | Stored as |
|---|---|---|
| DOI | OpenAlex `https://doi.org/10.1109/TIT.2005.862083`; Crossref `10.1109/TIT.2005.862083` | Lower-case bare DOI: `10.1109/tit.2005.862083` |
| ORCID | `https://orcid.org/0000-0002-0140-7641` | Bare ORCID: `0000-0002-0140-7641` (the final character can be `X`) |
| OpenAlex ID | `https://openalex.org/A5066728260` (author), `.../W...` (work), `.../S...` (source) | Bare ID: `A5066728260` |
| arXiv ID | OpenAlex `https://arxiv.org/abs/1409.0473`; arXiv `http://arxiv.org/abs/2610.02945v2` | ID without version: `2610.02945`; the version (`v2`) is part of the Version, not the Work |

## Researcher

| Field | Stored in | OpenAlex | Crossref | arXiv | Notes |
|---|---|---|---|---|---|
| OpenAlex author ID | `ResearcherMetadata.ForeignResearcherId` | `id` | — | — | The key Scholarr refreshes by |
| ORCID | New | `orcid`, `ids.orcid` | — | — | What the user adds a researcher by. A researcher may have no ORCID |
| Name | `ResearcherMetadata.Name` | `display_name` | — | — | Sort names (`SortName`, `NameLastFirst`) are derived from it |
| Other names | `ResearcherMetadata.Aliases` | `display_name_alternatives` | — | — | Used to match author names on works |
| Current institution | `ResearcherMetadata.Disambiguation` (name only) | `last_known_institutions[].display_name`, `last_known_institutions[].ror` | — | — | Shown next to the name to tell people with the same name apart. The ROR ID needs a new column |
| Works count | New | `works_count` | — | — | |
| Citation count | `ResearcherMetadata.CitationCount` | `cited_by_count` | — | — | OpenAlex's total over all their papers. `ResearcherMetadata.Ratings` is not reused: it holds star ratings |
| h-index | `ResearcherMetadata.HIndex` | `summary_stats.h_index` | — | — | |
| i10-index | `ResearcherMetadata.I10Index` | `summary_stats.i10_index` | — | — | |
| Links | `ResearcherMetadata.Links` | `id`, `ids.orcid` | — | — | OpenAlex and ORCID profile pages |
| Biography | `ResearcherMetadata.Overview` | — | — | — | No provider has one; left for the user |

## Work

| Field | Stored in | OpenAlex | Crossref | arXiv | Notes |
|---|---|---|---|---|---|
| OpenAlex work ID | `Work.ForeignWorkId` | `id` | — | — | |
| DOI | `Work.Doi` | `doi`, `ids.doi` | `DOI` | — | Normal form above. arXiv adds a DOI element only when the author supplies one (none in the fixtures) |
| arXiv ID | `Work.ArxivId` | `ids.arxiv` | — | `id` | Normal form above |
| Title | `Work.Title` | `title`, `display_name` | `title[]` | `title` | arXiv titles can wrap across lines; collapse whitespace |
| Publication date | `Work.ReleaseDate` | `publication_date` | `issued.date-parts`, `published.date-parts` | `published` | Crossref dates may have only a year and month. arXiv's date is the first submission |
| Work type | `Work.WorkType` | `type` | `type` | — | article, preprint, review, dataset, book-chapter… arXiv entries are always preprints. Metadata profiles filter on this |
| Authors | `Work.WorkAuthors` (every author); `Work.ResearcherMetadataId` (the researcher the work is filed under) | `authorships[].author.display_name`, `authorships[].author.orcid`, `authorships[].author_position` | `author[].given`, `author[].family`, `author[].sequence` | `author`, `name` | Stored in the `WorkAuthors` table in the paper's order (#87). An author OpenAlex could not identify has a name (`raw_author_name`) but no ID. A capped list (`is_authors_truncated`) is marked by `Work.WorkAuthorsTruncated` |
| Abstract | `WorkVersion.Overview` | `abstract_inverted_index` | `abstract` | `summary` | OpenAlex sends word → positions; rebuild the text. Crossref sends JATS XML; strip the tags. Precedence: arXiv first for preprints, then OpenAlex, then Crossref |
| Language | `WorkVersion.Language` | `language` | — | — | ISO 639-1 code |
| Subjects | `Work.Genres` | `topics[].display_name`, `keywords[].display_name` | — | `category` | arXiv categories are codes (`math.CO`); keep them as they are. Crossref's subject list is empty in practice and is not used |
| Citation count | `Work.CitationCount` | `cited_by_count` | `is-referenced-by-count` | — | Counts differ by provider; store OpenAlex's |
| Retracted | `Work.IsRetracted` | `is_retracted` | — | — | Show retracted works clearly; never upgrade them |
| Links | `Work.Links` | `id` | `URL` | `link` | The OpenAlex page. The work page links the DOI and arXiv ID from `Work.Doi` and `Work.ArxivId`; landing pages are Version links |

## Version

A Work has one Version per copy found (#62): the arXiv preprint (its latest `vN`), an accepted
manuscript in a repository, the publisher's version. OpenAlex lists them as `locations`; every
location is kept, closed ones too, and the quality ladder in the design doc ranks them.

Each Version has a key that survives refreshes, starting with the work ID because keys are unique
across the database: `W…:arxiv:<arXiv ID>` for the arXiv copy (OpenAlex's arxiv.org location and
the arXiv fill-in job update the same Version), `W…:S…` for a copy in an OpenAlex source, and the
landing page when there is no source or the source has more than one copy. OpenAlex's primary
copy is listed first and monitored, and holds the abstract, language and page count. When a copy
disappears, its files move to a remaining copy with the same landing page, else to the monitored
one.

OpenAlex sometimes lists a preprint and its published paper as two works. When they are surely the
same paper (the same arXiv ID, or the same title and authors, and only one published work fits),
the preprint is merged into the published work (#100): its Versions, files and history move there
and keep their keys, so a merged work's arXiv copy starts with the preprint's work ID. The
`WorkMerges` table remembers the merge, and every refresh, search and Add New treats the preprint's
ID as the published work. Split on the work page undoes a merge from that table and marks it, so
the preprint is never merged again (#101). arXiv's own `doi` field is not used for this: it is
rarely filled in, and was wrong on the one preprint where it was.

| Field | Stored in | OpenAlex | Crossref | arXiv | Notes |
|---|---|---|---|---|---|
| Version type | `WorkVersion.VersionType` | `locations[].version`, `locations[].is_accepted`, `locations[].is_published` | — | — | `submittedVersion` → preprint, `acceptedVersion` → accepted manuscript, `publishedVersion` → published. Can be missing (null) |
| arXiv version | `WorkVersion.ArxivVersion` | — | — | `id`, `updated` | The `vN` suffix of `id`; `updated` is that version's date. arXiv is the authority on version history |
| Host | `WorkVersion.Publisher` | `locations[].source.display_name`, `locations[].source.host_organization_name` | `publisher` | — | For an arXiv copy the host is arXiv |
| Landing page | `WorkVersion.Links` | `locations[].landing_page_url` | `URL`, `resource.primary.URL` | `link` | arXiv's `link` with `rel="alternate"` |
| PDF URL | `WorkVersion.PdfUrl` | `locations[].pdf_url`, `best_oa_location.pdf_url` | `link[].URL` | `link` | arXiv's `link` with `title="pdf"`. Crossref links are often paywalled; check `link[].content-type` |
| Licence | `WorkVersion.License` | `locations[].license` | `license[].URL` | — | Shown so users know what they may share |
| Open access | `Work.OpenAccessStatus` for the work; per copy: `WorkVersion.IsOpenAccess` | `locations[].is_oa`, `open_access.oa_status`, `open_access.oa_url` | — | — | `oa_status`: gold, diamond, green, hybrid, bronze, closed. Only open copies are downloaded by the built-in sources |
| Pages | `Work.Pages`, `WorkVersion.PageCount` | `biblio.first_page`, `biblio.last_page` | `page` | — | Kept as written, such as `1735-1780` or `e0123456`. Page count = last − first + 1 when both are numbers |
| Volume and issue | `Work.Volume`, `Work.Issue` | `biblio.volume`, `biblio.issue` | `volume`, `issue` | — | Kept as written, for citations |
| Comment | `WorkVersion.Disambiguation` | — | — | `arxiv:comment` | Author's note such as "12 pages, accepted to ICML" |

## Collection

A Collection is a venue (journal or conference), an arXiv category or a saved search. Venues come
from the source a work was published in.

| Field | Stored in | OpenAlex | Crossref | arXiv | Notes |
|---|---|---|---|---|---|
| OpenAlex source ID | `Work.VenueId`; later `Collection.ForeignCollectionId` | `primary_location.source.id` | — | — | Stored on the work (bare `S…` ID) until venues become collections |
| Name | `Work.VenueName`; later `Collection.Title` | `primary_location.source.display_name` | `container-title[]` | `arxiv:primary_category` | For arXiv, the collection is the primary category (`term` attribute) |
| ISSN | New | `primary_location.source.issn_l`, `primary_location.source.issn` | `ISSN[]` | — | `issn_l` links print and electronic ISSNs; match on it |
| Venue type | New | `primary_location.source.type` | — | — | journal, conference, repository, book series |
| Publisher | New | `primary_location.source.host_organization_name` | `publisher` | — | |

## Not mapped

Kept out on purpose, for now: funders and grants, MeSH terms, references and related works
(Phase 5 citation features may add them), concepts (superseded by topics), APC prices, and
Crossref's `reference` list.
