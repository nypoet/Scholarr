# Updates and backups

## Update

Back up first: test builds can break.

**Docker:** run `docker pull ghcr.io/nypoet/scholarr:main`, then recreate the container. With
Compose, run `docker compose pull` and `docker compose up -d`.

**Podman**, set up as on the [Podman](Podman.md) page:

```sh
podman pull ghcr.io/nypoet/scholarr:main
systemctl --user restart container-scholarr.service
podman image prune -f
```

To go back to an earlier build, use its `sha-<commit>` [tag](Install.md#image-tags). A newer
version may have changed the database, so restore the backup you made before updating.

## Back up

Scholarr writes scheduled backups to `/config/Backups`, named
`scholarr_backup_v<version>_<date>.zip`. Each holds `config.xml` and `scholarr.db`. Copy that
folder off the host, or back up the whole `/config` folder while the container is stopped.
To restore, use **System → Backup** in the web interface.

With [PostgreSQL](PostgreSQL.md), the backup holds only `config.xml`. Back up the databases yourself.
