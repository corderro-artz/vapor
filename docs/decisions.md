# Decisions

What was decided after [the design](design.md) was settled, newest first. The reasons for everything before that are in the design itself.

## December 28, 2026: step 0

- **No pull request waits for a Mac.** GitHub is short of them. The job waited 15 minutes and was cancelled, which failed `ci`. macOS has its own workflow, after a merge or by hand.
- **The tag rule lists every form of a version.** GitHub's patterns have no "digits only", and its `*` lets anything through: the first eight patterns allowed `v1.2.3.4`, `v01.2.3` and `v1.2.3-alpha-beta`, and refused `v1.2.100`. The 180 now have no `*`. They stop at `v99.999.999` and `.99`, and a test tries good and bad names. They also allow `-beta.0` and `-beta.1`, because the same file protects repositories that count that way. This project's own checks start at `.2`.
- **Lock files leave out the native build.** Building the native file asks for packages of one system. A lock file with those would differ between computers, so that build keeps its own under `artifacts/`, which isn't committed. The versions are the same: they come with the SDK that `global.json` names.
- **`System.CommandLine` is the only package so far.** Spectre.Console and Polly.Core come with the first code that uses them.
- **A command typed wrong ends with 2.** The library's own code for that is 1, so `Program.cs` looks for mistakes itself.
- **CI proves one banned call.** It adds a file to `Vapor.Core` that reads the disk, and fails if that builds.
- **The launcher is empty** until step 2, when there is a program for it to start.
