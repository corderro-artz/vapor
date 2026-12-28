# Notes for agents working in this repository

- Read `docs/handoff.md` first. Check the protections as it says before any other work, then read the part of `docs/design.md` for the step you are on. The design is settled: build it, and raise a doubt before you build something else.
- `CONTRIBUTING.md` has the rules for code, branches, commits, versions, tags and pull requests, in full. They hold for you too. Ask the owner before you push, and never merge, tag or release.
- `Vapor.Core` decides, `Vapor.Machine` does, `Vapor.Cli` talks. If the build refuses a call, the code is in the wrong project. Move it; don't switch the check off.
- `docs/catalog/` is a copy. Change the standard in `vaporsoft-dev/vapor-catalog`, never here.
- Say what you tried on a real Windows, macOS, VS Code or Zed and what you didn't. CI doesn't have most of them.
- Update `docs/handoff.md` in the same pull request when a step is done.
