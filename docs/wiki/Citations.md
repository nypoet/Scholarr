# Citations

Scholarr can save the details of your papers as a file for citation tools, so you don't type them again.

## Export papers

- **Several papers:** on **Library → Works**, press **Export**. It takes every work the page shows, so a
  filter narrows it down. To choose them yourself, press **Work Editor**, tick some, then press
  **Export Selected**.
- **One paper:** press **Export** on its own page.

Then choose the kind of file. Both hold the same details, not the PDFs:

- **CSL-JSON** for Zotero, Pandoc and other citation tools.
- **BibTeX** for LaTeX.

## Use the file

- **Zotero:** **File → Import**, then pick the file.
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

- When only the year is known, the file gives only the year.
- A preprint that has been published is given with its published details.
- For a chapter, the title of the book is often missing.
- A last name of two words may be split wrongly: "Khalil Ahmad Yousef" is given the last name Yousef.
- Formulas in titles may show as code.
