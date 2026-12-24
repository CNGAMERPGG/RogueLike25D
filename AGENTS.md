# Project workflow

- The Unity project is the repository root; use Unity 6000.7.1f1 and the existing URP setup.
- Preserve user edits and the original character concepts/artwork.
- After every completed and verified update, commit the relevant project changes and push to the configured GitHub origin unless the user says otherwise. This is the owner's standing preference. Report the commit and actual push status; never claim an upload succeeded without checking.
- Do not force-push, discard user changes, or replace unrelated remote history.
- Keep Assets and .meta files together. Track Packages, ProjectSettings, docs, meaningful tests and test project files.
- Ignore Unity caches, generated standalone builds, machine logs, duplicate preview frames and temporary backups.
- Use the existing isolated validation project / command-line Unity checks when the interactive editor is busy. Do not wait for the user to focus or operate Unity.
