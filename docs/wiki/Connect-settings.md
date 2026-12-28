# Connect settings

Send a message, or run a script, when something happens in Scholarr.

**Most people only need** one connection with **On Release Import** and **On Health Issue**. Press **+**
and choose a service, such as Email, Discord, Telegram, ntfy.sh, a [webhook](Webhooks.md) or a
[custom script](Custom-scripts.md). Each asks for its own address or key. Press **Test** before you
save.

## Every connection

| Setting | What it does |
|---|---|
| **Name** | The connection's name |
| **Notification Triggers** | The events below |
| **Tags** | Only for researchers with one of these [tags](Tag-settings.md) |

## Triggers

Not every service offers all of them.

| Trigger | When |
|---|---|
| **On Grab** | A download starts |
| **On Release Import** | A paper is added to your library |
| **On Upgrade** | A better version replaces a file |
| **On Download Failure** | A download fails |
| **On Import Failure** | A finished download can't be added |
| **On Rename** | Files are renamed |
| **On Researcher Added**, **On Researcher Delete** | A researcher is added or deleted. Their works get no messages of their own |
| **On Work Delete** | A work is deleted, also when a preprint is merged into its paper |
| **On Work File Delete** | A file is deleted |
| **On Work File Delete For Upgrade** | A file is deleted because a better one came |
| **On Health Issue** | Scholarr finds a problem with itself |
| **On Application Update** | Scholarr is updated |
