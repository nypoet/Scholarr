# Updates and backups

## Update

Test builds can break. When an update changes the database, Scholarr first saves a copy of it in
`/config/Backups/update`. If it can't, because the disk is full for example, it stops, says so in the
log and changes nothing. With [PostgreSQL](PostgreSQL.md), Scholarr can't put that copy back yet, so
back up with PostgreSQL's own tool first.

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

With [PostgreSQL](PostgreSQL.md), the backup holds the same two files, but Scholarr can't restore the
library from it yet. [Back it up with PostgreSQL's own tool](PostgreSQL.md#back-up) as well.
