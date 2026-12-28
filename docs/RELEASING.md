# DML release procedure

The root `build.ps1` is the Windows entry point for both local and hosted builds.
`version.json` holds the target version. Untagged builds are development builds
even when preparing a release manifest. They show `-dev` with a run number
(on Actions) and Git revision when available. They never offer launcher updates.

## Development

- Ordinary branch pushes and merges do not start a build. There is no scheduled build.
- Opening, reopening or pushing commits to a pull request targeting `main` runs
  the full suite against the proposed merge. New commits cancel superseded PR runs.
- For a milestone, choose **Actions → Windows build → Run workflow**, select the
  branch and choose `build` (package only), `smoke` (offline application and
  package checks) or `full` (default, also downloads checksum-verified mod assets
  for integration tests). Select **cold** to bypass the dependency cache.
- All levels upload both distributions, checksums and draft notes. For example,
  replace `development` with your branch in these GitHub CLI commands:

  ```sh
  gh workflow run build.yml --ref development -f test_level=build
  gh workflow run build.yml --ref development -f test_level=full -f cold=true
  ```

- Download the workflow artifact to try either distribution. Check native
  window behavior on a desktop as described in [the Qt guide](../qt/README.md).
- For a local rehearsal run `.\build.ps1 -Test`, then `.\build\ReleaseNotes.ps1`.
  This verifies both checksums and writes `dist\ReleaseNotes.md` without publishing.

## After review

1. Prepare `docs/releases/X.Y.Z.md` and set `version.json` to `X.Y.Z` with
   `channel` set to `beta` for a pre-1.0 release or `stable` from 1.0 onwards.
   Keep post-1.0 test builds on `development`, distributed as Actions artifacts.
   Review the pinned dependencies, runtime allowlist, [license links](../qt/licenses/README.md)
   and committed `qt/versions.json` before merging.
2. Merge into `main` and verify CI. Tag the reviewed commit `vX.Y.Z` and push
   that tag. Protect `v*` tags in repository rules so only maintainers can create
   them and published tags cannot be moved.
3. **Draft release** validates ancestry, exact tag, manifest and clean checkout.
   The build job runs `.\build.ps1 -Test -ReleaseTag vX.Y.Z` (7-Zip required)
   and renders the notes. Only the draft job can write releases. It verifies
   checksums and the tag revision, then uploads the tested installer, portable
   archive and `SHA256SUMS.txt`. A retry may replace assets on an unpublished
   draft referencing the same commit.
4. Inspect the draft, assets, source links and prerelease flag. Publish manually.
   Do not publish 0.x as stable. DNL 0.9.4 users install DML manually; DML
   0.x users can move to stable through the updater.

For the next milestone, return the manifest to `development` and set the next target.
