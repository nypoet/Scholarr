# Citations

Scholarr can save the details of your papers as a file for citation tools, so you don't type them again.

## Export papers

- **Several papers:** on **Library → Works**, press **Export**. It saves every work the page shows, so a
  filter narrows it down. To choose them yourself, press **Work Editor**, tick some, then press
  **Export Selected**.
- **One paper:** press **Export** on its own page.

The file is **CSL-JSON**, which Zotero, Pandoc and other citation tools read. It holds details only, not
the PDFs.

## Use the file

- **Zotero:** **File → Import**, then pick the file.
- **Pandoc:** cite a paper in your text with its [citation key](Files-and-naming.md#citation-keys), such as
  `[@lonzettaSecurityVulnerabilitiesBluetooth2018]`, then run:

  ```sh
  pandoc paper.md --citeproc --bibliography scholarr.json -o paper.docx
  ```

Scripts can get the same file from the [API](API.md#examples).

## Check before you publish

The details come from [OpenAlex](https://openalex.org) and are sometimes incomplete or wrong.

- When only the year is known, the file gives only the year.
- A preprint that has been published is given with its published details.
- For a chapter, the title of the book is often missing.
- A last name of two words may be split wrongly: "Khalil Ahmad Yousef" is given the last name Yousef.
- Formulas in titles may show as code.
