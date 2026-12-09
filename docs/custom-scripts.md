# Custom scripts

Settings → Connect → Custom Script runs a script on the events you choose. Scholarr passes
details as environment variables, listed below for each event. Every script gets `Scholarr_EventType`.
Values that hold several items separate them with `|` (dates with `,`).

Readarr scripts used `Readarr_` variables with Author and Book names; they do not work unchanged.
Webhooks still send Readarr-style JSON until the v2 API (#54).

## Grab

A release was sent to a download client.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |
| `Scholarr_Release_WorkCount` | Number of works in the release |
| `Scholarr_Release_WorkReleaseDates` | Their publication dates, separated by `,` |
| `Scholarr_Release_WorkTitles` | Their titles, separated by `\|` |
| `Scholarr_Release_WorkIds` | Their Scholarr IDs, separated by `\|` |
| `Scholarr_Release_OpenAlexIds` | Their OpenAlex IDs, separated by `\|` |
| `Scholarr_Release_Title` | The release's title |
| `Scholarr_Release_Indexer` | The indexer it came from |
| `Scholarr_Release_Size` | Its size in bytes |
| `Scholarr_Release_Quality` | Its quality |
| `Scholarr_Release_QualityVersion` | Its quality revision (2 for a proper) |
| `Scholarr_Release_ReleaseGroup` | Its release group |
| `Scholarr_Release_IndexerFlags` | The indexer's flags |
| `Scholarr_Download_Client` | The download client's name |
| `Scholarr_Download_Client_Type` | The download client's type |
| `Scholarr_Download_Id` | The download client's ID for the download |

## Download

A download was imported.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_Path` | The researcher's folder |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |
| `Scholarr_Work_Id` | The work's Scholarr ID |
| `Scholarr_Work_Title` | The work's title |
| `Scholarr_Work_OpenAlexId` | The work's OpenAlex ID (W…) |
| `Scholarr_Work_ReleaseDate` | The work's publication date |
| `Scholarr_Download_Client` | The download client's name |
| `Scholarr_Download_Client_Type` | The download client's type |
| `Scholarr_Download_Id` | The download client's ID for the download |
| `Scholarr_AddedWorkPaths` | Imported files, separated by `\|` |
| `Scholarr_DeletedPaths` | Files replaced by the import, separated by `\|` |
| `Scholarr_DeletedDateAdded` | When the replaced files were added, separated by `\|` |

## Rename

A researcher's files were renamed.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_Path` | The researcher's folder |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |

## ResearcherAdded

A researcher was added.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_Path` | The researcher's folder |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |

## ResearcherDelete

A researcher was deleted.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_Path` | The researcher's folder |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |
| `Scholarr_Researcher_DeletedFiles` | True if the researcher's files were deleted too |

## WorkDelete

A work was deleted.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_Path` | The researcher's folder |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |
| `Scholarr_Work_Id` | The work's Scholarr ID |
| `Scholarr_Work_Title` | The work's title |
| `Scholarr_Work_OpenAlexId` | The work's OpenAlex ID (W…) |
| `Scholarr_Work_DeletedFiles` | True if the work's files were deleted too |

## WorkFileDelete

A work's file was deleted.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Delete_Reason` | Why the file was deleted |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |
| `Scholarr_Work_Id` | The work's Scholarr ID |
| `Scholarr_Work_Title` | The work's title |
| `Scholarr_Work_OpenAlexId` | The work's OpenAlex ID (W…) |
| `Scholarr_WorkFile_Id` | The file's Scholarr ID |
| `Scholarr_WorkFile_Path` | The file's path |
| `Scholarr_WorkFile_Quality` | The file's quality |
| `Scholarr_WorkFile_QualityVersion` | The file's quality revision |
| `Scholarr_WorkFile_ReleaseGroup` | The file's release group |
| `Scholarr_WorkFile_SceneName` | The file's original release name |
| `Scholarr_WorkFile_Version_Id` | The file's version's Scholarr ID |
| `Scholarr_WorkFile_Version_Name` | The file's version's title |
| `Scholarr_WorkFile_Version_OpenAlexId` | The file's version's OpenAlex ID |

## WorkRetag

A work's file tags were updated.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Researcher_Id` | The researcher's Scholarr ID |
| `Scholarr_Researcher_Name` | The researcher's name |
| `Scholarr_Researcher_Path` | The researcher's folder |
| `Scholarr_Researcher_OpenAlexId` | The researcher's OpenAlex ID (A…) |
| `Scholarr_Work_Id` | The work's Scholarr ID |
| `Scholarr_Work_Title` | The work's title |
| `Scholarr_Work_OpenAlexId` | The work's OpenAlex ID (W…) |
| `Scholarr_Work_ReleaseDate` | The work's publication date |
| `Scholarr_WorkFile_Id` | The file's Scholarr ID |
| `Scholarr_WorkFile_Path` | The file's path |
| `Scholarr_WorkFile_Quality` | The file's quality |
| `Scholarr_WorkFile_QualityVersion` | The file's quality revision |
| `Scholarr_WorkFile_ReleaseGroup` | The file's release group |
| `Scholarr_WorkFile_SceneName` | The file's original release name |
| `Scholarr_Tags_Diff` | The changed tags, as JSON |
| `Scholarr_Tags_Scrubbed` | True if existing tags were removed |

## HealthIssue

A health check failed.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Health_Issue_Level` | Ok, Notice, Warning or Error |
| `Scholarr_Health_Issue_Message` | The message shown in System → Status |
| `Scholarr_Health_Issue_Type` | The health check that raised it |
| `Scholarr_Health_Issue_Wiki` | A help link, if any |

## ApplicationUpdate

Scholarr was updated.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
| `Scholarr_Update_Message` | The update message |
| `Scholarr_Update_NewVersion` | The new version |
| `Scholarr_Update_PreviousVersion` | The version before the update |

## Test

The Test button in Settings → Connect was pressed. Only Scholarr_EventType is set.

| Variable | Value |
| --- | --- |
| `Scholarr_EventType` | The event: see the section heading |
