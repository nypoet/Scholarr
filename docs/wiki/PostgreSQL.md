# PostgreSQL

> **Experimental.** PostgreSQL is much less used and tested than the normal database file. If you
> don't already run a PostgreSQL server, stay with the file.

Scholarr normally keeps your library in one file, `scholarr.db`, and needs no setup. It can use a
PostgreSQL server instead, which suits people who already run and back one up.

- **Start fresh.** Scholarr doesn't move an existing library into PostgreSQL, or back out of it.
- **Backups hold your library**, as they do with the file, and Scholarr saves one before an update
  changes the database. It can't put such a backup back into PostgreSQL yet, so back up with
  PostgreSQL's own tool too, as shown below.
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

## Back up

Use PostgreSQL's own tool, `pg_dump`. Your library is in the main database; the other two can be
left out.

```sh
pg_dump -h <server> -U scholarr -Fc -f scholarr-main.dump scholarr-main
```

To restore, stop Scholarr and put the file back:

```sh
pg_restore -h <server> -U scholarr --clean --if-exists -d scholarr-main scholarr-main.dump
```

Keep [Scholarr's own backup](Updates-and-backups.md#back-up) too. It holds `config.xml`, and your
library as `scholarr.db`, the file that Scholarr uses without PostgreSQL. The log and the cache aren't
in it.
