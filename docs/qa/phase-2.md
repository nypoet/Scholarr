# Phase 2 QA pass

Checklist and findings of the Phase 2 QA pass (#47): every screen of the UI, checked for wording
left over from Readarr (book, author, edition, series, Calibre, audio formats) and missing paper fields.

Swept on 2026-12-09 with `scripts/ui-sweep/sweep.js` on the dev instance (73 screens, sample rows
where pages were empty), then reviewed by eye. Each area below is one issue; all four are fixed (#55–#58).

## Monitoring options and Add New (#55)

The monitor choices and the add modals still talk about books.

- [x] Monitor options: "All Books", "Future Books", "Missing Books", "Existing Books", "Only First Book", "Only Latest Book", "Only This Book". Not in en.json: the option list is hard-coded in the frontend. Screens: add-new-researcher-modal, add-new-work-modal, monitoring, researcher-work-monitoring, researchers-editor.
- [x] Add modals: "Start search for missing books" (researcher) and "Start search for new book" (work). Screens: add-new-researcher-modal, add-new-work-modal.

## Researcher and work pages (#56)

Tooltips, delete modals and empty messages say author and book; a Goodreads rating is still shown.

- [x] Tooltip on every work's monitor toggle: "Cannot toggle monitored state when author is unmonitored". Screens: researcher, researcher-work-editor.
- [x] Delete researcher: "Delete Author Folder" and "Delete the author folder and its contents". Screens: researcher-delete.
- [x] Delete work: "Delete 0 Book Files" and "Delete the book files". Screens: work-delete.
- [x] Empty messages: "No book files to manage." (Files tabs), "No book files were found in the selected folder" (manual import) and "…matched to known books." (Unmapped Files). Screens: researcher-manual-import.
- [x] A heart rating ("0.0") on the researcher page and on Add New work results, plus an optional Rating column and sort in the researchers list: Goodreads popularity, which papers do not have. Screens: researcher, add-new-results.
- [x] Minor: long work titles scroll sideways in the work page header instead of wrapping (inherited from Readarr). Screens: work.

## Calibre and audio leftovers (#57)

Settings and actions for e-book and audiobook files that do nothing for PDFs.

- [x] Settings → Metadata: the "Calibre Metadata" section (Send Metadata to Calibre, Update Covers, Embed Metadata) and "Write Metadata to Audio Files" (Tag Audio Files with Metadata). Screens: settings-metadata.
- [x] Retag: "Preview Retag" on researcher and work pages, "Retag Selected Researchers" and the "On Work Retag" connection trigger. Retagging writes e-book and audio tags; PDFs get none. Screens: researcher-preview-retag, work.
- [x] Root folders can still be set up as a Calibre Content Server (CalibreSettings and related keys in en.json; the root folder modal was not opened by the sweep).
- [x] Settings → General → URL Base help says "Adds a prefix to the Calibre url": the key UrlBaseHelpText is shared with the Calibre settings. Screens: settings-general.

## Settings and calendar wording (#58)

Two small leftovers in profiles and the iCal link.

- [x] Delay profile help: "This is the default profile. It applies to all author that don't have an explicit profile." Screens: settings-delay-profile.
- [x] The iCal feed URL ends in /feed/v1/calendar/Readarr.ics (route in CalendarFeedController and the link modal). Screens: calendar-ical.

## Result

A sweep after #55–#58 (72 screens; the Preview Retag screen is gone with #57) flags only the
false positives below and the e-book and audio quality names left for #52. The fixes also covered
leftovers the sweep cannot open: the import list monitor options, the Wanted search-all prompt,
delete and move prompts, researcher cards' work counts, error messages, the "Genres" label (now
"Topics"), the Goodreads rating (removed; real researcher numbers are #59), the Calibre root folder
fields and the media management file date option. The iCal feed moved to
`/feed/v1/calendar/Scholarr.ics`; the old address answers until v2 (#54).

## Known gaps

Already tracked, so no new issue.

- #52: Quality profiles "eBook" and "Spoken"; qualities MOBI, EPUB, AZW3, Unknown Audio, MP3, M4B, FLAC; "Limits are automatically adjusted for the book duration" (Settings → Quality). The version-based quality ladder replaces them.
- #50: Works show one researcher; co-authors come with #50.
- #51: Poster and overview cards lack paper fields.
- #54: API JSON names, query parameters and webhook payloads keep Readarr names until v2.

## Not leftovers

- Monitoring page: words like "series", "book" and "author" inside arXiv comments shown after titles are library data.
- Metadata profile help lists OpenAlex work types, which include "book" and "book-chapter".
- Other languages' translations are kept unchanged by decision.

## Screens checked

Rerun the sweep with `scripts/ui-sweep/README.md` to see these again.

- [x] `researchers` (/authors)
- [x] `researchers-table-options` (/authors)
- [x] `researchers-view-menu` (/authors)
- [x] `researchers-sort-menu` (/authors)
- [x] `researchers-filter-menu` (/authors)
- [x] `researchers-editor` (/authors)
- [x] `add-new` (/add/search)
- [x] `add-new-results` (/add/search)
- [x] `add-new-researcher-modal` (/add/search)
- [x] `add-new-work-modal` (/add/search)
- [x] `monitoring` (/shelf)
- [x] `works` (/books)
- [x] `works-table` (/books)
- [x] `works-overview` (/books)
- [x] `works-filter-menu` (/books)
- [x] `works-custom-filter` (/books)
- [x] `unmapped-files` (/unmapped)
- [x] `researcher` (/author/<researcher>)
- [x] `researcher-collections` (/author/<researcher>)
- [x] `researcher-history` (/author/<researcher>)
- [x] `researcher-search` (/author/<researcher>)
- [x] `researcher-files` (/author/<researcher>)
- [x] `researcher-edit` (/author/<researcher>)
- [x] `researcher-delete` (/author/<researcher>)
- [x] `researcher-preview-rename` (/author/<researcher>)
- [x] `researcher-preview-retag` (/author/<researcher>)
- [x] `researcher-manual-import` (/author/<researcher>)
- [x] `researcher-work-monitoring` (/author/<researcher>)
- [x] `researcher-work-editor` (/author/<researcher>)
- [x] `work` (/book/<work>)
- [x] `work-search` (/book/<work>)
- [x] `work-files` (/book/<work>)
- [x] `work-edit` (/book/<work>)
- [x] `work-delete` (/book/<work>)
- [x] `calendar` (/calendar)
- [x] `calendar-ical` (/calendar)
- [x] `calendar-options` (/calendar)
- [x] `queue` (/activity/queue)
- [x] `queue-options` (/activity/queue)
- [x] `history` (/activity/history)
- [x] `history-details` (/activity/history)
- [x] `history-filter-menu` (/activity/history)
- [x] `blocklist` (/activity/blocklist)
- [x] `wanted-missing` (/wanted/missing)
- [x] `wanted-cutoff-unmet` (/wanted/cutoffunmet)
- [x] `settings-mediamanagement` (/settings/mediamanagement)
- [x] `settings-profiles` (/settings/profiles)
- [x] `settings-quality` (/settings/quality)
- [x] `settings-customformats` (/settings/customformats)
- [x] `settings-indexers` (/settings/indexers)
- [x] `settings-downloadclients` (/settings/downloadclients)
- [x] `settings-importlists` (/settings/importlists)
- [x] `settings-connect` (/settings/connect)
- [x] `settings-metadata` (/settings/metadata)
- [x] `settings-tags` (/settings/tags)
- [x] `settings-general` (/settings/general)
- [x] `settings-ui` (/settings/ui)
- [x] `settings` (/settings)
- [x] `settings-quality-profile` (/settings/profiles)
- [x] `settings-metadata-profile` (/settings/profiles)
- [x] `settings-delay-profile` (/settings/profiles)
- [x] `settings-add-custom-format` (/settings/customformats)
- [x] `settings-indexers-add` (/settings/indexers)
- [x] `settings-downloadclients-add` (/settings/downloadclients)
- [x] `settings-importlists-add` (/settings/importlists)
- [x] `settings-connect-add` (/settings/connect)
- [x] `system-status` (/system/status)
- [x] `system-tasks` (/system/tasks)
- [x] `system-backup` (/system/backup)
- [x] `system-updates` (/system/updates)
- [x] `system-events` (/system/events)
- [x] `system-log-files` (/system/logs/files)
- [x] `not-found` (/no-such-page)
