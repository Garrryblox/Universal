# Universal Bridge Roadmap

This roadmap separates package tooling from actual runtime compatibility. Items are not complete merely because a descriptor or profile marks a feature as supported.

## Phase 1 — Package tooling (current)

- [x] Inspect ZIP contents and managed assembly metadata without executing assemblies.
- [x] Wrap original ZIP payloads in UAMP.
- [x] Validate manifests and SHA-256 payload integrity.
- [x] Produce JSON compatibility descriptors and a report schema.
- [x] Document the CLI workflow and compatibility limitations.

## Phase 2 — Reliable package interchange

- [ ] Add automated tests for malformed ZIPs, missing manifest fields, hash mismatches, duplicate paths, and oversized entries.
- [ ] Define a versioned UAMP manifest with explicit format-version handling.
- [x] Add deterministic package creation (stable entry ordering and metadata where practical; verified byte-for-byte for repeated builds).
- [ ] Add a machine-readable validation exit code and concise error categories.
- [ ] Publish a small, non-executable sample package fixture for CI.

**Acceptance:** CI verifies valid fixtures pass and each invalid fixture fails with a specific diagnostic. Validation must not extract files to arbitrary paths.

## Phase 3 — Feature contract and adapter interface

- [x] Define platform-neutral feature contracts for roles, RPC message shapes, and UI declarations (typed role declaration and validator, typed RPC schema declaration, and UI element tree; metadata only).
- [x] Specify adapter lifecycle state transitions, capability negotiation validation, and predictable unsupported-feature behavior (contract-only; runtime adapter execution remains absent).
- [ ] Replace provisional profile assumptions with evidence-backed capability entries, each referencing a tested adapter version and test.
- [ ] Keep descriptor generation separate from any runtime implementation.

**Acceptance:** Contract tests can run against mock adapters and confirm capability negotiation and predictable unsupported results.

## Phase 4 — Offline reference adapters

- [x] Build mock PC, Android, and iOS adapters that consume descriptors in an isolated test harness (test-only mocks; no live game integration).
- [x] Add round-trip tests for serializable role/RPC declarations (the neutral feature contract is JSON round-tripped).
- [x] Add a UI-neutral representation and platform-neutral serialization tests. Platform-specific rendering remains future work because no renderer/runtime is verified.
- [x] Record runtime prerequisites and platform restrictions explicitly in the README and adapter-plan explanations.

**Acceptance:** Automated tests demonstrate descriptor consumption in the mock harness. This is not a claim of compatibility with the live game.

## Phase 5 — Verified runtime integration (research / not yet scheduled)

- [ ] Investigate officially permitted, locally controlled integration paths and platform requirements.
- [ ] Require explicit consent and offline/local test environments for runtime experiments.
- [ ] Verify each platform separately against a compatible game build before labeling any feature runtime-supported.
- [ ] Avoid bypassing anti-cheat, platform security, or game integrity protections.

**Acceptance:** Any runtime support claim cites reproducible tests, tested versions, and limitations. No platform is marked supported based only on assumptions.

## Status terminology

- **Implemented:** code exists and automated tests exercise it.
- **Descriptor-only:** metadata or a plan is emitted; no executable adapter output is produced.
- **Provisional:** an assumption that still needs evidence.
- **Runtime-verified:** tested against the stated runtime and versions with reproducible results.

The project currently focuses on package tooling and descriptors. The later phases are planned work, not delivered cross-platform mod conversion.
