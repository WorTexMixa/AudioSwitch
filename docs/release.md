# First preview checklist

Proposed tag `v0.1.0-preview.1` · Windows x64 · Pre-release

## Draft release notes

Switch between two playback devices from any app with three configurable shortcuts. The tray menu also lets you try another output without changing the saved pair. Calls can stay on their current device or follow media playback.

Download **AudioSwitch-0.1.0-preview.1-win-x64.zip**, extract the files and double-click **AudioSwitch.exe**. Choose two connected devices and select **Save changes**. The runtime is included. See the [Windows guide](https://github.com/WorTexMixa/AudioSwitch/blob/main/docs/guide.md) for setup and removal.

Tested on Windows 11 x64. This preview is unsigned. Windows 10 is unverified. The Windows switching interface is undocumented. Apps with an explicit output selection may ignore system changes.

## Maintainer checks

- [ ] Review the [Windows checklist](testing.md), including offline operation without a preinstalled .NET runtime. Record actual test coverage and disclose outstanding issues.
- [ ] Confirm the version in the project and release notes. Finalize the changelog date only when publication is approved.
- [ ] From a clean checkout of the approved commit, run the [build and tests](testing.md) and confirm the matching Windows build on GitHub. Run `dotnet package list --project AudioSwitch.slnx --vulnerable --include-transitive`.
- [ ] Run `pwsh -File ./package.ps1` from the repository root. This builds a local ZIP and SHA-256 file. Use a new output directory for each rehearsal. A local rehearsal from an uncommitted tree can carry its parent commit ID. Rebuild before distribution.
- [ ] Check the actual extracted executable with `--version` and `--list`. Confirm the version and commit match the intended tag, smoke-test tray mode and inspect the archive for private data.
- [ ] Review the exact target commit, notes, ZIP and digest with the maintainer. Obtain explicit approval before creating a tag or GitHub release. Mark the first preview as a pre-release.
