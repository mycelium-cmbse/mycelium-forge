# Releasing Mycelium Forge

A release is cut by pushing a version tag. The `Container image` workflow then builds, checks and
publishes everything, and publishes the GitHub release itself as its last step.

## Cut a release

Two repository rulesets guard this: `main` only changes through an approved pull request with
passing checks, and only administrators can create, move or delete `v*` tags. Administrators bypass
both rules, so cutting a release takes an administrator: they bring `main` up to date with
`development` (a fast-forward push) and push the tag.

1. Make sure `main` holds what you want to release and its checks pass.
2. Optionally, write the release notes first: on GitHub, draft a new release, type the new tag
   name (for example `v0.3.0`) without publishing, write the notes, and **save it as a draft**.
   Without a draft, the workflow generates the notes from the merged pull requests.
3. Tag the commit and push the tag:

   ```bash
   git fetch origin
   git tag v0.3.0 origin/main
   git push origin v0.3.0
   ```

A tag with a suffix, such as `v0.3.0-rc.1`, is published as a pre-release and does not move the
`latest` image tag or the latest release.

## What the workflow does

1. Builds the Forge and Keycloak images and scans them; a critical vulnerability with a fix stops
   the release before anything is published.
2. Pushes both images to GHCR, signs them, and attaches signed build provenance and SBOM
   attestations.
3. Generates and attests `docker-compose.yaml`, `install.sh` and `checksums.txt`.
4. Creates the draft release, or uses yours, attaches the SBOMs and the install files, and adds a
   table of the image digests to the notes.
5. Publishes the release.

The release only becomes visible in step 5, complete. That is what allows the repository to use
immutable releases, which lock a release's files and tag once it is published.

## When a release run fails

Fix the cause and run the workflow again on the same tag: **Actions → Container image → Run
workflow**, and choose the tag under "Use workflow from". Images are pushed again under the same
tag, and the draft is reused.

If the cause has to be fixed in the code, the tag must point at a new commit. Delete the draft
release and the tag (`git push --delete origin v0.3.0`), then tag again. Once a release has been
published it cannot be redone; release the fix as the next version.

## After the first release

New GHCR packages are private. An organisation owner makes `mycelium-forge` and
`mycelium-forge-keycloak` public once, in the package settings, so that installs can pull them
without signing in.
