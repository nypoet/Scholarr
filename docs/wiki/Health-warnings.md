# Health warnings

**System → Status** lists problems Scholarr has noticed. The book icon beside each one opens its entry
here. After a fix, a warning goes away at the next check, or right after you press **Test** where
there is a button for it.

- [Downloads](#downloads)
- [Files and folders](#files-and-folders)
- [Indexers and lists](#indexers-and-lists)
- [OpenAlex](#openalex)
- [System](#system)

## Downloads

### No download client is available

Scholarr has nothing to download with. In **Settings → Download Clients**, enable **Direct** for
open-access papers, or add a client with **+**.

### Unable to communicate with download client

The client doesn't answer. Check that it is running, and that its address, port and password in
**Settings → Download Clients** are right. In a container, `localhost` means the container itself:
use the client's name or address instead.

### Download clients are unavailable due to failures

The client failed several times, so Scholarr waits before trying again. Fix the cause, which is in
**System → Log Files**, then press **Test All Clients** in **Settings → Download Clients**.

### Download client removes completed downloads

The client deletes finished downloads, perhaps before Scholarr has imported them. Turn that off in the
client. Scholarr clears them itself when **Remove Completed** is on.

### Downloads in root folder

The client saves into your library folder, where Scholarr could mistake half-finished files for papers.
Give the client a folder of its own.

### Completed download handling is disabled

Finished downloads stay where they are. In **Settings → Download Clients**, press **Show Advanced**
and turn on **Enable** under **Completed Download Handling**.

## Files and folders

### Bad remote path mapping

The client runs on another machine and reports a folder that Scholarr can't find under that name. Add
a [remote path mapping](Download-client-settings.md#remote-path-mappings), or give both the same
path.

### Docker bad remote path mapping

The client reports a folder that doesn't exist inside Scholarr's container. Mount the download folder
in both containers under the same path, for example `/downloads`. If you can't, add a
[remote path mapping](Download-client-settings.md#remote-path-mappings).

### Bad download client settings

The client reports a folder that isn't a valid path on this system. Correct the download folder in the
client's own settings.

### Permissions error

Scholarr can see the download but may not open it. Let the user Scholarr runs as read and write that
folder. In the container, that is [user 1000](Install.md#what-the-image-expects).

### Remote path file removed

A file disappeared while Scholarr was importing it. Another program, or the client itself, probably
moved or deleted it. Search for the paper again.

### Remote path import failed

A finished download couldn't be imported, and the client didn't say where it is. Look for the reason in
**System → Log Files**, or import the file with **Wanted → Missing → Manual Import**.

### Missing root folder

A library folder can't be found. Check that the drive is connected, or that the folder is mounted in
the container. If you moved it, add the new place in **Settings → Media Management**.

### Import list missing root folder

An import list adds papers to a folder that no longer exists. Open the list in
**Settings → Import Lists** and choose another **Root Folder**.

### Researcher folder is read only

The drive that holds a researcher's folder can't be written to. Mount it for writing. If it was
writable before, the drive may have a fault.

### Cannot write recycle bin

Scholarr can't write to the **Recycling Bin** folder set in **Settings → Media Management**. Create it,
or let the user Scholarr runs as write there.

## Indexers and lists

### No indexers available with RSS sync enabled

Nothing is checked for new papers. In **Settings → Indexers**, turn on **Enable RSS** for at least one
indexer, such as **Open Access**.

### No indexers available with automatic search enabled

Searches by Scholarr find nothing. In **Settings → Indexers**, turn on **Enable Automatic Search** for
at least one indexer.

### No indexers available with interactive search enabled

Searches on a paper's **Search** tab find nothing. In **Settings → Indexers**, turn on **Enable
Interactive Search** for at least one indexer.

### Indexers are unavailable due to failures

An indexer failed several times, so Scholarr waits before trying again. It may just be down. If it
stays that way, press **Test All Indexers** in **Settings → Indexers** to see the error.

### Invalid indexer download client setting

An indexer sends its downloads to a client that was deleted or turned off. Open the indexer, press
**Show Advanced** and choose another **Download Client**.

### Jackett all endpoint used

An indexer uses Jackett's `all` address, which doesn't work well here. Add each of Jackett's indexers
on its own.

### Import lists are unavailable due to failures

A list failed several times, so Scholarr waits before trying again. Press **Test All Lists** in
**Settings → Import Lists** to see the error.

## OpenAlex

### OpenAlex requests are paused

Today's budget is used up. Until it resets, Scholarr can't search for researchers or find new papers;
your library keeps working. See
[OpenAlex's daily budget](Download-sources.md#openalexs-daily-budget).

### Cached PDFs are stopped

Most of today's budget is used, and Scholarr keeps the rest for finding papers. Papers with other open
copies are still downloaded. See
[OpenAlex's daily budget](Download-sources.md#openalexs-daily-budget).

## System

### Restoring a backup failed

Scholarr couldn't put a backup into [PostgreSQL](PostgreSQL.md#back-up-and-restore), so your library is
as it was before. The reason is in **System → Log Files**. The backup is kept as
`scholarr.restore.failed` in `/config`. The warning goes away when a later restore works, or when you
delete that file and restart Scholarr.

### Server clock is wrong

The server's clock is more than 10 minutes off. Scheduled tasks then run at the wrong time, new papers can
seem old or not out yet, and signing in can fail. Set the clock of the computer itself, not of the container:
on most Linux systems, `sudo timedatectl set-ntp true` keeps it right.

Scholarr compares it with the time in answers from OpenAlex, Crossref, arXiv and GitHub. It makes no extra
requests for this, so a clock that goes wrong can take a while to show up. **System → Tasks → Check Health**
clears the warning once the clock is right.

### Proxy failed resolve IP

The proxy's address can't be found. Check **Hostname** under **Proxy** in **Settings → General**.

### Invalid API key

Scholarr's own API key is too short to be safe. In **Settings → General**, press the reset button
beside **API Key**, then give the new key to the programs that use it.

### Notifications are unavailable due to failures

A connection failed several times, so Scholarr waits before trying again. Open it in
**Settings → Connect** and press **Test** to see the error.

### Data folder inside the program folder

Scholarr keeps its data in the folder it is installed in, where an update could delete it. Start it
with `-data=` and a folder elsewhere, after moving the data there.

### Branch is not a valid release branch

In **Settings → General**, press **Show Advanced** and set **Branch** to `develop`.

### New update is available

A new release of Scholarr is out. **System → Updates** says what is new, and
[Updates and backups](Updates-and-backups.md) how to update. To stop hearing about releases, turn off
**Check for New Releases** in **Settings → General**.

### Cannot install update

Scholarr may not write to its own program folder. Let the user it runs as write there, or turn off
**Automatic** under **Updates** in **Settings → General**. On a Mac, move Scholarr to the Applications
folder.

### Package maintainer message

A note from whoever made the package you installed. The message itself says what to do.
