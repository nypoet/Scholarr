# PostgreSQL

> **Experimental.** PostgreSQL is much less used and tested than the normal database file. If you
> don't already run a PostgreSQL server, stay with the file.

Scholarr normally keeps your library in one file, `scholarr.db`, and needs no setup. It can use a
PostgreSQL server instead, which suits people who already run and back one up.

- **You can move.** A backup made with the file can be restored on PostgreSQL, and the other way round.
- **Backups work as they do with the file.** They hold your library, and Scholarr saves one before an
  update changes the database.
- It is tested with PostgreSQL 16.

## Set it up

1. On your PostgreSQL server, create a user and three empty databases that it owns. Scholarr
   doesn't create them.

   ```sql
   CREATE USER scholarr WITH PASSWORD 'choose-a-password';
   CREATE DATABASE "scholarr-main" OWNER scholarr;
   CREATE DATABASE "scholarr-log" OWNER scholarr;
   CREATE DATABASE "scholarr-cache" OWNER scholarr;
   ```

2. Give Scholarr's container these [environment variables](Environment-variables.md), then start it.

   | Variable | Default | Meaning |
   |---|---|---|
   | `Scholarr__Postgres__Host` | empty | The server's name or address. When it is empty, Scholarr uses the file |
   | `Scholarr__Postgres__Port` | `5432` | The server's port |
   | `Scholarr__Postgres__User` | empty | The user you created |
   | `Scholarr__Postgres__Password` | empty | That user's password |
   | `Scholarr__Postgres__MainDb` | `scholarr-main` | Database for your library and settings |
   | `Scholarr__Postgres__LogDb` | `scholarr-log` | Database for the log |
   | `Scholarr__Postgres__CacheDb` | `scholarr-cache` | Database for saved answers from other services |

3. Open **System → Status**. **Database** should say PostgreSQL.

`config.xml`, cover images and log files stay in `/config`, so keep that folder mounted.

## Move your library

This works from the file to PostgreSQL, and from PostgreSQL back to the file.

1. In **System → Backup**, choose **Backup Now** and download the backup.
2. Stop Scholarr. To move to PostgreSQL, [set it up](#set-it-up) as above. To move back to the file,
   remove the `Scholarr__Postgres__` variables. Then start Scholarr.
3. In **System → Backup**, choose **Restore Backup** and pick the file you downloaded.

Your settings, history and login come along. The log doesn't. Your old library stays where it was, so
you can go back to it by undoing step 2.

## Back up and restore

[Scholarr's own backups](Updates-and-backups.md#back-up) hold `config.xml`, and your library as
`scholarr.db`. Restore them in **System → Backup**.

- The library goes into the database Scholarr uses now, whatever it used when the backup was made.
- If a restore fails, your library stays as it was. The reason is in **System → Log Files**, and the
  backup is kept in `/config/scholarr.restore.failed`.
- A backup made by a newer Scholarr is refused. Update Scholarr first.
- To [go back to an earlier build](Updates-and-backups.md#go-back-to-an-earlier-build), give Scholarr a
  new, empty main database first. The old one was changed by the update.

You can also use PostgreSQL's own tool, `pg_dump`. Your library is in the main database; the other two
can be left out.

```sh
pg_dump -h <server> -U scholarr -Fc -f scholarr-main.dump scholarr-main
```

To restore, stop Scholarr and put the file back:

```sh
pg_restore -h <server> -U scholarr --clean --if-exists -d scholarr-main scholarr-main.dump
```
