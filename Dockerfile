# Scholarr container image. Build the app first with scripts/stage-image.sh;
# this file only packages the staged files for each architecture.
FROM debian:bookworm-slim

ARG TARGETARCH

RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates libicu72 libsqlite3-0 tzdata \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --system --uid 1000 --user-group --home-dir /config --shell /usr/sbin/nologin scholarr \
    && mkdir /config \
    && chown scholarr:scholarr /config

COPY _image/${TARGETARCH}/ /app/

USER scholarr
VOLUME /config
EXPOSE 7979

ENTRYPOINT ["/app/Scholarr", "-nobrowser", "-data=/config"]
