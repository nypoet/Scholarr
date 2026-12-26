#!/usr/bin/env python3
"""Turn docs/wiki into pages for the GitHub wiki: python3 scripts/build_wiki.py <output folder>

GitHub shows a page's file name as its title and links to pages without ".md", so the first heading
is dropped and links are rewritten. Links to files outside docs/wiki point at the repository.
"""
import re
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
WIKI = REPO_ROOT / "docs" / "wiki"
URL = "https://github.com/nypoet/Scholarr"
LINK = re.compile(r"\]\((?!https?://|mailto:|#)([^)\s#]+)(#[^)\s]*)?\)")


def convert(page: Path) -> str:
    text = page.read_text(encoding="utf-8")

    if not page.name.startswith("_"):
        title = page.stem.replace("-", " ")
        heading, _, text = text.partition("\n")
        if heading != f"# {title}":
            sys.exit(f"{page.name}: the first line should be '# {title}'")
        text = text.lstrip("\n")

    def link(match: re.Match) -> str:
        target = (page.parent / match[1]).resolve()
        anchor = match[2] or ""
        if not target.exists():
            sys.exit(f"{page.name}: nothing at {match[1]}")
        if target.parent == WIKI and target.suffix == ".md":
            return f"]({URL}/wiki/{target.stem}{anchor})"
        return f"]({URL}/blob/main/{target.relative_to(REPO_ROOT).as_posix()}{anchor})"

    return LINK.sub(link, text)


def main() -> None:
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    for page in sorted(WIKI.glob("*.md")):
        (out / page.name).write_text(convert(page), encoding="utf-8")
        print(page.name)


if __name__ == "__main__":
    main()
