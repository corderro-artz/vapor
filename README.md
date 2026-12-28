# vapor

A small program for Windows, Linux and macOS that installs what Vaporsoft offers, and anything else you choose to list: apps, themes, web apps and libraries.

Version `0.3.0-alpha` reads the [Vaporsoft catalog](https://github.com/vaporsoft-dev/vapor-catalog), installs apps from it, upgrades them, rolls them back and removes them.
Installing vapor itself comes next, and themes, web apps and libraries after that.

```sh
vapor
vapor search editor
vapor info nfty
vapor info vaporsoft/nfty@2.13.0 --json
vapor install nfty
vapor list
vapor upgrade
vapor rollback nfty
vapor remove nfty
vapor --offline
```

The first ordinary run fetches the catalog. Later runs check for changes and
can use the saved copy if the network fails. `--offline` uses a saved or local
catalog and exits with 6 if none is available. `--json` writes one object to
standard output. Warnings, skipped files and the age of a saved copy go to
standard error.

Set `VAPOR_CATALOG` to a folder containing `catalog.json` and `packages/`, or
to an HTTPS address for a `.tar.gz` archive. `VAPOR_HOME` changes where vapor
keeps everything: apps, commands, shortcuts, cache and logs. `NO_COLOR` turns off colour.

## Where to read

| Page | What it is |
| --- | --- |
| [docs/handoff.md](docs/handoff.md) | Start here to build the next step |
| [docs/design.md](docs/design.md) | The design: every command, how the code is built, and why |
| [docs/decisions.md](docs/decisions.md) | What was decided since |
| [docs/catalog/SPEC.md](docs/catalog/SPEC.md) | The files that say what vapor can install, copied from the [catalog](https://github.com/vaporsoft-dev/vapor-catalog) |
| [CONTRIBUTING.md](CONTRIBUTING.md) | How to build and test, and the rules for code, commits and versions |

## License

[MIT](LICENSE)
