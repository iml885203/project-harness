**English** · [繁體中文](README.zh-TW.md)

# Project Harness

Project Harness gives you reusable checks, templates, and working Go and .NET examples for setting up project verification. The examples show how to run the same checks locally, from Git hooks, and in CI. Checks cover formatting, linting, tests, and project rules such as source file length.

Copy what you need from a specific commit into your own repository. Your repository owns its rules, limits, tool versions, and future updates. To adopt an upstream update, copy the relevant files and review the diff.

![Adoption flow. Pin a Project Harness commit, copy a full example or a single check, then run it in your own repository.](docs/images/adoption-en.svg)

## Try one check

From this checkout, run the shared line-count check against the Go example. You need Git and a Unix shell with standard utilities.

```sh
(cd examples/go && sh ../../common/scripts/verify-size.sh '*.go' ':!*_test.go')
```

On the supplied example this exits successfully without printing anything. The check reports the path and line count of any source file above the default 600-line limit. It uses Git pathspecs to choose files, so adjust those patterns when adopting it for a different project.

## Start a new repository from an example

Check out the commit you want to adopt. From its root, choose `go` or `dotnet` and use a target directory that does not yet exist. Try this in a disposable directory before replacing the sample code.

```sh
lang=go
target="../my-project"
mkdir "$target" &&
  cp -R "examples/$lang/." "$target/" &&
  cp -R common/.githooks common/scripts "$target/" &&
  cd "$target" &&
  git init &&
  git add .
```

Run the commands for your example from the new repository root. Both examples need Git with `git hook run`, Bash, sh, and standard Unix utilities.

**Go** needs make, curl, and Go 1.27.0 or later. The first verification downloads the pinned golangci-lint release.

```sh
make COMMON=. hooks
COMMON=. git hook run pre-commit
COMMON=. git hook run pre-push
make COMMON=. verify
./bin/app World
```

**.NET** needs the .NET 10 SDK feature band pinned in [global.json](examples/dotnet/global.json) and access to NuGet for the first restore.

```sh
dotnet restore App.slnx
git hook run pre-commit
git hook run pre-push
COMMON=. dotnet run build.cs -- verify
dotnet run --project src/App -- World
```

Successful verification exits with status 0. The final command prints `hello, World`. The [Go example](examples/go) and [.NET example](examples/dotnet) cover renaming, dependency pinning, and hook setup. Each includes a `.gitlab-ci.yml` for the standalone repository. Adjust its runner tags for your setup, or use the corresponding verify command and tool versions in your CI provider.

## Add one check to an existing repository

From your target repository root, point `source` at the Project Harness checkout you selected. This example copies the line-count check and runs it on Go source files.

```sh
source="/absolute/path/to/project-harness"
mkdir -p scripts
cp -i "$source/common/scripts/verify-size.sh" scripts/
sh scripts/verify-size.sh '*.go' ':!*_test.go'
```

Once the check passes, add the command to your verification entry point or CI. See [shared scripts and hooks](common) for other checks and their inputs. Before adding hooks, inspect the target repository’s `core.hooksPath` and incorporate the checks into its existing hook entry points.

## Reference

- [AGENTS.md template](templates/AGENTS.md), [goal template](templates/goal.md), and [issue template](templates/.gitlab/issue_templates/Default.md). Copy the templates you need and record the target repository’s entry points and checks in its `AGENTS.md`.
- [Adding a language](docs/new-language.md)
- [Design principles](docs/principles.md)
- [Engineering practices](docs/practices)
- [Provenance and adaptation](docs/provenance.md)

## License

[MIT](LICENSE)
