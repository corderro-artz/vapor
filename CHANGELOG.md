# Changelog

## 0.2.0-alpha

- The Windows launcher starts the program that the text file beside it names. It passes on the arguments, input, output, Ctrl+C and exit code.

## 0.1.0-alpha

- Browse the catalog with `vapor`, `vapor search <text>` and `vapor info <product>[@version]`. All three support `--json` and `--offline`.
- Read a local catalog or fetch it over HTTPS, check the files against format 1 and keep a saved copy with its ETag.
- Choose versions by platform, program, prerelease status and pulled versions. Report invalid files on standard error.
- Run the shared catalog cases, screen comparisons and native command tests. Check the public catalog nightly.

- Try macOS once on each pull request. A queue without a runner satisfies review. A failed build or test blocks the merge.

## 0.0.0-alpha

- The empty shell: `vapor --version`, the projects, the checks and the tests. CI runs on Windows and Linux, and macOS has its own workflow that no pull request waits for.
