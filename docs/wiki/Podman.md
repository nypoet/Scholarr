# Podman

This runs Scholarr as an ordinary user, starts it at boot and restarts it if it stops.
Tested with Podman 4.3 on Debian 12.

## Install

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

Logs: `journalctl --user -u container-scholarr.service`, and Scholarr's own logs in
`~/scholarr/config/logs/`.

If `systemctl --user` or `journalctl --user` says there is no user session (for example over a
plain `su`), run `export XDG_RUNTIME_DIR=/run/user/$(id -u)` first.

## In an unprivileged LXC container (Proxmox and similar)

Two things commonly fail there:

1. **`newuidmap: write to uid_map failed: Operation not permitted`.** An unprivileged container
   usually maps only UIDs 0-65535, but Debian gives each user a subordinate range starting at
   100000, outside that map. Give your user a range inside it that no other account uses, in both
   `/etc/subuid` and `/etc/subgid`, for example `youruser:20000:20000`. Then run
   `podman system migrate`.
2. **`slirp4netns failed: open("/dev/net/tun"): No such file or directory`.** Rootless networking
   needs `/dev/net/tun`, which the container may not have. Either pass the device through to the
   container in its LXC configuration, or use host networking and set the port and address
   with environment variables (see [Environment variables](Environment-variables.md)):

   ```sh
   podman create --name scholarr \
     --userns=keep-id \
     --network=host \
     -e Scholarr__Server__Port=7979 \
     -e Scholarr__Server__BindAddress=192.0.2.10 \
     -v ~/scholarr/config:/config:Z \
     -v ~/scholarr/papers:/papers:Z \
     ghcr.io/nypoet/scholarr:main
   ```

   With host networking, `-p` does nothing; Scholarr listens directly on the host, so pick a port
   that is free there.
