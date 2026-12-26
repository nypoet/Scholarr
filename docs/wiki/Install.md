# Install

The quickest way to run Scholarr is its container image, for `linux/amd64` and `linux/arm64`. This
page uses Docker. For Podman, see [Podman](Podman.md). To build Scholarr yourself, see the
[contributing guide](../../CONTRIBUTING.md).

> There is no release yet. Test builds can break, so keep backups of anything you care about.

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

## First steps

1. Open Scholarr and choose how to sign in.
2. In **Settings → Metadata**, enter a free [OpenAlex](https://openalex.org) API key and a contact
   email.
3. In **Settings → Media Management**, add `/papers` as a root folder.
4. In **Library → Add New**, search for a researcher by name or ORCID.

## What the image expects

- **Port:** Scholarr listens on **7979** inside the container.
- **Data:** everything (`config.xml`, `scholarr.db`, logs, backups) lives in `/config`. Mount a
  folder or volume there, or your data is lost when the container is removed.
- **Papers:** mount the folder for your papers too, for example at `/papers`, and add it in
  **Settings → Media Management** as a root folder.
- **User:** the app runs as user and group `scholarr` with **UID 1000**. The folders you
  mount must be writable by UID 1000 inside the container ([Podman](Podman.md) has its own way).
- **Outbound traffic:** none until you add a metadata provider, indexer or download client.

## Image tags

Every change to `main` publishes a new image.

| Tag | What it is |
|---|---|
| `ghcr.io/nypoet/scholarr:main` | The newest build of `main` |
| `ghcr.io/nypoet/scholarr:sha-<commit>` | One specific commit, for pinning or going back |
