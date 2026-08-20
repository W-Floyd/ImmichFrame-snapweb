# ImmichFrame – Claude Instructions

## Fork Versioning Rule

This repo is a fork of `immichFrame/ImmichFrame` (remote `upstream`). Fork releases are tagged on top of upstream release tags:

- **Fourth segment = 100 + fork iteration, reset on each new upstream base.**
  - First fork release on upstream `v1.0.37.0` → `v1.0.37.100`
  - Subsequent fork-only releases → `v1.0.37.101`, `v1.0.37.102`, …
  - After merging upstream `v1.0.38.0` → next fork release is `v1.0.38.100`
- Never use pre-release suffixes (`v1.0.37.0-fork.1`): semver sorts them *before* the base release, breaking Docker tag ordering and update checkers. The `100+` segment keeps plain numeric comparison correct (`.101 > .100 > .2 > .0`).
- If an upstream *patch* release (e.g. `v1.0.37.1`) is merged, do not encode it in the number — just bump to the next free `.10x` and record the base in the tag message.
- **Tags are annotated and self-documenting**: state the upstream base tag (plus `upstream/main @<sha>` if unreleased upstream commits are included) and summarize the fork changes. Example:

  ```
  git tag -a v1.0.37.101 -m "Fork release on upstream v1.0.37.0 + upstream/main @c401115

  - fix: getOutputTimestamp passthrough (snapclient clock drift)
  - merged upstream clientIdentifier feature (#688)"
  ```

## Release Writeup Rule

When asked to create a release writeup or release notes, follow this process and format:

### Process

1. Run `git log --oneline <prev-tag>..HEAD` to get all commits since the last release.
2. Run `git diff <prev-tag>..HEAD --stat` to understand the scope of changes.
3. Fetch the GitHub release page if a URL is provided to cross-reference the auto-generated changelog.
4. Combine the raw git history with the GitHub changelog to produce a human-friendly writeup.

### Output Format

Use the template at `templates/release-template.md`. Key rules:

- **Title**: `# 📦 ImmichFrame Release vX.X.X.X – <Date>`
- **Intro**: One sentence summarising the release highlights (no heading).
- **Sections**: Follow the category order from `.github/release.yml` — Breaking Changes, New Features, Fixes, Documentation, Maintenance, Other Changes.
- **Each entry**:
  - H4 heading with emoji + feature name
  - Bold `**PR [#NNN](url) by @author**` attribution line
  - 2–4 sentences describing *what* changed and *why it matters* to the user
  - Include a code block if a config snippet helps illustrate usage
  - Separate entries with `---`
- **New Contributors**: Call out first-time contributors with 🎉
- **Footer**: Always end with the full changelog comparison URL.

### Tone

- Write for end users, not developers. Avoid internal refactor jargon unless it has a user-visible effect.
- Keep descriptions concise — 2–4 sentences per entry is enough.
- Use "you" / "your" to address users directly.
