# Environment variables

Server settings can be given as environment variables. They override `config.xml`.

| Variable | Default | Meaning |
|---|---|---|
| `Scholarr__Server__Port` | `7979` | Port to listen on |
| `Scholarr__Server__BindAddress` | `*` | Address to listen on (`*` means all) |
| `Scholarr__Server__UrlBase` | empty | Path prefix when served under a sub-path, such as `/scholarr` |
| `Scholarr__Server__EnableSsl` | `false` | Serve HTTPS directly (normally left to the reverse proxy) |
| `Scholarr__Server__SslPort` | `6868` | HTTPS port when `EnableSsl` is on |
| `Scholarr__Server__SslCertPath` | | Path to the certificate (`.pfx`) inside the container |
| `Scholarr__Server__SslCertPassword` | | Password for that certificate |

To keep the library in PostgreSQL instead of a file, see [PostgreSQL](PostgreSQL.md) for its variables.

## Updating from an older version

These names used to start with `Readarr__`, and the old names no longer work. If one is still set,
Scholarr doesn't start, and the log says which new name to use. Change `Readarr__` to `Scholarr__`
and leave the rest of the name as it is.
