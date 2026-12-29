# Citations

Scholarr can write a finished citation for you, or save the details of your papers as a file for citation
tools.

## Copy a finished citation

- **One paper:** press **Cite** on its own page.
- **Several papers:** on **Library → Works**, press **Work Editor**, tick some, then press
  **Cite Selected**. You get one reference list, in the order the style asks for.

Pick a style, press **Copy**, and paste it into your document. Italics are kept.

| Style | Good to know |
|---|---|
| APA 7 | APA wants only the first word of a title in capitals. Titles are copied as published, so change them yourself. |
| MLA 9 | |
| Chicago (author-date) | For citing as (Lonzetta 2018). |
| Chicago (notes) | Gives the entry for the reference list, not the footnote. |
| IEEE | A list is numbered from [1]. One paper has no number. |

## Export papers

- **Several papers:** on **Library → Works**, press **Export**. It takes every work the page shows, so a
  filter narrows it down. To choose them yourself, press **Work Editor**, tick some, then press
  **Export Selected**.
- **One paper:** press **Export** on its own page.

Then choose the kind of file. Both hold the same details, not the PDFs:

- **CSL-JSON** for Zotero, Pandoc and other citation tools.
- **BibTeX** for LaTeX.

## Use the file

- **Zotero:** **File → Import**, then pick the file. Scholarr can also
  [add each imported paper](Connect-settings.md#zotero) to Zotero by itself.
- **Pandoc:** cite a paper in your text with its [citation key](Files-and-naming.md#citation-keys), such as
  `[@lonzettaSecurityVulnerabilitiesBluetooth2018]`, then run:

  ```sh
  pandoc paper.md --citeproc --bibliography scholarr.json -o paper.docx
  ```

- **LaTeX:** cite a paper with its key, such as `\cite{lonzettaSecurityVulnerabilitiesBluetooth2018}`, and
  name the file with `\bibliography{scholarr}`. Titles keep their capitals in every style.
  If LaTeX stops at a formula in a title, load `amsmath` and `amssymb`; a few titles also use a shortcut of
  their own, such as `\R`, which you can define with `\newcommand{\R}{\mathbb{R}}`.

Scripts can get the same files from the [API](API.md#examples).

## Check before you publish

The details come from [OpenAlex](https://openalex.org) and are sometimes incomplete or wrong.

- When only the year is known, only the year is given.
- A preprint that has been published is given with its published details.
- For a chapter, the title of the book is often missing.
- A last name of two words may be split wrongly: "Khalil Ahmad Yousef" is given the last name Yousef.
- Formulas in titles may show as code.

Citations are written by [citeproc-js](https://github.com/Juris-M/citeproc-js) with styles from the
[Citation Style Language project](https://citationstyles.org/).
