[![Vaporsoft](https://raw.githubusercontent.com/corderro-artz/corderro-artz.github.io/main/public/brand/vaporsoft/vaporsoft-logo.svg)](https://www.vaporsoft.dev)

# vapor

**Get the apps you want with one short command.**

Tell vapor what you want and it takes care of the rest: it downloads the app, checks it, and puts it where you can use it. Later it can upgrade it, take you back a version, or remove it. It works on Windows, Linux and macOS, with the [Vaporsoft catalog](https://github.com/vaporsoft-dev/vapor-catalog) or one of your own.

[![CI](https://github.com/corderro-artz/vapor/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/corderro-artz/vapor/actions/workflows/ci.yml)
[![License](https://img.shields.io/github/license/corderro-artz/vapor)](LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-512bd4)](https://dotnet.microsoft.com/download/dotnet/11.0)
[![Platform](https://img.shields.io/badge/platform-windows%20%7C%20linux%20%7C%20macOS-lightgrey)](#get-vapor)

> **It's early days.** This is `0.4.0-alpha`. It installs apps only, and themes, web apps and libraries are still to come.

## Get vapor

Install [vapor 0.4.0-alpha](https://github.com/corderro-artz/vapor/releases/tag/v0.4.0-alpha) with one command, or [build it yourself](#build-it-yourself).

**Windows** (PowerShell)

```powershell
irm https://github.com/corderro-artz/vapor/releases/download/v0.4.0-alpha/install.ps1 | iex
```

**Linux and macOS**

```sh
curl -fsSL https://github.com/corderro-artz/vapor/releases/download/v0.4.0-alpha/install.sh | sh
```

The script downloads vapor, checks it and runs `vapor setup`, which puts the `vapor` command on your `PATH`. Open a new terminal and you're ready. These commands install the version shown above. For another version, use the install scripts attached to that [GitHub release](https://github.com/corderro-artz/vapor/releases).

### Build it yourself

It takes a few minutes. **You'll need** the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and a C compiler: "Desktop development with C++" from Visual Studio on Windows, `clang` and `zlib1g-dev` on Linux, or the Xcode command line tools on macOS.

**Windows** (PowerShell)

```powershell
git clone https://github.com/corderro-artz/vapor
cd vapor
dotnet publish src/Vapor.Cli -c Release -r win-x64 -o artifacts/native
dotnet publish src/Vapor.Launcher -c Release -r win-x64 -o artifacts/native
.\artifacts\native\vapor.exe setup
```

**Linux**

```sh
git clone https://github.com/corderro-artz/vapor
cd vapor
dotnet publish src/Vapor.Cli -c Release -r linux-x64 -o artifacts/native
./artifacts/native/vapor setup
```

On macOS, follow the Linux steps with `-r osx-arm64` (Apple silicon) or `-r osx-x64` (Intel). `setup` puts vapor in place, so you can delete the folder you cloned afterwards.

## Everyday commands

| To | Type |
| --- | --- |
| See what's on offer | `vapor` |
| Search | `vapor search editor` |
| Read about an app | `vapor info nfty` |
| Install it | `vapor install nfty` |
| Get a particular version | `vapor install nfty@2.13.0` |
| Upgrade everything | `vapor upgrade` |
| Go back a version | `vapor rollback nfty` |
| Remove it, keeping your settings | `vapor remove nfty` |
| Remove it, settings and all | `vapor remove nfty --purge` |
| See what you have | `vapor list` |
| Repair vapor's commands, shortcuts and `PATH` | `vapor setup` |
| Upgrade vapor itself | `vapor upgrade vapor` |
| Remove vapor, once your apps are off | `vapor remove vapor` |

Not sure what a command will do? Add `--dry-run` to `install`, `upgrade` or `remove` to look first. `--offline` sticks to what's already on your computer, `--json` is for scripts, and `vapor <command> --help` shows the rest.

## You're in safe hands

- **Downloads are checked.** A file has to match the size and SHA-256 in the catalog.
- **Nothing is left half done.** If a run is stopped, the next one leaves you on the old version or the new one.
- **You can always step back.** A rollback doesn't download anything.
- **Your settings stay put** when you upgrade or remove an app.
- **Your commands stay yours.** vapor asks before it takes a name another program already uses.

## Where things go

| | Apps and settings | Commands |
| --- | --- | --- |
| Windows | `%LOCALAPPDATA%\vapor` | `%LOCALAPPDATA%\vapor\bin` |
| Linux | `~/.local/share/vapor` | `~/.local/bin` |
| macOS | `~/Library/Application Support/vapor` | `~/.local/bin` |

`vapor setup` adds the command folder to your `PATH`. Use `--no-path` to leave it as it is. None of this needs administrator rights.

You can also set these:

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

Found a problem or have an idea? [Open an issue](https://github.com/corderro-artz/vapor/issues). To send a change, start with [CONTRIBUTING.md](CONTRIBUTING.md).

---

Copyright © 2026 [Corderro Artz](https://github.com/corderro-artz) / [Vaporsoft](https://www.vaporsoft.dev). [MIT License](LICENSE).
