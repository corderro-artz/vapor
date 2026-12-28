# Notes for agents working in this repository

- Read `docs/handoff.md` first. Check the protections as it says before any other work, then read the part of `docs/design.md` for the step you are on. The design is settled: build it, and raise a doubt before you build something else.
- `CONTRIBUTING.md` has the rules for code, branches, commits, versions, tags and pull requests, in full. They hold for you too. Ask the owner before you push, and never merge, tag or release.
- `Vapor.Core` decides, `Vapor.Machine` does, `Vapor.Cli` talks. If the build refuses a call, the code is in the wrong project. Move it; don't switch the check off.
- `docs/catalog/` is a copy. Change the standard in `vaporsoft-dev/vapor-catalog`, never here.
- The macOS workflow runs once when a pull request opens. With Windows and Linux green, a queued job with no runner or a cancellation before assignment satisfies review. Report macOS as untested and proceed without waiting or retrying. If it starts, check the result before merging. A build or test failure blocks the merge until fixed and verified. Only the owner can request another run. Releases still need all six builds and tests.
- Tests of real software run in CI on GitHub's machines. No Docker, sandboxes or tests on the owner's PC unless they ask. List what CI can't check under "Not tried yet" in the handoff, and don't wait for it.
- Update `docs/handoff.md` in the same pull request when a step is done.
