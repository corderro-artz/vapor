# Changelog

## 0.4.1-alpha

- When a catalog is too new for this vapor, the install line it prints names the address the scripts are really at, `www.vaporsoft.dev/install/vapor.ps1` and `vapor.sh`. The old one was a page that doesn't exist.
- The install scripts download from `vaporsoft-dev/vapor`, where the code lives now.

## 0.4.0-alpha

- Put vapor itself in place with `vapor setup`, with `--check`, `--no-path` and `--allow-clash`. It copies vapor into its folder, adds the command folder to your `PATH`, makes missing commands, shortcuts and links again and clears away what a stopped run left.
- Install scripts for PowerShell and `sh`, which download a release, check it and run `vapor setup`.
- `vapor upgrade` and `rollback` work on vapor itself.
- `vapor remove vapor` takes vapor off once nothing else is installed, and its line in the `PATH` with it.
- A catalog that is too new for this vapor is answered with the line that installs the newest.
- A release workflow that builds Windows, Linux and macOS files for x64 and Arm.

## 0.3.0-alpha

- Move apps to their newest version with `vapor upgrade [product]…` or `update`, with `--pre`, `--allow-clash`, `--yes` and `--dry-run`. The version before stays on the disk, and a stop at any point leaves the old or the new one.
- Go back to the version before with `vapor rollback <product>`, without a download. The version left is skipped until a newer one comes out, or it is named.
- `vapor install name@version` changes to that version, also to an older one.
- A pulled version is left for an older one only after a yes, and `rollback` asks before it goes back to one.
- `vapor list` says when a product was rolled back.
- Commands and shortcuts follow the version, pinned Windows shortcuts too. What a version no longer has is deleted.
- Take apps off with `vapor remove <product>…` or `uninstall`, with `--dry-run`. What an app keeps stays, and `--purge` deletes it after asking, or with `--yes`.
- A removal stops with code 7 while a program of the app is open. A stop at any point leaves it installed or removed.
- Version folders that no record names, and the commands and shortcuts of a product without a record, are cleared away. A version with a running program stays until it is closed.

## 0.2.0-alpha

- Install apps with `vapor install <product>…`, with `--pre`, `--allow-clash`, `--yes` and `--dry-run`. Each gets its commands, its shortcuts and its kept folders, and a stop at any point leaves nothing half done.
- List what is installed with `vapor list`, and say what is newer, pulled or damaged. `vapor`, `search` and `info` show it too.
- Ask before taking a command that another program or product has. Without a person to ask, only `--allow-clash` allows it.
- Keep a log of the newest 20 runs. `--verbose` shows it, and an unexpected error names the file.
- Browsing waits at most 5 seconds for the catalog when there is a saved copy.
- The Windows launcher starts the program that the text file beside it names. It passes on the arguments, input, output, Ctrl+C and exit code.
- Download one file with limits, up to three more tries and a check of its size and SHA-256. A download that broke off goes on where it stopped.
- Unpack zip and tar.gz one checked entry at a time. Unsafe paths, links, doubled names and archives that are too large are refused.

## 0.1.0-alpha

- Browse the catalog with `vapor`, `vapor search <text>` and `vapor info <product>[@version]`. All three support `--json` and `--offline`.
- Read a local catalog or fetch it over HTTPS, check the files against format 1 and keep a saved copy with its ETag.
- Choose versions by platform, program, prerelease status and pulled versions. Report invalid files on standard error.
- Run the shared catalog cases, screen comparisons and native command tests. Check the public catalog nightly.

- Try macOS once on each pull request. A queue without a runner satisfies review. A failed build or test blocks the merge.

## 0.0.0-alpha

- The empty shell: `vapor --version`, the projects, the checks and the tests. CI runs on Windows and Linux, and macOS has its own workflow that no pull request waits for.
