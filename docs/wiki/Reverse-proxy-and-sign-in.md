# Reverse proxy and sign in

## Single sign-on with Caddy and authentik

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

## Choosing how Scholarr signs you in

In **Settings → General → Security**, under **Authentication**:

- **Forms (Login Page)** keeps Scholarr's password as a second check behind authentik. This is the
  safe default.
- **External** turns Scholarr's sign-in off and trusts the proxy. Use it only if nothing but the
  proxy can reach Scholarr's port: bind it to an address only the proxy can reach, or firewall it.
  Anyone who can reach the port directly gets in without a password. The app doesn't offer this
  choice: stop Scholarr, set `<AuthenticationMethod>External</AuthenticationMethod>` in `config.xml`,
  and start it again.

## Apps that use the API

Apps that talk to Scholarr's API (with the API key) cannot follow an authentik sign-in. If you
connect any, let them reach Scholarr directly on the internal address, or exempt `/api/*` from
forward auth in the proxy.

## Locked out

1. Stop Scholarr.
2. In Scholarr's data folder (`/config` in the container), open `config.xml` and change
   `<AuthenticationMethod>` to `External`.
3. Start Scholarr. The web interface no longer asks for a password, so do this only where nobody
   else can reach it.
4. In **Settings → General → Security**, choose **Forms (Login Page)**, set a new username and
   password, and save.

Outside a container, the data folder is `~/.config/Scholarr` on Linux and macOS and
`C:\ProgramData\Scholarr` on Windows.
