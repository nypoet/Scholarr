#!/usr/bin/env python3
# Scholarr: fetch sample OpenAlex, Crossref and arXiv responses for use as test fixtures.
# Copyright (C) 2026 Scholarr contributors. GPL-3.0-or-later, see LICENSE.md.
"""
Fetches a small, fixed set of responses from OpenAlex, Crossref and arXiv for a few
well-known researchers and saves them, trimmed, as test fixtures.

Standard library only. Follows the provider rules in docs/design.md:
- one shared rate limiter per provider (arXiv: one request every 3 seconds; Crossref and
  OpenAlex: well under their limits), one request at a time;
- Retry-After honoured, backoff with jitter on 429 and 503;
- a User-Agent with the contact email, and Crossref's mailto parameter;
- the OpenAlex API key is read from a file and never written to disk or printed.

Usage:
  python3 scripts/metadata-samples/fetch_samples.py --mailto you@example.org \
      [--key-file ~/.config/scholarr/openalex.key] [--out src/Scholarr.Core.Test/Files/Metadata]
"""

import argparse
import datetime
import json
import random
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

REPO_URL = "https://github.com/nypoet/Scholarr"
VERSION = "0.1.0"

# Researchers from different fields, so the fixtures cover different shapes of record:
# many arXiv preprints, mostly journal DOIs, and a mix of both.
RESEARCHERS = [
    {"slug": "bengio", "name": "Yoshua Bengio"},
    {"slug": "doudna", "name": "Jennifer Doudna"},
    {"slug": "tao", "name": "Terence Tao"},
]

WORKS_PER_RESEARCHER = 3
CROSSREF_WORKS_PER_RESEARCHER = 2
ARXIV_RESULTS = 3

# Seconds between requests, per provider
MIN_INTERVAL = {"openalex": 0.25, "crossref": 0.25, "arxiv": 3.0}
MAX_ATTEMPTS = 5


class Fetcher:
    def __init__(self, mailto, openalex_key):
        self.user_agent = f"Scholarr/{VERSION} (+{REPO_URL}; mailto:{mailto})"
        self.mailto = mailto
        self._key = openalex_key
        self._last = {}
        self.requests = []

    def _wait(self, provider):
        gap = MIN_INTERVAL[provider] - (time.monotonic() - self._last.get(provider, 0.0))
        if gap > 0:
            time.sleep(gap)
        self._last[provider] = time.monotonic()

    def get(self, provider, url, params, description):
        """GET a URL with the provider's limits. `params` must not hold secrets; the
        OpenAlex key is added here and kept out of everything that is recorded."""
        query = dict(params)
        if provider == "openalex":
            query["api_key"] = self._key
        if provider == "crossref":
            query["mailto"] = self.mailto
        full = f"{url}?{urllib.parse.urlencode(query)}" if query else url

        for attempt in range(1, MAX_ATTEMPTS + 1):
            self._wait(provider)
            request = urllib.request.Request(full, headers={"User-Agent": self.user_agent})
            try:
                with urllib.request.urlopen(request, timeout=60) as response:
                    body = response.read()
                self.requests.append({"provider": provider, "what": description, "status": 200})
                return body
            except urllib.error.HTTPError as error:
                if error.code in (429, 503) and attempt < MAX_ATTEMPTS:
                    delay = _retry_after(error.headers.get("Retry-After")) or 2 ** attempt
                    delay += random.uniform(0, 1)
                    print(f"  {provider} {error.code}, waiting {delay:.1f}s", file=sys.stderr)
                    time.sleep(delay)
                    continue
                # The URL can hold the key, so report only what was asked for
                raise RuntimeError(f"{provider}: {description} failed with HTTP {error.code}") from None
            except urllib.error.URLError as error:
                if attempt < MAX_ATTEMPTS:
                    time.sleep(2 ** attempt + random.uniform(0, 1))
                    continue
                raise RuntimeError(f"{provider}: {description} failed: {error.reason}") from None
        raise RuntimeError(f"{provider}: {description} failed after {MAX_ATTEMPTS} attempts")


def _retry_after(value):
    if not value:
        return None
    try:
        return max(0.0, float(value))
    except ValueError:
        return None


def trim_work(work):
    """OpenAlex works carry long lists (references, yearly counts); keep a few of each so
    the fixtures stay small but keep their shape."""
    for field, keep in (("referenced_works", 3), ("related_works", 3), ("counts_by_year", 3), ("authorships", 3),
                        ("concepts", 3), ("topics", 2), ("keywords", 3), ("locations", 3), ("mesh", 3),
                        ("sustainable_development_goals", 2), ("grants", 2)):
        if isinstance(work.get(field), list):
            work[field] = work[field][:keep]
    for authorship in work.get("authorships") or []:
        for field in ("institutions", "affiliations", "raw_affiliation_strings", "countries"):
            if isinstance(authorship.get(field), list):
                authorship[field] = authorship[field][:2]
    # Abstracts belong to their publishers; keep the field's shape, not the text
    if work.get("abstract_inverted_index"):
        work["abstract_inverted_index"] = PLACEHOLDER_INVERTED_INDEX
    return work


PLACEHOLDER_ABSTRACT = "Abstract omitted from this test fixture."
PLACEHOLDER_INVERTED_INDEX = {word: [i] for i, word in enumerate(PLACEHOLDER_ABSTRACT.split())}


