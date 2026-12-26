# Custom format settings

Give downloads a score by their name, size or group, to prefer some over others.

**Most people never need this page.** Open-access copies are chosen by version, and there are no
custom formats to begin with. They help when you use torrent or Usenet indexers.

## Use a custom format

1. Press **+** and give it a name.
2. Add one or more conditions, such as **Release Title** with a word to look for.
3. In a [quality profile](Profile-settings.md#quality-profiles), give the format a score. A negative
   score makes Scholarr avoid it.

## Settings

| Setting | What it does |
|---|---|
| **Name** | The format's name |
| **Include Custom Format when Renaming** | Adds the name to files whose format has `{Custom Formats}` |
| **Custom Format JSON** | In **Import**: paste a format somebody shared |

Each condition has:

| Setting | What it does |
|---|---|
| **Name** | A name for the condition |
| **Negate** | The condition counts when it does *not* match |
| **Required** | It must match. Otherwise one matching condition of each kind is enough |

The kinds of condition are **Release Title**, **Release Group**, **Size** and **Indexer Flag**. Title
and group use regular expressions, and ignore capitals.
