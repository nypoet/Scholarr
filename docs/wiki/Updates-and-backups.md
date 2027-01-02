# Updates and backups

## Update

**System → Updates** lists Scholarr's releases. A newer one than yours also shows under **System → Status**.
A test build is told about releases too, but not about newer test builds.

Test builds can break. When an update changes the database, Scholarr first saves a copy of it in
`/config/Backups/update`. If it can't, because the disk is full for example, it stops, says so in the
log and changes nothing.

**Docker:** run `docker pull ghcr.io/nypoet/scholarr:main`, then recreate the container. With
Compose, run `docker compose pull` and `docker compose up -d`.

**Podman**, set up as on the [Podman](Podman.md) page:

```sh
podman pull ghcr.io/nypoet/scholarr:main
systemctl --user restart container-scholarr.service
podman image prune -f
```

## Go back to an earlier build

An older Scholarr may not be able to read a database that a newer one changed, so put the copy from
before the update back too. Anything you changed since then is lost.

1. Stop Scholarr.
2. Take `scholarr.db` out of the newest file in `/config/Backups/update` that is from before the
   update, and put it in `/config` under the name `scholarr.restore`.
3. Start the earlier build by its `sha-<commit>` [tag](Install.md#image-tags). It replaces the
   database with the copy.

## Back up

Scholarr writes scheduled backups to `/config/Backups`, named
`scholarr_backup_v<version>_<date>.zip`. Each holds `config.xml` and `scholarr.db`. Copy that
folder off the host, or back up the whole `/config` folder while the container is stopped.
To restore, use **System → Backup** in the web interface.

It works the same way with [PostgreSQL](PostgreSQL.md#back-up-and-restore). A backup can also
[move your library](PostgreSQL.md#move-your-library) between the file and PostgreSQL.