def strip_crossref_abstract(record):
    """Crossref abstracts are JATS XML supplied by the publisher; keep the markup, not the text."""
    message = record.get("message", {})
    if message.get("abstract"):
        message["abstract"] = f"<jats:p>{PLACEHOLDER_ABSTRACT}</jats:p>"
    return record


def trim_author(author):
    for field, keep in (("counts_by_year", 3), ("x_concepts", 3), ("topics", 3), ("affiliations", 3),
                        ("last_known_institutions", 3), ("topic_share", 3)):
        if isinstance(author.get(field), list):
            author[field] = author[field][:keep]
    return author


def bare_doi(doi):
    return doi.lower().replace("https://doi.org/", "") if doi else None


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--mailto", required=True, help="contact email for the User-Agent and Crossref's polite pool")
    parser.add_argument("--key-file", default="~/.config/scholarr/openalex.key", help="file holding the OpenAlex API key")
    parser.add_argument("--out", default=str(Path(__file__).resolve().parents[2] / "src/Scholarr.Core.Test/Files/Metadata"))
    args = parser.parse_args()

    key = Path(args.key_file).expanduser().read_text().strip()
    if not key:
        sys.exit("The OpenAlex key file is empty")

    out = Path(args.out)
    fetcher = Fetcher(args.mailto, key)
    files = {}

    def save(relative, data, binary=False):
        path = out / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        text = data.decode("utf-8") if binary else json.dumps(data, indent=2, ensure_ascii=False) + "\n"
        # Never write a secret or the contact address into a fixture
        if key in text or args.mailto.lower() in text.lower():
            sys.exit(f"Refusing to save {relative}: it contains the API key or the contact email")
        path.write_text(text, encoding="utf-8")
        files[relative] = path.stat().st_size
        print(f"  saved {relative} ({files[relative]} bytes)")

    researchers = []
    all_dois = []

    for person in RESEARCHERS:
        slug, name = person["slug"], person["name"]
        print(f"{name}")

        found = json.loads(fetcher.get("openalex", "https://api.openalex.org/authors",
                                       {"search": name, "per_page": 3}, f"author search: {name}"))
        found["results"] = [trim_author(a) for a in found.get("results", [])]
        save(f"openalex/authors-search-{slug}.json", found)

        match = next((a for a in found["results"] if a.get("orcid")), None)
        if not match:
            sys.exit(f"No OpenAlex author with an ORCID found for {name}")
        orcid = match["orcid"].rsplit("/", 1)[-1]

        author = json.loads(fetcher.get("openalex", f"https://api.openalex.org/authors/orcid:{orcid}", {},
                                        f"author by ORCID: {name}"))
        save(f"openalex/author-{slug}.json", trim_author(author))

        works = json.loads(fetcher.get("openalex", "https://api.openalex.org/works",
                                       {"filter": f"author.orcid:{orcid}", "sort": "cited_by_count:desc",
                                        "per_page": WORKS_PER_RESEARCHER},
                                       f"most-cited works: {name}"))
        works["results"] = [trim_work(w) for w in works.get("results", [])]
        save(f"openalex/works-{slug}.json", works)

        recent = json.loads(fetcher.get("openalex", "https://api.openalex.org/works",
                                        {"filter": f"author.orcid:{orcid}", "sort": "publication_date:desc",
                                         "per_page": WORKS_PER_RESEARCHER},
                                        f"recent works: {name}"))
        recent["results"] = [trim_work(w) for w in recent.get("results", [])]
        save(f"openalex/works-recent-{slug}.json", recent)

        dois = [bare_doi(w.get("doi")) for w in works["results"] + recent["results"] if w.get("doi")]
        dois = list(dict.fromkeys(dois))
        all_dois.extend(dois)

        for n, doi in enumerate(dois[:CROSSREF_WORKS_PER_RESEARCHER], 1):
            record = json.loads(fetcher.get("crossref", f"https://api.crossref.org/works/{urllib.parse.quote(doi)}", {},
                                            f"work by DOI: {doi}"))
            save(f"crossref/work-{slug}-{n}.json", strip_crossref_abstract(record))

        arxiv = fetcher.get("arxiv", "https://export.arxiv.org/api/query",
                            {"search_query": f'au:"{name}"', "start": 0, "max_results": ARXIV_RESULTS,
                             "sortBy": "submittedDate", "sortOrder": "descending"},
                            f"author search: {name}")
        save(f"arxiv/search-{slug}.xml", arxiv, binary=True)

        researchers.append({"slug": slug, "name": name, "orcid": orcid, "openalex_id": match["id"], "dois": dois})

    # One batched lookup, as Scholarr will do (OpenAlex allows up to 100 DOIs per call)
    batch = list(dict.fromkeys(all_dois))[:6]
    by_doi = json.loads(fetcher.get("openalex", "https://api.openalex.org/works",
                                    {"filter": "doi:" + "|".join(batch), "per_page": len(batch)},
                                    f"batched DOI lookup ({len(batch)} DOIs)"))
    by_doi["results"] = [trim_work(w) for w in by_doi.get("results", [])]
    save("openalex/works-by-doi.json", by_doi)

    manifest = {
        "fetched": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "tool": "scripts/metadata-samples/fetch_samples.py",
        "researchers": researchers,
        "requests": fetcher.requests,
        "files": dict(sorted(files.items())),
    }
    save("manifest.json", manifest)
    print(f"{len(fetcher.requests)} requests, {len(files)} files, {sum(files.values())} bytes")


if __name__ == "__main__":
    main()
