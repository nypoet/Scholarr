# Running Scholarr from the container image

Scholarr has no releases yet. Every change to `main` publishes a development image for
`linux/amd64` and `linux/arm64`:

| Tag | What it is |
|---|---|
| `ghcr.io/nypoet/scholarr:main` | The newest build of `main` |
| `ghcr.io/nypoet/scholarr:sha-<commit>` | One specific commit, for pinning or going back |

The image is for testing. Expect breaking changes and keep backups of anything you care about.

## What the image expects

- **Port:** Scholarr listens on **7979** inside the container.
- **Data:** everything (`config.xml`, `scholarr.db`, logs, backups) lives in `/config`. Mount a
  folder or volume there, or your data is lost when the container is removed.
- **Papers:** mount the folder for your papers too, for example at `/papers`, and add it in
  **Settings → Media Management** as a root folder.
- **User:** the app runs as user and group `scholarr` with **UID 1000**. The folders you
  mount must be writable by UID 1000 inside the container (see the Podman section for rootless
  setups).
- **Outbound traffic:** none until you add a metadata provider, indexer or download client.

## Docker

```sh
mkdir -p /srv/scholarr/config /srv/scholarr/papers
sudo chown 1000:1000 /srv/scholarr/config /srv/scholarr/papers

docker run -d --name scholarr \
  --restart unless-stopped \
  -p 7979:7979 \
  -v /srv/scholarr/config:/config \
  -v /srv/scholarr/papers:/papers \
  ghcr.io/nypoet/scholarr:main
```

Or with Compose:

```yaml
services:
  scholarr:
    image: ghcr.io/nypoet/scholarr:main
    restart: unless-stopped
    ports:
      - "7979:7979"
    volumes:
      - /srv/scholarr/config:/config
      - /srv/scholarr/papers:/papers
```

Open `http://<host>:7979`. On the first visit Scholarr asks you to choose how to sign in.

To update: `docker pull ghcr.io/nypoet/scholarr:main`, then recreate the container
(`docker compose up -d` with Compose).

## Podman (rootless, as a systemd user service)

This runs Scholarr as an ordinary user, starts it at boot and restarts it if it stops.
Tested with Podman 4.3 on Debian 12.

```sh
mkdir -p ~/scholarr/config ~/scholarr/papers

# Create the container once, turn it into a systemd unit, then let systemd own it
podman create --name scholarr \
  --userns=keep-id \
  -p 7979:7979 \
  -v ~/scholarr/config:/config:Z \
  -v ~/scholarr/papers:/papers:Z \
  ghcr.io/nypoet/scholarr:main
mkdir -p ~/.config/systemd/user
(cd ~/.config/systemd/user && podman generate systemd --new --name --files --restart-policy=always scholarr)
podman rm scholarr

systemctl --user daemon-reload
systemctl --user enable --now container-scholarr.service

# Keep user services running after you log out, and start them at boot
sudo loginctl enable-linger "$USER"
```

- `--userns=keep-id` maps your own UID to the same UID inside the container. If your UID is 1000,
  the app's user is you, and `~/scholarr/config` stays owned by you.
- `--new` makes the unit create a fresh container from the image on every start, so restarting
  the service after a pull runs the new image.
- On Podman 4.4 and later you can use a Quadlet `.container` file instead of
  `podman generate systemd`.

To update:

```sh
podman pull ghcr.io/nypoet/scholarr:main
systemctl --user restart container-scholarr.service
podman image prune -f
```

Logs: `journalctl --user -u container-scholarr.service`, and Scholarr's own logs in
`~/scholarr/config/logs/`.

If `systemctl --user` or `journalctl --user` says there is no user session (for example over a
plain `su`), run `export XDG_RUNTIME_DIR=/run/user/$(id -u)` first.

### In an unprivileged LXC container (Proxmox and similar)

Two things commonly fail there:

1. **`newuidmap: write to uid_map failed: Operation not permitted`.** An unprivileged container
   usually maps only UIDs 0-65535, but Debian gives each user a subordinate range starting at
   100000, outside that map. Give your user a range inside it that no other account uses, in both
   `/etc/subuid` and `/etc/subgid`, for example `youruser:20000:20000`. Then run
   `podman system migrate`.
