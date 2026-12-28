#!/usr/bin/env python3
"""Turn docs/wiki into pages for the GitHub wiki: python3 scripts/build_wiki.py <output folder>

GitHub shows a page's file name as its title and links to pages without ".md", so the first heading
is dropped and links are rewritten. Links to files outside docs/wiki point at the repository.
The lists on the two API pages come from openapi-v2.json, the description of /api/v2.
"""
import json
import re
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
WIKI = REPO_ROOT / "docs" / "wiki"
URL = "https://github.com/nypoet/Scholarr"
API = REPO_ROOT / "src" / "Scholarr.Api.V1" / "openapi-v2.json"
PREFIX = "/api/v2"
MARK = "<!-- The list is added here when the wiki is published -->"
METHODS = ("get", "post", "put", "delete")
LINK = re.compile(r"\]\((?!https?://|mailto:|#)([^)\s#]+)(#[^)\s]*)?\)")


def convert(page: Path, text: str) -> str:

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


def plain(name: str) -> str:
    """DownloadClientConfig -> Download client config"""
    return re.sub(r"(?<=[a-z])(?=[A-Z])", " ", name).capitalize()


def kind(schema: dict, records: dict, page: str = "") -> str:
    """What a field, parameter or reply holds, with a link when it is a record"""
    if "$ref" in schema:
        name = schema["$ref"].rsplit("/", 1)[1]
        if "enum" in records[name]:
            return " \\| ".join(f"`{value}`" for value in records[name]["enum"])
        return f"[{name}]({page}#{name.lower()})"
    if schema.get("type") == "array":
        return f"list of {kind(schema['items'], records, page)}"
    if "additionalProperties" in schema:
        return "names and values"
    names = {"string": "text", "integer": "number", "number": "number", "boolean": "true or false", "object": "object"}
    text = {"date-time": "date and time", "binary": "file"}.get(schema.get("format")) or names.get(schema.get("type"), "any value")
    return f"{text}, normally `{json.dumps(schema['default'])}`" if "default" in schema else text


def body_of(part: dict, records: dict) -> str:
    for media, content in part.get("content", {}).items():
        if media in ("application/json", "multipart/form-data"):
            return kind(content.get("schema", {}), records, "API-records.md")
    return "a file" if part.get("content") else ""


def api_calls(api: dict) -> str:
    records = api["components"]["schemas"]
    groups: dict[str, list[str]] = {}
    for path, methods in api["paths"].items():
        for method in METHODS:
            if method not in methods:
                continue
            call = methods[method]
            takes = [f"`{p['name']}`: {kind(p['schema'], records)}" for p in call.get("parameters", []) if p["in"] == "query"]
            body = body_of(call.get("requestBody", {}), records)
            if body:
                takes.append(f"Body: {body}")
            reply = body_of(call["responses"].get("200", {}), records)
            groups.setdefault(plain(call["tags"][0]), []).append(
                f"| `{method.upper()} {path.removeprefix(PREFIX)}` | {'<br>'.join(takes)} | {reply or 'Not described'} |")
    return "\n\n".join(f"## {name}\n\n| Call | Takes | Returns |\n|---|---|---|\n" + "\n".join(groups[name]) for name in sorted(groups))


def api_records(api: dict) -> str:
    records = api["components"]["schemas"]
    parts = []
    for name, record in sorted(records.items()):
        if "enum" in record:
            continue
        fields = [f"| `{field}` | {kind(schema, records)} |" for field, schema in record.get("properties", {}).items()]
        parts.append(f"## {name}\n\n" + ("| Field | Holds |\n|---|---|\n" + "\n".join(fields) if fields else "Its fields aren't described."))
    return "\n\n".join(parts)


def add_lists(pages: dict[str, str]) -> None:
    api = json.loads(API.read_text(encoding="utf-8"))
    for name, lists in (("API-list.md", api_calls), ("API-records.md", api_records)):
        if pages[name].count(MARK) != 1:
            sys.exit(f"{name}: needs the line '{MARK}' once")
        pages[name] = pages[name].replace(MARK, lists(api))

    calls = {(method.upper(), path.removeprefix(PREFIX)) for path, methods in api["paths"].items() for method in methods}
    missing = [call for call in calls if f"| `{call[0]} {call[1]}` |" not in pages["API-list.md"]]
    if missing:
        sys.exit(f"API-list.md: these calls are missing: {missing}")

    # The examples name real calls
    known = [re.compile(re.sub(r"\{\w+\}", "[^/]+", path)) for path in api["paths"]]
    for path in re.findall(r"(/api/v2/[\w/]+)", pages["API.md"]):
        if not any(pattern.fullmatch(path) for pattern in known):
            sys.exit(f"API.md: there is no {path}")


def main() -> None:
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    pages = {page.name: page.read_text(encoding="utf-8") for page in sorted(WIKI.glob("*.md"))}
    add_lists(pages)
    for name, text in pages.items():
        page = WIKI / name
        (out / name).write_text(convert(page, text), encoding="utf-8")
        print(page.name)


if __name__ == "__main__":
    main()
