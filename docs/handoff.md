# Handoff

For whoever builds vapor next, person or agent. It needs nothing but this repository, and from step 1 also access to the catalog repository.

## What vapor is

One small program that installs what Vaporsoft offers: apps, themes, web apps and libraries. A **catalog**, a repository of JSON files, says what exists and where each file is. vapor reads it, downloads, checks, and puts things in the person's own folder without administrator rights.

## Where everything is

| What | Where |
| --- | --- |
| The code and the design | This repository, `corderro-artz/vapor`, public |
| The design | [design.md](design.md). Read "The plan", "Code structure" and the part for your step |
| What was decided since | [decisions.md](decisions.md) |
| The catalog standard | [catalog/SPEC.md](catalog/SPEC.md), a copy. The schemas beside it hold the exact lengths and patterns |
| The catalog itself, with its checks | `vaporsoft-dev/vapor-catalog`. Private for now, so you need the owner's GitHub access. Its first pull request holds everything until it is merged |
| The website | `corderro-artz/corderro-artz.github.io`, which serves vaporsoft.dev |
| How to work here | [CONTRIBUTING.md](../CONTRIBUTING.md): building, testing, code, branches, commits, versions, tags, pull requests |

## What is done

**Step 0, the empty shell.** Four projects and three test projects on .NET 11. `vapor --version` is one native file of about 3 MB. CI builds and tests it on Windows, Linux and macOS, checks the format, and proves that `Vapor.Core` can't read the disk. There is no feature yet.

## Settled, so don't reopen it

- The names: `vapor`, with `vaporsoft` as a second name for the same program.
- .NET 11, C# 15 and Native AOT. System.CommandLine 3, Spectre.Console and Polly.Core, and xUnit v3 for the tests.
- JSON for the catalog, and format 1 as the standard has it.
- The eleven commands, their options and their exit codes.
- Three projects that decide, do and talk, plus the Windows launcher.
- A new version goes beside the old one, and the record decides which counts.
- Libraries are only added. `remove` prints the line to paste.
- Themes go through `IThemeTarget`, with VS Code and Zed first. vapor doesn't switch a program to the theme.
- The browser installs web apps and always asks the person.
- Windows files are unsigned at first.
- The catalog in the organization, the code in the personal account.

If something in the design turns out not to work, stop, say what you found, and suggest the smallest change. Don't build around it quietly.

## The steps

Each step is a branch and a pull request, or a few. A step is finished when what the table says works, its tests are in the solution, CI is green on the three systems, the version and `CHANGELOG.md` are raised, and this page says so.

| Step | Version | Finished means |
| --- | --- | --- |
| **0. The empty shell** | `0.0.0-alpha` | Done |
| **1. Read the catalog** | `0.1.0-alpha` | `vapor`, `vapor search` and `vapor info` show the six products, also with `--json` and `--offline`. Every file in `tests/contract` is accepted or refused as it should be. The version rules give what the table in the standard says |
| **2. Install an app** | `0.2.0-alpha` | `vapor install nfty` works on Windows and Linux and `crispr` on Windows, from the real releases. `vapor list` shows them. Every hostile archive is refused. Tried on a real Windows PC, with its antivirus on |
| **3. Change and undo** | `0.3.0-alpha` | `upgrade`, `rollback` and `remove` keep nfty's settings. Stopped after any step, the next run ends in the old or the new version. Taskbar pins tried on a real Windows PC |
| **4. vapor installs itself** | `0.4.0-alpha` | The one-line install works on a clean Windows, Linux and macOS. `vapor upgrade` and `rollback` work on vapor itself. The release workflow builds all six files. Releasing is the owner's word |
| **5. Themes** | next MINOR | The shared test passes for each program. Tried in a real VS Code and a real Zed |
| **6. Libraries** | next MINOR | `vapor add akira` and `vapor add design-system` work in a .NET and an npm project |
| **7. Web apps** | next MINOR | `vapor install kata` tried in Edge and Chrome on Windows, and in Chrome and Safari on a Mac |
| **8. Other catalogs** | next MINOR | `source add`, `list` and `remove` work, and a clash asks for `source/name` |