2. **`slirp4netns failed: open("/dev/net/tun"): No such file or directory`.** Rootless networking
   needs `/dev/net/tun`, which the container may not have. Either pass the device through to the
   container in its LXC configuration, or use host networking and set the port and address
   with environment variables (next section):

   ```sh
   podman create --name scholarr \
     --userns=keep-id \
     --network=host \
     -e Readarr__Server__Port=7979 \
     -e Readarr__Server__BindAddress=192.0.2.10 \
     -v ~/scholarr/config:/config:Z \
     -v ~/scholarr/papers:/papers:Z \
     ghcr.io/nypoet/scholarr:main
   ```

   With host networking, `-p` does nothing; Scholarr listens directly on the host, so pick a port
   that is free there.

## Settings through environment variables

Server settings can be given as environment variables. They override `config.xml`. The prefix is
still `Readarr__Server__`: it is an internal name that has not been renamed yet.

| Variable | Default | Meaning |
|---|---|---|
| `Readarr__Server__Port` | `7979` | Port to listen on |
| `Readarr__Server__BindAddress` | `*` | Address to listen on (`*` means all) |
| `Readarr__Server__UrlBase` | empty | Path prefix when served under a sub-path, such as `/scholarr` |
| `Readarr__Server__EnableSsl` | `false` | Serve HTTPS directly (normally left to the reverse proxy) |
| `Readarr__Server__SslPort` | `6868` | HTTPS port when `EnableSsl` is on |
| `Readarr__Server__SslCertPath` | | Path to the certificate (`.pfx`) inside the container |
| `Readarr__Server__SslCertPassword` | | Password for that certificate |

## Behind a reverse proxy with single sign-on

This example uses Caddy with authentik's forward-auth outpost. Replace the host names and
addresses with yours.

```caddyfile
scholarr.example.com {
    route {
        # authentik's outpost paths (sign-in redirects and callbacks)
        reverse_proxy /outpost.goauthentik.io/* http://authentik.internal:9000

        forward_auth http://authentik.internal:9000 {
            uri /outpost.goauthentik.io/auth/caddy
            copy_headers X-Authentik-Username X-Authentik-Groups X-Authentik-Email X-Authentik-Name X-Authentik-Uid
            trusted_proxies private_ranges
        }

        reverse_proxy 192.0.2.10:7979
    }
}
```

In authentik, create a Proxy provider in **Forward auth (single application)** mode with the
external host `https://scholarr.example.com`, an application that uses it, and add the provider to
the outpost.

Choosing Scholarr's own sign-in:

- **Forms (Login Page)** keeps Scholarr's password as a second check behind authentik. This is the
  safe default.
- **External** turns Scholarr's sign-in off and trusts the proxy. Use it only if nothing but the
  proxy can reach Scholarr's port: bind it to an address only the proxy can reach, or firewall it.
  Anyone who can reach the port directly gets in without a password.

Apps that talk to Scholarr's API (with the API key) cannot follow an authentik sign-in. If you
connect any, let them reach Scholarr directly on the internal address, or exempt `/api/*` from
forward auth in the proxy.

## Backups

Scholarr writes scheduled backups to `/config/Backups`, named
`scholarr_backup_v<version>_<date>.zip`. Each holds `config.xml` and `scholarr.db`. Copy that
folder off the host, or back up the whole `/config` folder while the container is stopped.
To restore, use **System → Backup** in the web interface.

## Locked out of the web interface

1. Stop Scholarr.
2. In Scholarr's data folder (`/config` in the container), open `config.xml` and change
   `<AuthenticationMethod>` to `External`.
3. Start Scholarr. The web interface no longer asks for a password, so do this only where nobody
   else can reach it.
4. In **Settings → General → Security**, choose **Forms (Login Page)**, set a new username and
   password, and save.

Outside a container, the data folder is `~/.config/Scholarr` on Linux and macOS and
`C:\ProgramData\Scholarr` on Windows.
