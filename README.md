[![Vaporsoft](https://raw.githubusercontent.com/corderro-artz/corderro-artz.github.io/main/public/brand/vaporsoft/vaporsoft-logo.svg)](https://www.vaporsoft.dev)

# vapor

**One small program that installs what you choose.**

vapor installs, upgrades, rolls back and removes apps on Windows, Linux and macOS. It reads them from the [Vaporsoft catalog](https://github.com/vaporsoft-dev/vapor-catalog), or from a catalog of your own.

[![CI](https://github.com/corderro-artz/vapor/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/corderro-artz/vapor/actions/workflows/ci.yml)
[![License](https://img.shields.io/github/license/corderro-artz/vapor)](LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-512bd4)](https://dotnet.microsoft.com/download/dotnet/11.0)
[![Platform](https://img.shields.io/badge/platform-windows%20%7C%20linux%20%7C%20macOS-lightgrey)](#quick-start)

> **Early version.** `0.3.0-alpha` has no released downloads yet, so you build it from source. It installs apps only. Themes, web apps and libraries are not there yet.

## Quick start

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and a C compiler: the "Desktop development with C++" part of Visual Studio on Windows, `clang` and `zlib1g-dev` on Linux, or the Xcode command line tools on macOS.

**Windows**

```powershell
dotnet publish src/Vapor.Cli -c Release -r win-x64 -o artifacts/native
dotnet publish src/Vapor.Launcher -c Release -r win-x64 -o artifacts/native
.\artifacts\native\vapor.exe install nfty
```

**Linux**

```sh
dotnet publish src/Vapor.Cli -c Release -r linux-x64 -o artifacts/native
./artifacts/native/vapor install nfty
```

On macOS, use `-r osx-arm64` or `-r osx-x64`.

## Commands

| Command | What it does |
| --- | --- |
| `vapor` | Show what the catalog offers |
| `vapor search editor` | Find a product |
| `vapor info nfty` | Show details and the newest versions |
| `vapor install nfty` | Install the newest version |
| `vapor install nfty@2.13.0` | Install or change to one version |
| `vapor upgrade` | Upgrade everything, or only what you name |
| `vapor rollback nfty` | Go back to the version you had before |
| `vapor remove nfty` | Remove it and keep your settings |
| `vapor remove nfty --purge` | Remove it and your settings |
| `vapor list` | Show what is installed, and what has news |

`--dry-run` shows what `install`, `upgrade` and `remove` would do. `--offline` uses only what is on your computer. `--json` writes one object for scripts. `vapor <command> --help` lists the rest.

## What you get

- **Checked downloads.** Every file has to match the size and SHA-256 in the catalog.
- **No half installs.** If a run is stopped, the next one leaves you on the old version or the new one.
- **A way back.** A rollback needs no download.
- **Your settings stay.** Upgrades and removals keep the folders a product names for them.
- **Your commands stay yours.** vapor asks before it shadows a command that another program has.

## Where things go

| | Apps and settings | Commands |
| --- | --- | --- |
| Windows | `%LOCALAPPDATA%\vapor` | `%LOCALAPPDATA%\vapor\bin` |
| Linux | `~/.local/share/vapor` | `~/.local/bin` |
| macOS | `~/Library/Application Support/vapor` | `~/.local/bin` |

vapor does not add the command folder to your `PATH` yet.

| Variable | What it changes |
| --- | --- |
| `VAPOR_HOME` | One folder for everything vapor keeps |
| `VAPOR_CATALOG` | Another catalog: a folder, or the HTTPS address of a `.tar.gz` archive |
| `NO_COLOR` | Turns off colour |

## Documentation

| | |
| --- | --- |
| [Design](docs/design.md) | Every command, how the code is built, and why |
| [Catalog format](https://github.com/vaporsoft-dev/vapor-catalog/blob/main/SPEC.md) | How to describe a product |
| [Changelog](CHANGELOG.md) | What changed in each version |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for how to build, test and submit a change, and [issues](https://github.com/corderro-artz/vapor/issues) to report a problem.

---

Copyright © 2026 [Corderro Artz](https://github.com/corderro-artz) / [Vaporsoft](https://www.vaporsoft.dev). [MIT License](LICENSE).
