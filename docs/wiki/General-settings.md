# General settings

How Scholarr runs, who may sign in, and where backups go.

**Most people only need** the sign-in settings. Changes under **Host** need a restart. In a container,
many can also be set with [environment variables](Environment-variables.md).
Settings marked † only show after you press **Show Advanced** at the top of the page.

## Host

| Setting | Default | What it does |
|---|---|---|
| **Bind Address** † | `*` | The address to listen on. `*` means all |
| **Port Number** | 7979 | The port to listen on |
| **URL Base** | Empty | For a [reverse proxy](Reverse-proxy-and-sign-in.md) that serves Scholarr under a path, such as `/scholarr` |
| **Instance Name** † | Scholarr | The name in the browser tab |
| **Enable SSL** † | Off | Serves https itself. Normally the reverse proxy does this |
| **SSL Port** † | 6868 | The https port |
| **SSL Cert Path**, **SSL Cert Password** † | Empty | The certificate, as a `.pfx` file |
| **Open browser on start** | On | Windows only |

## Security

| Setting | Default | What it does |
|---|---|---|
| **Authentication** | You choose at the first visit | *Forms* shows a sign-in page, *Basic* the browser's own box. See [sign-in](Reverse-proxy-and-sign-in.md#choosing-how-scholarr-signs-you-in) |
| **Authentication Required** | Enabled | *Disabled for Local Addresses* lets anyone on your own network in without a password |
| **Username**, **Password**, **Password Confirmation** | | What you sign in with |
| **API Key** | Random | Lets other programs, such as [Prowlarr](Prowlarr.md), use Scholarr. Keep it secret |
| **Certificate Validation** | Enabled | Whether https addresses must have a valid certificate |
| **Allowed Private Ranges** † | Empty | Lets links from paper details reach your own network. Read [how links are checked](../egress.md) first |

## Proxy

For sending Scholarr's own traffic through a proxy. This is not the reverse proxy in front of it.

| Setting | Default | What it does |
|---|---|---|
| **Use Proxy** | Off | Turns it on and shows the rest |
| **Proxy Type** | HTTP(S) | Or Socks4 or Socks5 |
| **Hostname**, **Port** | Port 8080 | The proxy's address |
| **Username**, **Password** | Empty | Only if the proxy asks for them |
| **Ignored Addresses** | Empty | Addresses to reach directly, with commas between them. `*.` stands for any subdomain |
| **Bypass Proxy for Local Addresses** | On | Reaches your own network directly |

## Logging

| Setting | Default | What it does |
|---|---|---|
| **Log Level** | Debug | How much is written to the log files. Use *Trace* only while looking for a problem |

## Updates

Scholarr tells you about a new release, but never installs it.
[Updates and backups](Updates-and-backups.md) explains how to update.

| Setting | Default | What it does |
|---|---|---|
| **Check for New Releases** | On | Asks GitHub once a day. GitHub sees your server's internet address and which version of Scholarr it runs, nothing else |
| **Branch** † | `develop` | Which kind of release to follow |
| **Automatic** † | Off | Installs updates by itself |
| **Mechanism** † | Built-in | Uses Scholarr's updater or your own script |
| **Script Path** † | Empty | That script |

The ones marked † do nothing at present.

## Backups

| Setting | Default | What it does |
|---|---|---|
| **Folder** † | `Backups` | Where backups go, inside Scholarr's data folder unless you give a full path |
| **Interval** † | 7 days | Time between backups |
| **Retention** † | 28 days | Older backups are deleted |
