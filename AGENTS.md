# Working on AudioSwitch

- Speak Russian with the maintainer. Write source, identifiers, comments, repository documentation and Conventional Commit messages in English.
- Read ROADMAP.md and CHANGELOG.md before editing. Work on the agreed stage. Explain unfamiliar C# concepts and show changed files.
- Keep one application project until a concrete requirement justifies more. Add dependencies only with a clear benefit and an appropriate license.
- Keep Windows interop isolated. Use endpoint IDs for selection and synthetic IDs in tests. Never hard-code local hardware or silently substitute an output.
- Prefer device events and RegisterHotKey. Avoid keyboard hooks, menu automation and process injection. Release owned resources on shutdown.
- Keep local settings, real endpoint IDs, private paths, credentials and diagnostic dumps out of Git.
- Preserve user files and unrelated changes. Obtain approval before installing global tools or changing unrelated system settings.
- Run `dotnet restore AudioSwitch.slnx` and `dotnet build AudioSwitch.slnx --no-restore -warnaserror`. Run the relevant tests when available. Verify the stage-specific behavior and distinguish manual checks from automated checks. Do not change live audio as part of routine build checks.
- Update the roadmap and changelog as behavior changes. Give a short manual check and propose meaningful commits. Use Semantic Versioning.
- Show repository contents and obtain explicit approval before first publication. Do not push, publish releases or create remote resources without authorization.
