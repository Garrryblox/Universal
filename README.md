# Among Us Universal Bridge

A .NET toolkit for inspecting mod packages, wrapping source archives in the Universal Among Us Mod Package (UAMP) format, and producing platform compatibility **descriptors**.

> **Important:** UAMP currently wraps and preserves original mod files; it does not convert them into executable cross-platform mods. Compatibility analysis uses implemented adapter status and provisional capability profiles. Neither is proof that a mod runs in an Among Us client.

## Current capabilities

- Inspect ZIP mod archives and enumerate contained files.
- Inspect managed .NET assembly metadata without loading or executing the assemblies.
- Identify heuristic technology clues from assembly references (for example, Unity, BepInEx, and Harmony).
- Build and validate UAMP archives with SHA-256 payload integrity checks, deterministic package IDs, manifest path traversal checks, and strict archive-entry/conversion-status validation.
- Analyze declared universal features against bridge adapter coverage and separate provisional platform profiles.
- Represent roles with a platform-neutral, serializable typed declaration and validator (metadata only; no game-side role registration or abilities).
- Represent UI declarations with a platform-neutral, serializable element tree (metadata only; no native rendering or executable output).
- Represent RPC message shapes with platform-neutral, serializable declarations and validate payload field types and required fields (schema metadata only; no transport or game integration).
- Specify adapter lifecycle states and validate capability-negotiation requests/responses, including target matching, complete results, and unsupported feature declarations (coordination contract only; no runtime initialization).
- Validate UI declaration trees for required labels/IDs, duplicate IDs, element types, and nesting depth.
- Export compatibility analysis as JSON with readable enum values.
- Use a JSON Schema to validate report shape in downstream tools.

## CLI commands

Run the CLI project from the repository root with the .NET SDK installed:

```sh
dotnet run --project src/Bridge.Cli -- inspect-package <mod.zip> [report.json]
dotnet run --project src/Bridge.Cli -- build-universal <source-mod.zip> <output.uamp>
dotnet run --project src/Bridge.Cli -- validate-universal <package.uamp> [--json]
dotnet run --project src/Bridge.Cli -- validate-role <role.json> [--json]
dotnet run --project src/Bridge.Cli -- analyze-universal <package.uamp> [report.json]
dotnet run --project src/Bridge.Cli -- analyze-features <platform> <feature1,feature2> [report.json]
dotnet run --project src/Bridge.Cli -- plan-feature <feature-name> <platform> [plan.json]
dotnet run --project src/Bridge.Cli -- translate <feature> <platform> <output.json>
dotnet run --project src/Bridge.Cli -- analyze-api <mod.dll> [report.json]
```

Platform names are `PC`, `Android`, and `iOS`.

### Typical UAMP workflow

1. Inspect the source ZIP to review its contents and assembly metadata.
2. Build a UAMP archive. The original archive is stored as `payload/original-mod.zip`; the status is wrapped, not converted.
3. Validate the UAMP archive to check its manifest and payload hash.
4. Analyze the package to get adapter descriptors, profile assessments, and inspection notes.
5. Optionally write the report to JSON for external tooling.

### Role declaration validation

The JSON Schema for role declarations is [`docs/schema/universal-role-declaration.schema.json`](docs/schema/universal-role-declaration.schema.json). Use `validate-role` to check a JSON role declaration against the platform-neutral role contract. Add `--json` for machine-readable validation output. Exit code `0` indicates valid metadata, `2` indicates validation or JSON errors, `3` indicates a read error, and `64` indicates a missing argument. This validates declarations only; it does not install a role in the game.

### Validation automation

`validate-universal` returns process exit code `0` for valid packages, `2` for validation failures, `3` for unexpected read/validation errors, and `64` when the package argument is missing. Add `--json` to emit a machine-readable object containing `valid`, `errorCount`, and categorized `errors` (`category` and `message`).

## Compatibility report schema

The JSON Schema for the compatibility analyzer report is located at:

[`docs/schema/universal-package-compatibility-report.schema.json`](docs/schema/universal-package-compatibility-report.schema.json)

It documents the report's fields, platform enum values, adapter statuses, assembly inspection details, and profile assessments. The schema describes report structure; it does not assert runtime support.

## Safety and compatibility boundaries

- Assembly inspection is metadata-only; DLL code is not executed.
- Assembly dependency hints are heuristic evidence and may be incomplete or misleading.
- Descriptor-only adapter entries do not generate executable code.
- Platform profile assessments are provisional assumptions.
- iOS has no registered descriptor adapter until a verified platform-specific implementation exists.
- A package marked valid means its UAMP structure and integrity checks passed, not that the contained mod is compatible or safe to run.

## Handling untrusted mod archives

Treat mod ZIPs and UAMP packages as untrusted input. Prefer inspecting them with this toolkit before opening them in a game or mod loader. A successful structural validation only confirms the package format and payload integrity; it does not scan for malware, prove that assemblies are benign, or make the contents safe to execute. Do not install packages from sources you do not trust, and keep backups of game data before testing mods.

## Roadmap

The staged implementation plan and acceptance criteria are in [`docs/ROADMAP.md`](docs/ROADMAP.md). Runtime integration is a later research phase; the current project does not convert mods into executable cross-platform packages.

## Development

Run the test suite:

```sh
dotnet test
```
