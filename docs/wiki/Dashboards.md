# Dashboards

Homepage and Homarr can show Scholarr next to your other programs. Neither has a Scholarr widget, but
Scholarr answers to Readarr's API, so you choose their **Readarr** one. They will say "Readarr" or
"Books" in places, and Homarr shows Readarr's logo.

Both ask for two things:

- **Address:** where the dashboard reaches Scholarr, such as `http://scholarr:7979`. Include the URL
  base if you set one.
- **API key:** from **[Settings → General](General-settings.md)**.

## Homepage

Add Scholarr to `services.yaml`:

```yaml
- Papers:
    - Scholarr:
        href: http://scholarr:7979
        widget:
          type: readarr
          url: http://scholarr:7979
          key: your-api-key
```

| Homepage shows | In Scholarr |
|---|---|
| **Wanted** | Monitored works without a file, as on the Wanted page |
| **Queued** | Downloads in the queue |
| **Books** | Works with a file |

To see new papers in Homepage's calendar, add this to the same file. The last two lines name the
group and the service above:

```yaml
- Calendar:
    - Papers calendar:
        widget:
          type: calendar
          view: monthly
          integrations:
            - type: readarr
              service_group: Papers
              service_name: Scholarr
```

The calendar shows monitored works on the day they were published.

## Homarr

1. Add an integration and choose **Readarr**. Homarr's first setup offers this too, under *Connect*.
2. Name it Scholarr, and fill in the address and API key.
3. Press **Test connection**, then save.
4. On your board, add a **Calendar** widget for new papers. A **Metric graph** can show how many works
   you have, under *Books*, and how many are monitored.

Press a paper in the calendar and then *Readarr* to open its researcher in Scholarr.

## It doesn't connect

- In a container, `localhost` is the dashboard itself. Use Scholarr's container name or your
  server's address.
- A `401` means the API key is wrong.
- Open the address in your browser. If Scholarr doesn't appear, see [Troubleshooting](Troubleshooting.md).

Tested with Homepage 2.11 and Homarr 2.17.
