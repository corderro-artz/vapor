# Handoff

For whoever builds vapor next, person or agent. It needs nothing but this repository and the catalog repository, and both are public.

## What vapor is

One small program that installs what Vaporsoft offers: apps, themes, web apps and libraries. A **catalog**, a repository of JSON files, says what exists and where each file is. vapor reads it, downloads, checks, and puts things in the person's own folder without administrator rights.

## Where everything is

| What | Where |
| --- | --- |
| The code and the design | This repository, `vaporsoft-dev/vapor`, public |
| The design | [design.md](design.md). Read "The plan", "Code structure" and the part for your step |
| What was decided since | [decisions.md](decisions.md) |
| The catalog standard | [catalog/SPEC.md](catalog/SPEC.md), a copy. The schemas beside it hold the exact lengths and patterns |
| The catalog itself, with its checks | `vaporsoft-dev/vapor-catalog`, public |
| The website | `vaporsoft-dev/vaporsoft-dev.github.io`, which serves vaporsoft.dev |
| How to work here | [CONTRIBUTING.md](../CONTRIBUTING.md): building, testing, code, branches, commits, versions, tags, pull requests |

## What is done

**Step 4, vapor installs itself.** `vapor setup` puts vapor in its folder,
adds the command folder to `PATH` and repairs commands, shortcuts and links.
`upgrade`, `rollback` and `remove` work on vapor. The install scripts are in
[eng/install](../eng/install), and CI runs them on Windows and Linux against
the files it built. [release.yml](../.github/workflows/release.yml) builds the
six files and publishes them. It has not been run: that is the owner's word.

**Step 3, change and undo.** `vapor upgrade` puts a new version beside the
one in use, `vapor rollback` goes back without a download, `vapor install
nfty@<version>` changes to a named one, and `vapor remove` takes an app off.
nfty's settings stay through all of it. The tests stop every change after
every step. CI upgrades nfty from 2.12.0 to the catalog's newest, rolls it
back and removes it on Windows and Linux. The catalog names only the newest,
so the script gives a copy of it the file in
[.github/catalog](../.github/catalog). Apps only.

**Step 2, install an app.** `vapor install` downloads, checks and unpacks an
app, keeps a record of it and makes its commands and shortcuts. `vapor list`
shows what is there. Hostile archives are refused by the native file in the
end-to-end tests. `.github/scripts/install-real-products.sh` installs nfty on
Windows and Linux and crispr on Windows from their real releases, in CI and
every night.

