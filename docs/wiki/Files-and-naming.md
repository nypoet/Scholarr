# Files and naming

Each researcher gets a folder in your root folder, and each paper a file in it. Unless you change it,
a paper is saved as its short title and year:

```
/papers/Thaier S. Hayajneh/MalScore (2025).pdf
```

## Change the names

1. In **Settings → Media Management**, find **Work Naming**.
2. **Rename Works** must be on. If it is off, files keep the name they were downloaded with.
3. Edit **Standard Work Format**. The button beside it lists every part you can use, with examples.
4. Save. New files use the new names.

To rename existing files, open a researcher and choose **Preview Rename**. It shows each change before
you apply it.

## Useful parts

| Part | Gives |
|---|---|
| `{Work Title}`, `{Work ShortTitle}` | The title, with or without its subtitle |
| `{Work Year}` | Year of publication |
| `{Work FirstAuthor}` | First author's last name |
| `{Work Citekey}` | Citation key |
| `{Venue}` | Journal or conference |
| `{Work Doi}`, `{Work ArxivId}` | Identifiers |
| `{Version Type}` | Preprint, accepted or published |

For example, `{Work Year} - {Work FirstAuthor} - {Work ShortTitle}` gives
`2025 - Czaplicki - MalScore.pdf`.

## Citation keys

Every paper has a citation key for use in LaTeX, in the style of Better BibTeX, such as
`hafidOptimizingIntrusionDetection2025`. It is on the paper's page: click it to copy. A key never
changes once it is set. If two papers would get the same one, the later paper gets an extra letter.

## Papers with several authors

A shared paper is stored once, in the folder of the researcher it is
[filed under](Researchers.md#papers-with-several-authors).

## Add papers you already have

Add the folder that holds them as a root folder. Scholarr recognises each PDF and matches it to a
work in your library. It does the same when you put a new file in the folder. It never adds a researcher
or a work by itself.

It looks for these, in this order:

1. The DOI or arXiv number on the first page.
2. The title stored in the PDF.
3. The title in the file's name, unless the first page shows that it is a different paper.

**Library → Unmapped Files** lists the files it couldn't match. There you can:

- Match a file yourself, with the person icon in its row.
- Press **Add Missing Researchers**. It files the papers it recognises under an author you already have.
  For the rest, it adds the author most of the papers share. A paper that shares no author with another
  file stays here; add one of its authors yourself, and the next press matches it.
  Before anything changes, you see who would be added and with which papers, and can untick anyone.
  The papers of a researcher you untick stay here.

A researcher added this way lists only the papers you have files of. To list everything they have
published, [edit the researcher](Researchers.md) and choose *All Works*.
