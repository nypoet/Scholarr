# Environment variables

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