**Step 1, read the catalog.** `vapor`, `search` and `info` browse the products
with text or JSON output. They read a local folder, fetch the public archive
or use a saved copy offline. The contract comes from
[vapor-catalog PR #3](https://github.com/vaporsoft-dev/vapor-catalog/pull/3).
The exact commit is in [SOURCE.txt](../tests/contract/SOURCE.txt). All 135
cases run in the solution. The nightly workflow checks the live catalog.

**Step 0, the empty shell.** The solution uses .NET 11 and Native AOT. CI
checks the format and proves that `Vapor.Core` can't read the disk.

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
- The catalog and the code in the organization.

If something in the design turns out not to work, stop, say what you found, and suggest the smallest change. Don't build around it quietly.

## Do this first: the protections

Every Vaporsoft repository has the same protections, and they come before any other work. Both repositories had all of them on when this was written, on December 28, 2026. So check first, and turn on only what is missing.

### What has to be on

**On `main`**

1. Nobody can force-push to main or delete it. That includes the owner.
2. Main changes only through a pull request whose CI passed. It needs 0 approvals. The repository's admin may skip this, for a small inline fix and nothing else. You work with the owner's sign-in, so GitHub would let you skip it too: don't.

**On tags**

3. A tag that starts with `v` can be created, but nobody can change or delete it. That includes the owner.
4. A tag whose name isn't a valid version can't be created. A valid one is `v<major>.<minor>.<patch>`, and may end in `-alpha`, `-beta` or `-rc`, with a number to repeat it: `v1.2.0-beta.2`. GitHub's patterns can't say "any number", so the file lists every form, up to `v99.999.999` with labels up to `.99`.
5. CI checks strict Semantic Versioning as well, because GitHub can't know which version the project has. A test checks the version in the project, and `version-tag.yml` checks that a tag is that version, on a commit of main. A release is only made from a tag that passed. The release workflow checks this before it does anything else, and stops if it is wrong.

**On releases**

6. A published release can't be changed, and its tag can't be moved or deleted, because releases are immutable. Nobody deletes a release either.

### Check them

```sh
gh api repos/vaporsoft-dev/vapor/rulesets --jq '.[] | [.name, .enforcement]'
gh api repos/vaporsoft-dev/vapor/rules/branches/main --jq '.[].type'
gh api repos/vaporsoft-dev/vapor/immutable-releases --jq .enabled
```

The first line has to show these four, all `active`:

| Name | Protection | File in `.github/rulesets/` |
| --- | --- | --- |
| `main: no force push or delete` | 1 | `main-history.json` |
| `main: pull request with CI` | 2 | `main-pull-request.json` |
| `Protect version tags` | 3 | `version-tags-kept.json` |
| `Version tags only` | 4 | `version-tags-only.json` |

The second has to show `deletion`, `non_fast_forward`, `pull_request` and `required_status_checks`, and the third `true`. They have been on since December 28, 2026, so this should only confirm them.

A rule can be on and still be an older one, so check the tag names too:

```sh
id=$(gh api repos/vaporsoft-dev/vapor/rulesets --jq '.[] | select(.name == "Version tags only") | .id')
gh api repos/vaporsoft-dev/vapor/rulesets/$id --jq '.conditions.ref_name.exclude | length, any(endswith("-beta.[2-9]"))'
```

This has to show 180 and `true`. If it shows 8, the rule still has the first patterns, which let `v1.2.3.4` and `v01.2.3` through and refuse `v1.2.100`. With 180 and `false` it still lets `v1.2.3-beta.0` and `v1.2.3-beta.1` through. Replace it with the file, and check again:

```sh
gh api -X PUT repos/vaporsoft-dev/vapor/rulesets/$id --input .github/rulesets/version-tags-only.json
```

Never try a rule out by pushing a tag: one that gets through can't be deleted.

Then do the same for the catalog, with `vaporsoft-dev/vapor-catalog` in place of `vaporsoft-dev/vapor`. Its files are in its own `.github/rulesets/`.

### Turn on what is missing

From a clone of that repository, one line for each file that is missing, and the last line for releases:

```sh
gh api -X POST repos/vaporsoft-dev/vapor/rulesets --input .github/rulesets/main-history.json
gh api -X POST repos/vaporsoft-dev/vapor/rulesets --input .github/rulesets/main-pull-request.json
gh api -X POST repos/vaporsoft-dev/vapor/rulesets --input .github/rulesets/version-tags-kept.json
gh api -X POST repos/vaporsoft-dev/vapor/rulesets --input .github/rulesets/version-tags-only.json
gh api -X PUT repos/vaporsoft-dev/vapor/immutable-releases
```

Check again afterwards. It counts as on when GitHub says so, not when the command ended well.

- **GitHub's free plan** enforces these rules only on public repositories. On a private one it answers "Upgrade to GitHub Pro or make this repository public". Never make a repository public to get round that. Tell the owner.
- **If one can't be turned on,** say which one, by its name and what it protects, and what GitHub answered. Don't start step 1 before the owner has replied.
- **Never weaken, switch off or delete one** to get something merged.

## The steps

Each step is a branch and a pull request, or a few. A step is finished when what the table says works, its tests are in the solution, CI is green on Windows and Linux, the version and `CHANGELOG.md` are raised, and this page says so.

**Tests run in CI/CD on GitHub's machines.** One script installs real software
with the same steps on Windows and Linux. No Docker, sandboxes or tests on the
owner's PC unless they ask. Never touch their own VS Code, Zed, PATH or Start
menu. What GitHub's machines can't check goes under "Not tried yet", and no
step waits for it. Building and running the unit tests on any computer is fine:
they use temporary folders.

**One macOS attempt per pull request.** `macos.yml` runs when the pull request
opens. Once Windows, Linux and `ci` pass, a macOS job queued without a runner
or cancelled before assignment satisfies the review rule. Record macOS as
untested, leave the job status visible and proceed to the owner's review.
Do not wait or retry for lack of a runner. If a runner starts, check the
result. A build or test failure blocks the merge until fixed and verified.
Check the latest run before merging. Start another run only at the owner's
request. This rule applies to pull requests only. All six release builds
still have to pass.

| Step | Version | Finished means |
| --- | --- | --- |
| **0. The empty shell** | `0.0.0-alpha` | Done |
| **1. Read the catalog** | `0.1.0-alpha` | `vapor`, `vapor search` and `vapor info` show the six products, also with `--json` and `--offline`. Every file in `tests/contract` is accepted or refused as it should be. The version rules give what the table in the standard says |
| **2. Install an app** | `0.2.0-alpha` | `vapor install nfty` works on Windows and Linux and `crispr` on Windows, from the real releases. `vapor list` shows them. Every hostile archive is refused. All of it in CI on both systems |
| **3. Change and undo** | `0.3.0-alpha` | `upgrade`, `rollback` and `remove` keep nfty's settings. Stopped after any step, the next run ends in the old or the new version. CI upgrades and removes a real product on Windows and Linux |
| **4. vapor installs itself** | `0.4.0-alpha` | The one-line install works in CI on GitHub's fresh Windows and Linux machines, and on macOS when there is one. `vapor upgrade` and `rollback` work on vapor itself. The release workflow builds all six files. Releasing is the owner's word |
| **5. Themes** | next MINOR | The shared test passes for each program. CI puts the themes in a fresh VS Code and a fresh Zed on Windows and Linux, as far as they run there |
| **6. Libraries** | next MINOR | `vapor add akira` and `vapor add design-system` work in a .NET and an npm project |
| **7. Web apps** | next MINOR | `vapor install kata` opens the right page in Edge and Chrome in CI on Windows, and in Chrome on Linux |
| **8. Other catalogs** | next MINOR | `source add`, `list` and `remove` work, and a clash asks for `source/name` |

Steps 5 to 8 can change places. Ask the owner which comes first.

### Step 1, completed in this order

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

The next step is 5 to 8, whichever the owner picks.

`dotnet test` never needs the real catalog: the tests bring their own. Only the last step of CI, which installs the real products, uses it. The nightly test reads every file of the real one.

## Not tried yet

The Step 1 native build read the six products on a Windows PC, including
the saved copy and the offline miss. The Linux build was also tried in Ubuntu
under WSL with the .NET runtime. The following checks are still open.

- **Windows on a real PC:** an antivirus that is on, with launchers copied under many names. Whether shortcuts look right in the Start menu, taskbar pins, SmartScreen, the PATH message. GitHub's machines can't show these.
- **A pinned shortcut after an upgrade,** on a real PC. The tests change a copy in a folder of their own. Whether the taskbar then starts the new version, and keeps its icon, can only be seen.
- **Upgrading an app while it is open,** with a real window. The tests use a stand-in program.
- **Linux:** a real desktop with the shortcuts in its menu.
- **Safari on a Mac** for web apps, and whether an open Zed shows a new theme at once.
- **macOS:** a real desktop. The Step 1 run was queued without a runner at review time. Check the latest result before merging.
- **VS Code:** its extension commands were tried on Linux in a server build. The desktop program on any system was not.
- **Zed:** nothing. What the design says comes from its documentation and source.
- **Kata in a real browser,** on any system.
- **Arm and Intel Mac files:** CI builds only `win-x64` and `linux-x64`, and the macOS workflow `osx-arm64`. The other three are only built by the release workflow.
- **The release workflow:** never run.
- **The one-line install on a real PC:** PowerShell's and a browser's protections, and whether a new terminal finds the command. CI serves the downloads itself, so the real addresses have not been used.
- **zsh and fish:** tests write their files, but no real shell reads them.

## Open

- **The first release.** The owner runs the Release workflow. Until then the one-line install has nothing to download.
- **vapor in the catalog.** After the release, `packages/vapor` needs the two files, with the commands `vapor` and `vaporsoft` and the hashes from `SHA256SUMS`. Ask the owner before changing the catalog. Until then `vapor upgrade` says that vapor is not in the catalog.
- **The website** has to copy `install.ps1` and `install.sh` from the newest release to `/install/vapor.ps1` and `/install/vapor.sh` on vaporsoft.dev.
- **Zed needs a file.** Version 1.0.0 of the themes only has one for VS Code. "What a theme release needs" in the design says what to add.
