# UI settings

How Scholarr looks: dates, colours, language, and what it shows about a researcher.

| Setting | Default | What it does |
|---|---|---|
| **First Day of Week** | Your system's | Sunday or Monday, in the calendar |
| **Week Column Header** | `Tue 3/25` | The dates above the calendar's week view |
| **Short Date Format** | `Mar 25 2014` | Dates in lists |
| **Long Date Format** | `Tuesday, March 25, 2014` | Dates when you hover over one |
| **Time Format** | `5pm/5:30pm` | 12-hour or 24-hour times |
| **Show Relative Dates** | On | Says *Today* or *Yesterday* where it fits |
| **Theme** | Auto | Light or dark. *Auto* follows your device |
| **Paper Card Design** | First page | How a paper without a cover picture is drawn. See [Paper cards](#paper-cards) |
| **Show Figures on Cards** | On | Uses a figure from a downloaded paper's PDF on its *First page* card |
| **Enable Color-Impaired Mode** | Off | Adds patterns, so nothing depends on colour alone |
| **Show Citations** | On | How often all of a researcher's papers have been cited |
| **Show h-index** | Off | An h-index of 32 means 32 papers with at least 32 citations each |
| **Show i10-index** | Off | How many papers have at least 10 citations each |
| **Show Institution** | Off | A researcher's current institution, on their page |
| **UI Language** | English | Reload the page after changing it. Some translations are incomplete |

## Researcher numbers

The last four *Show* settings cover the researcher's page and the results in **Add New**. Add New
always shows the institution, because it tells people with the same name apart.

The researchers list has its own choices, under **Options**: columns for the table, and tick boxes
for the poster and overview cards. You can also sort and filter the list by all four.

The numbers come from OpenAlex and count all of a researcher's papers, including ones that are not
in your library. They can differ from Google Scholar. A researcher added before this feature gets
them at the next refresh.

## Paper cards

Papers rarely have a cover picture, so Scholarr draws a card with the title, authors, journal and
year. One design is used for the whole library:

- **First page** looks like the top of a printed paper.
- **Journal cover** has one colour per journal, so papers from the same place look alike. With many
  journals, some share a similar colour.
- **Plain dark** is the same dark card for every paper.

Small cards show only the title, and the smallest only the design.

On a *First page* card, a downloaded paper shows the first good figure from its PDF. Papers already in
your library get theirs at the researcher's next refresh. Charts drawn as lines can't be read, so some
papers keep the plain card.

To use another figure, or none, open the paper and press **Choose Figure**. A figure you picked goes
back to the first one when the PDF is replaced; *No figure* stays.

## Paper details on cards

The poster and overview cards of **Library → Works** can show the venue and year, citations, version
and DOI. Choose them under **Options**, separately for each view. Posters start
with the title, authors, monitored status, and venue and year. The overview also shows the abstract,
if there is one. A retracted paper always has a red
label on its poster.
