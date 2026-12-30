# Decisions

What was decided after [the design](design.md) was settled, newest first. The reasons for everything before that are in the design itself.

## December 30, 2026: the move to the organization

- **The code, its releases and the website belong to `vaporsoft-dev` now,** as the catalog did from the start. GitHub forwards the old addresses, so vapor 0.4.0-alpha's install scripts still find their downloads. Nobody may make a new `corderro-artz/vapor`, because that ends the forwarding.
- **The website serves the install scripts as `/install/vapor.ps1` and `/install/vapor.sh`,** not at the top of the site as the design first had it.

## December 28, 2026: step 4

- **A vapor put in place by hand has no hash of its download.** Its record holds 64 zeros, which is never taken for a changed hash. The install scripts pass the real one with the hidden `setup --sha256`.
- **`setup` needs the one native file.** A vapor with its parts beside it can't be copied, and says so.
- **A download replaces the version in place, also an older one,** because that is what was asked for. vapor run from its own folder leaves the version alone.
- **The command `vapor` stays with whoever has it,** and `vapor` makes only `vaporsoft`. `--allow-clash` takes it, but never replaces a file that vapor didn't make.
- **`vapor remove vapor` on Windows moves its running files to the temporary folder.** vapor also goes last: with other products installed it prints the one line that removes them all.
- **Only vapor's own line comes out of a shell's start-up file:** the marked line for this command folder.
- **The release workflow is started by hand** and waits for all six files before it pushes the tag. It does not write the catalog entry or the website.
- **CI runs the one-line install** with the downloads served by the runner itself. The scripts read `VAPOR_DOWNLOADS` for that. The hash written in the script still has to match.

## December 28, 2026: step 3

- **The record keeps the commands, shortcuts and kept folders of the version before,** under `previous`. Without them a rollback would need the catalog that described that version. The format stays 1, since nothing is released.
- **A change of version is an install beside the old one, or a switch to what is on the disk.** `rollback`, and naming the version before, only write the record and then commands and shortcuts. Both go through the same steps, so both end in the old or the new version.
- **A command or shortcut that the new version hasn't is deleted** if it still leads to the version before. One you made yourself under another name stays.
- **A version before that is gone from the disk doesn't count.** `rollback` ends with 3, and naming it downloads it again.
- **Only a rollback skips a version.** After `install name@older`, a plain `upgrade` takes the newest again.
- **A rollback is refused if another product has a command of that version now.** It never takes one away.
- **Leaving a pulled version needs a yes only for an older one.** `rollback` to a pulled version needs one too. If no catalog can be read, not even a saved one, it goes back without asking.
- **`upgrade` leaves alone what its catalog no longer has** and says why. A damaged record is a failure for that product, which `install` mends.
- **Pinned copies of a shortcut are changed by every run that changes something,** so one that a stopped run missed follows later. Only those that start a program of the same product are touched.
- **CI gets its second version from a file in this repository,** `.github/catalog/nfty-2.12.0.json`, added to a copy of the public catalog for the run. The catalog itself keeps one version of each product.
- **A removal is the record first, then the usual cleanup.** The routine that mends a stopped install also deletes version folders that no record names, and the commands and shortcuts that lead into a product without a record. A link of your own into a product that is installed stays.
- **A program is open when its file is in the product's folder,** on every system. vapor asks the running programs where their files are. Those of other accounts don't tell, and don't count.
- **A version with an open program stays** until a later run, also on Linux and macOS, where deleting it would work.
- **`remove` of something that isn't installed ends with 0.** A name that neither this computer nor the catalog has is 3. The catalog is only read for a name that nothing here has.
- **A damaged record stops `remove`.** `vapor install` mends it first.
- **`--purge` deletes everything a product keeps,** as one folder for each product, also after the product is gone.

## December 28, 2026: step 2

- **Tests of real software run on GitHub's machines.** One script installs the real products with the same steps on Windows and Linux, in CI and every night. No Docker, no sandbox and no tests on the owner's PC, unless they ask. What GitHub's machines can't check is listed as untested in the handoff, and no step waits for it.
- **The test server has port 443 of 127.0.0.1,** because the rule for a catalog's address allows no port. Its certificate is made for the run. These tests are skipped where nobody trusts it.
- **`install nfty@<other version>` stops** when another version is installed, until step 3 can change versions.
- **Every run that installs cleans up first.** It deletes half-made folders and makes missing commands and shortcuts again. A product with a damaged record is left alone until it is installed again.
- **`install` doesn't change PATH.** That is for `setup`. Until then vapor prints the full path of the command.
- **A file in the commands folder that vapor didn't make is never replaced,** also not with `--allow-clash`. A shortcut of the same name stays too, and vapor says that it left out its own.
- **With `--allow-clash` the newer product gets a command that two have.** The older one's record drops it.
- **Themes, web apps and libraries end with 2** in `install`. For a library vapor prints the `vapor add` line.
- **An install needs four times the size of the download** in free space.
- **With `VAPOR_HOME` commands and shortcuts go inside it too.** So a test never touches the person's own.
- **The same version with another hash is refused** with code 4, also when it is installed already.
- **`list` works without a catalog.** It ends with 0 and says that it couldn't look for news.
- **A shortcut's application id is `vapor.<source>.<product>.<hash of its name>`.** It never changes once released, because Windows ties pins to it.
- **What vapor is working on has a name that starts with `.new-` or `.old-`.** The next run may delete those and nothing else.
- **A record whose version folder is gone counts as damaged.**
- **A Linux shortcut has a line `X-Vapor-Program`.** That is how vapor knows its own.
- **The plan is made again under the lock,** in case another vapor changed something while the person was reading a question.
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