Steps 5 to 8 can change places. Ask the owner which comes first.

### Step 1, in order

1. **In the catalog repository,** on a branch of its own: add `tests/contract/`, with one small catalog that is good and one folder for each way a file can be wrong. A list beside them says which file is refused and why. Make the catalog's own tests use it. That is a pull request there.
2. **Here:** copy `tests/contract/` to the same place, with the commit it came from.
3. **`Core/Versions`:** `SemVersion` with its order, and the choice of version from "Which version people get". The numbers can be longer than a `long`, and `default(SemVersion)` must not pass for a version.
4. **`Core/Catalog`:** JSON types that mirror the files, read with a source generator in strict mode, then turned into the checked types. Read `format` first, on its own. Follow the schemas, but .NET reads their patterns differently: `$` also matches before a last line end, so use `\z`.
5. **`Core/Safety`:** the text rules for anything that is printed.
6. **`Machine/Sources`:** fetch the archive, keep it with its `ETag`, read it within the limits, and read `VAPOR_CATALOG`.
7. **`Cli`:** `vapor`, `search`, `info`, the look from "How it looks", `--json`, `--offline`. Add Spectre.Console here, and a `Vapor.Cli.Tests` project for the screens. `ShellTests` expects the text of the empty shell, so change it to run against the good catalog of `tests/contract`.
8. Delete `LanguageTests.cs` once the real types use `closed` and unions, and bring the README up to date.

Small choices for step 1, already made:

- **Order:** products by kind as in "How it looks", then by id.
- **Not known yet:** what is installed, which theme programs are here and what a browser has. Leave these out, and `installed` is `null`, until the step that brings them.
- **The last line of the first screen** names only commands that exist.
- **A file that is left out** is named on standard error with the reason, and the code stays 0. A `catalog.json` that can't be used is code 1.
- **`--offline` without a saved catalog** is code 6.
- **`info`** shows the five newest versions. It answers with 0 for a product with nothing for this system, and for a pulled version, with the reason.
- **The saved catalog** is one file for each address, written beside and renamed, without the lock. Its age counts from the last time it was checked.
- **A theme program that vapor doesn't know** is skipped, though the schema refuses it. The list in `tests/contract` needs an answer for each reader.
- **What is inside a `.vsix` or a Zed file** is checked in step 5.
- **Error codes** such as `hash-mismatch` stay for good once released. Keep them in one list in `Core/Problem.cs` and show the new ones in the pull request.
- **Polly.Core** can wait for step 2. A catalog is asked for once, and the saved copy is there if that fails.

Start from main once the pull request of step 0 is merged, or from its branch before that.

Until the catalog is public, set `VAPOR_CATALOG` to a folder with a copy of it. The nightly test against the real catalog has to wait for that too.

## Not tried yet

CI runs on GitHub's machines. Nobody has seen vapor on a real desktop.

- **Windows:** the launcher and Ctrl+C, junctions, the PATH message, shortcuts and taskbar pins, SmartScreen, antivirus.
- **macOS:** anything but the empty shell.
- **VS Code:** its extension commands were tried on Linux in a server build. The desktop program on any system was not.
- **Zed:** nothing. What the design says comes from its documentation and source.
- **Kata in a real browser,** on any system.
- **Arm and Intel Mac files:** CI builds only `win-x64`, `linux-x64` and `osx-arm64` until the release workflow exists.

## Open

- **When does the catalog become public?** vapor can't read it for anyone else before that. The owner decides.
- **Are the repository rules on?** `.github/rulesets/` holds them. CONTRIBUTING.md has the two lines for the owner to run.
- **Zed needs a file.** Version 1.0.0 of the themes only has one for VS Code. "What a theme release needs" in the design says what to add.
