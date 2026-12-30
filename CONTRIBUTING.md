# Working on vapor

## Build and test

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). `global.json` names the exact version.

```sh
dotnet build Vapor.slnx
dotnet test --solution Vapor.slnx
dotnet format Vapor.slnx --verify-no-changes
```

The end-to-end tests run the native file and are skipped until they know where it is. Building that file needs a C compiler too: the "Desktop development with C++" part of Visual Studio on Windows, `clang` and `zlib1g-dev` on Linux, the Xcode command line tools on macOS.

```sh
dotnet publish src/Vapor.Cli -c Release -r linux-x64 -o artifacts/native
VAPOR_EXE="$PWD/artifacts/native/vapor" dotnet test --solution Vapor.slnx
```

```powershell
dotnet publish src/Vapor.Cli -c Release -r win-x64 -o artifacts/native
dotnet publish src/Vapor.Launcher -c Release -r win-x64 -o artifacts/native
$env:VAPOR_EXE = "$PWD\artifacts\native\vapor.exe"
dotnet test --solution Vapor.slnx
```

The tests that download need a server whose certificate the machine trusts, so they run only in CI and are skipped elsewhere. CI also installs, upgrades and removes the real products with `.github/scripts/install-real-products.sh`, the same steps on Windows and Linux. Add real software there and nowhere else: no Docker, sandboxes or tests on the owner's PC unless they ask.

After adding or changing a package, commit the `packages.lock.json` files that `dotnet restore` changed. CI refuses a build whose lock files are out of date. A new SDK version changes them too.

## The code

- **One part decides, one part does, one part talks.** `Vapor.Core` has the rules and touches nothing. `Vapor.Machine` works with files, the network and other programs, and never talks to the person. `Vapor.Cli` is what people type and see. References only point down: `Cli` to `Machine` to `Core`.
- **Banned calls** are in `BannedSymbols.txt` of each project, with what to do instead.
- **Warnings stop the build.** So does a method with more than 10 paths through it, or a class that knows more than 40 others.
- **Everything is `internal`** unless another project needs it.
- **An interface needs two real versions behind it.** A test is not one of them: tests use real temporary folders and a pretend server.
- **A check is switched off only in the code,** on the one line, with the reason beside it.
- **Package versions** are in `Directory.Packages.props` and nowhere else. A new package has to work with Native AOT.
- **A choice that isn't in `docs/design.md`** gets a paragraph in `docs/decisions.md`.

## Branches and commits

- Small inline fixes are committed straight to main.
- Larger work gets a branch named `<type>/<short-description>`, such as `feat/read-catalog` or `fix/slow-start`, in a git worktree of its own, and reaches main through a pull request.
- Commit often, in logical steps, and write the messages as Conventional Commits: `feat: read a catalog`, `fix(cli): keep the exit code`.
- **Ask the owner before pushing commits.** Push only once they have approved.
- **Code written by an agent is merged only through a pull request that the owner has reviewed,** apart from small inline fixes. A pull request is merged once CI passes, and the owner merges it.
- CI itself needs no approval.

## macOS checks on pull requests

GitHub starts one macOS attempt when a pull request opens. The required `ci`
check covers Windows and Linux. If macOS is still queued with no runner when
`ci` passes, or GitHub cancels the job before assigning a runner, the macOS
review requirement is satisfied. Report the run as untested and leave its
status visible. Do not wait for a machine or retry for lack of one.

If a runner starts, check the result. A failed build or test blocks the merge
until the problem is fixed and verified. Check the latest result before merging.
A further manual attempt requires the owner's request. The owner reviews and
merges the pull request. A release still needs all six native builds and tests.

## Versions

- [Semantic Versioning 2.0.0](https://semver.org), strictly. The version is `<Version>` in `Directory.Build.props`, and a test checks it.
- PATCH is for fixes that change nothing about how vapor is used. MINOR is for features that break nothing. MAJOR is for breaking changes. Below 1.0 a breaking change raises MINOR instead.
- A version may have a label: `-alpha`, then `-beta`, then `-rc`, then none. A repeated label is numbered from 2: `1.0.0-beta`, `1.0.0-beta.2`.
- Raise the version in the same commit or pull request as the work, with its lines under `## <version>` in `CHANGELOG.md`.

## Tags and releases

- The owner decides when there is a release. Nobody tags or releases without their word.
- The Release workflow, started by hand, checks the version, builds the six files, pushes the tag and publishes the release.
- A tag is `v` and the version: `v0.1.0-alpha`. There is one for each version, on a commit of main where the project has that version. There are no other tags, also not for documentation or milestones.
- Each tag has one GitHub release with the tag as its title. It is a prerelease if the version has a label.
- Push the tag first, then make the release with `gh release create <tag> --verify-tag`. Never use `--no-verify` to get round a hook.
- A published tag is never moved, renamed or deleted, and a release is never deleted.

## Protecting this repository

`.github/rulesets/` has GitHub's rules, one file each:

- **main-history:** nobody can force-push or delete main.
- **main-pull-request:** main changes only through a pull request whose `ci` check passed, with no approval needed. The repository's admin may skip this for a small fix.
- **version-tags-kept:** a tag that starts with `v` can be made, but nobody can change or delete it.
- **version-tags-only:** a tag whose name isn't a version can't be made. The file lists every form a version can have, up to `v99.999.999` with labels up to `.99`. `version-tag.yml` checks that the tag is this project's version.

Releases are immutable as well, so a published one can't be changed.

All of it has been on since December 28, 2026. The files do nothing by themselves: after changing one, change the rule on GitHub too. `docs/handoff.md` says how to check them. These lines turn all of them on in a repository that has none, in PowerShell from this folder:

```powershell
Get-ChildItem .github/rulesets/*.json | ForEach-Object { gh api -X POST repos/vaporsoft-dev/vapor/rulesets --input $_.FullName }
gh api -X PUT repos/vaporsoft-dev/vapor/immutable-releases
```
