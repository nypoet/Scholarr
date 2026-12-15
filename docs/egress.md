# Downloading links from metadata safely

Scholarr fetches some links it did not get from you: PDF links that OpenAlex and arXiv list for a
work and, later, cover images. Anyone who can publish a record can put any link there, including
one that points into your network, such as `http://192.168.1.1/admin`, or at a cloud server's
internal metadata service, `http://169.254.169.254/`. Following such a link would let a stranger
make Scholarr reach places only Scholarr can reach. This is called server-side request forgery
(SSRF).

So every link from metadata goes through one safe downloader (`ISafeHttpClient`), with these rules:

- **Public addresses only.** Scholarr looks up the host itself, refuses every address that is not a
  public internet address, and connects only to an address it checked, so a DNS answer cannot
  change in between. Refused: private networks (10/8, 172.16/12, 192.168/16, fc00::/7), carrier-grade
  NAT (100.64/10), loopback (127/8, ::1), link-local and cloud metadata (169.254/16, fe80::/10, fd00:ec2::254, 100.100.100.200),
  0.0.0.0/8, multicast, broadcast, benchmarking and documentation ranges, other IPv6 special-purpose
  ranges, and IPv4 addresses written inside IPv6 ones (`::ffff:10.0.0.1`, NAT64, 6to4).
- **http and https only**, never a redirect from https down to http. The Direct download client has
  its own setting, *Allow downloads over plain http* (#76), off by default: off, it refuses plain
  http altogether (an http link is tried over https first); on, it also follows redirects from https
  to http. Over plain http someone on the network path could swap the file, so the setting is yours
  to weigh. Every other rule still applies, and the file must still be a real PDF to be imported.
- **At most 5 redirects**, and every new host is checked again.
- **Limits:** 200 MB per file by default; Direct downloads use Settings → Media Management →
  Maximum Document Size instead (#65). The size is checked against what the server reports and while
  downloading; 30 seconds to connect, 60 seconds without data, 15 minutes in all. A file is only
  written once the download completes.
- **Errors name the host, never the link**, because links can carry access tokens.

**Allowing a private range.** If you host something that metadata links to on your own network,
such as a repository at `10.154.x.x`, add its range in Settings → General → Security → Allowed
Private Ranges (shown with Show Advanced), separated by commas: `10.154.0.0/16`. Only ranges inside
10/8, 100.64/10, 172.16/12, 192.168/16 and fc00::/7 are accepted. Loopback, link-local and the cloud
metadata services (169.254.169.254, fd00:ec2::254, 100.100.100.200) can never be allowed. Allow only
what you need: a link in anyone's metadata could reach an allowed range.

**What uses the safe downloader:** cover image downloads, the cover proxy the UI uses, metadata
image files written next to your library, and the Direct download client, which fetches the
open-access PDFs the Open Access indexer offers (#64), PMC copies from NIH's PMC Cloud Service at
`pmc-oa-opendata.s3.amazonaws.com` (#75), MDPI copies from MDPI's file server at `mdpi-res.com`
(#77), Wiley papers from Wiley's text-and-data-mining API at `api.wiley.com` when you set a Wiley
token (#80; the token is sent only to that host, over https, and never after a redirect), the PDF
links publishers list on Crossref for text mining (#78) and, when a copy refuses Scholarr, OpenAlex's cached copy of the work (#69).

**What is not affected:** download clients (qBittorrent, Transmission, SABnzbd and others),
Prowlarr, indexers, notifications and anything else you configure. Those addresses come from
you, so they keep working on your LAN exactly as before.

**With a proxy** (Settings → General → Proxy), downloads go through it. The proxy looks the host up
again, so Scholarr checks the host before each request and each redirect instead of at
connection time. A DNS server that answers differently a second later could slip past that check.
If you run a proxy, mirror the rule there or in a firewall, as below.

**Firewall rule (recommended for every deployment).** The app enforces the rules above; a network
rule is a second layer. For a container, block new connections from Scholarr's container to the
private and link-local ranges, except the services it should reach (download clients, Prowlarr).
For example, with Docker and iptables (`-I` puts each rule first, so the ACCEPT rules, added
last, are checked first):

```
iptables -I DOCKER-USER -s <scholarr-ip> -d 10.0.0.0/8 -j DROP
iptables -I DOCKER-USER -s <scholarr-ip> -d 172.16.0.0/12 -j DROP
iptables -I DOCKER-USER -s <scholarr-ip> -d 192.168.0.0/16 -j DROP
iptables -I DOCKER-USER -s <scholarr-ip> -d 169.254.0.0/16 -j DROP
iptables -I DOCKER-USER -s <scholarr-ip> -d <download-client-ip> -j ACCEPT
iptables -I DOCKER-USER -s <scholarr-ip> -d <prowlarr-ip> -j ACCEPT
```
