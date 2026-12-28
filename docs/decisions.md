# Decisions

What was decided after [the design](design.md) was settled, newest first. The reasons for everything before that are in the design itself.

## December 28, 2026: step 2

- **The launcher makes its own job object.** .NET's `KillOnParentExit` also closed the windows a command had opened, as soon as that command ended. The launcher's own job holds only the program itself.
- **The text file beside a launcher is `nfty.target`.** It holds the full path of the program and nothing else.
- **A part of a download has its mark beside it.** `<sha256>.part` holds the bytes and `<sha256>.tag` the server's ETag. Without a strong ETag the download starts again from the beginning.
- **vapor waits at most a minute when a server asks it to.** With a longer `Retry-After` it stops with code 6.
- **Everything in an archive is checked,** also what is outside the product's `folder`. Only what is inside is written.
- **Each unpacked file is flushed to the disk,** so that a power cut after the record is written can't leave holes in the program.

## December 28, 2026: step 1

- **One macOS attempt per pull request.** GitHub starts it on opening. With Windows and Linux green, a queue without a runner or a cancellation before assignment satisfies review. Report macOS as untested and leave the actual status visible. No wait or retry for lack of a machine. A run that starts must be checked before merging. Fix and verify any build or test failure. Only the owner can request an additional run. Releases still need all six builds and tests.
- **The test project uses Verify.XunitV3 32.0.1.** This MIT-licensed version supports the project's .NET 11 and xUnit v3 versions. Verify 33 requires a sponsorship or exemption declaration at build time.
- **The saved catalog is one binary file.** Its name is the SHA-256 of the address. It holds the time of the last successful check, the ETag and the compressed archive. A 304 refreshes the time. An invalid reply leaves the last good copy in place.
- **The JSON response reports the source.** `override` says whether `VAPOR_CATALOG` is set. `ageSeconds` appears for a saved copy. A failed command has an empty `results` array and an `error` with its code, exit number and message.
- **The nightly check reads the public archive.** Any skipped file fails that run. Pull requests use the local contract instead.

## December 28, 2026: step 0

- **No pull request waits for a Mac.** GitHub is short of them. The job waited 15 minutes and was cancelled, which failed `ci`. macOS has its own workflow, after a merge or by hand.
- **The tag rule lists every form of a version.** GitHub's patterns have no "digits only", and its `*` lets anything through: the first eight patterns allowed `v1.2.3.4`, `v01.2.3` and `v1.2.3-alpha-beta`, and refused `v1.2.100`. The 180 now have no `*`. They stop at `v99.999.999` and `.99`, and a test tries good and bad names. A repeated label starts at `.2`, as in the project's own checks.
- **Lock files leave out the native build.** Building the native file asks for packages of one system. A lock file with those would differ between computers, so that build keeps its own under `artifacts/`, which isn't committed. The versions are the same: they come with the SDK that `global.json` names.
- **`System.CommandLine` is the only package so far.** Spectre.Console and Polly.Core come with the first code that uses them.
- **A command typed wrong ends with 2.** The library's own code for that is 1, so `Program.cs` looks for mistakes itself.
- **CI proves one banned call.** It adds a file to `Vapor.Core` that reads the disk, and fails if that builds.
- **The launcher is empty** until step 2, when there is a program for it to start.
