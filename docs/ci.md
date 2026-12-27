# CI notes for this repo

Four things that cost an evening. Each is short because each one cost hours to find.

## 1. How to read a job log without admin

The Actions API log endpoint 403s for a collaborator. The web route does not:

```
https://github.com/oeui-dev/fransawi-unity/commit/<sha>/checks/<job_id>/logs
```

It redirects to a signed blob that serves the whole log as plain text. Get `<job_id>` from
`https://api.github.com/repos/oeui-dev/fransawi-unity/actions/runs/<run_id>/jobs`.

## 2. A push that touches `.github/workflows/*` is refused

The Actions App token has no `workflows` permission, so GitHub rejects any push whose commits
modify a workflow file:

```
! [remote rejected] street3d -> street3d (refusing to allow a GitHub App to create or update
workflow `.github/workflows/street3d.yml` without `workflows` permission)
```

- Never put `.github/` in a project zip. The materialize job unpacks the zip over the tree, so a
  workflow inside the zip is copied back over the branch. That reverts workflow changes and makes
  the push fail. The job now runs `rm -rf /tmp/proj/.github` before copying, but keep it out of the
  zip anyway.
- Workflow changes go in through the GitHub web editor: open the file on `street3d`, edit, commit
  directly to the branch.
- `|| echo "push failed"` hides exactly this failure. Never wrap a push you care about in one.

## 3. The Unity editor log is at `$GITHUB_WORKSPACE/unity-build.log`

`customParameters: -logFile /github/workspace/unity-build.log` is the path inside the build
container. On the runner the same file is `$GITHUB_WORKSPACE/unity-build.log`. Anything that reads
the log after the build has finished must use the runner path.

## 4. Zip part names

Parts must be named `project-zzzzzzzzzzzzzzzzzzzzzzzNN.zip` with a number that is not already on
the branch: uploading an existing name replaces that part. The materialize job sorts the parts with
`sort -V`, so `...z10.zip` comes after `...z2.zip`.
