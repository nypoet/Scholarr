# Contributing to Scholarr

Bug reports and ideas are welcome. Scholarr is in early development and is not taking code
contributions yet; this guide also explains how to build and test your own copy.

- **Report a bug** or **suggest a feature** with the
  [issue forms](https://github.com/nypoet/Scholarr/issues/new/choose).
- **Report a security problem** privately, as described in [SECURITY.md](SECURITY.md).

## Building

You need Linux, the .NET SDK 6.0 (the version in [global.json](global.json)), Node.js 20 and
Yarn 1.22.

```sh
./scripts/build.sh --backend -r linux-x64 -f net6.0
./scripts/build.sh --frontend
```

Build the backend first: it clears the output folder, including the built web interface. Without
`-r` and `-f` it builds for ten platforms, which takes a lot of disk space.

To run your build:

```sh
ln -s ../../UI _output/net6.0/linux-x64/UI
./_output/net6.0/linux-x64/Readarr -nobrowser -data=/tmp/scholarr-data
```

Then open `http://localhost:7979`. The program is still called `Readarr`;
[#109](https://github.com/nypoet/Scholarr/issues/109) will rename it.

## Checks

CI runs these on every push:

```sh
TEST_DIR=./_tests/net6.0/linux-x64 ./scripts/test.sh Linux Unit Test   # after a backend build
./scripts/build.sh --lint
yarn test
```

The backend tests write their results to `TestResult.xml`.

## Where things are

| Folder | What it holds |
|---|---|
| `src/` | The backend, in C#. Most of it is in `src/NzbDrone.Core` |
| `frontend/` | The web interface, in React |
| `docs/` | Design notes |
| `docs/wiki/` | The [wiki](https://github.com/nypoet/Scholarr/wiki)'s pages, copied there after each change to `main` |
| `scripts/` | Build, test and maintenance scripts |

The [design document](docs/design.md) explains how Scholarr works and what is planned.

## License

Scholarr is licensed under the GNU General Public License v3.0. Any contribution is accepted under
the same license.
