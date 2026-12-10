# Ohwymi PTS deployment — 10 December 2026

The PTS is open on **pts-20261210-ohwymi-cec6a77aa2b2**. The post-deployment control check confirmed the game service, gateway and API ready, with public access open.

## Release identity

| Item | Verified value |
| --- | --- |
| Built source | `cec6a77aa2b2e9ce74622fd14f2556544f1bb84a` |
| Source branch | `ops/pts-ohwymi-20261210` |
| Latest committed local quest restoration | `c0840c2fc9b70798870a6e4f94a2a5a3ac062054` |
| PTS integration parent | `6839c09ca32397d4775201241e92f1342eb0c144` |
| Ohwymi / Saharach coverage | **36/36 (100%)** |
| Dofus Infinite coverage | **883/1976 (44.7%)** |
| Active Linux executable SHA-256 | `a851055133ef6ceff4622464c98ae83a4feb0ea95f9da15af0241eabee70576c` |
| Public protocol contract | `3.6.10.10` |
| Public reopening verified | 2026-12-10 14:54 UTC / 15:54 Paris |

The release combines the completed Ohwymi restoration with the existing public TLS transport, launcher, player portal and automatic staff-form banner. It is built from committed Git objects. Uncommitted files in the main development worktree were excluded.

The source for the contribution to Jondo is separately prepared against current upstream main: [draft PR #307](https://github.com/Keka-Bron/JondoEmu/pull/307), commit `871533615096cc20085f286af21353cb57092584`. Its upstream coverage is **873/1976**, because the upstream baseline differs from Dofus Infinite. Its validation sequence is documented in the PR and its Ohwymi report.

## Build verification

All mandatory PTS publication gates passed on the exact release source:

| Suite | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| General | 7,226 | 0 | 0 |
| Connection protocol | 36 | 0 | 0 |
| Game protocol | 232 | 0 | 0 |
| Server | 1,027 | 0 | 0 |
| Heroes | 35 | 0 | 0 |
| Headhunters | 10 | 0 | 0 |
| **Total** | **8,566** | **0** | **0** |

The Linux server, Windows launcher and client modules were built with .NET SDK 10.0.400. Source provenance, package manifests and the independent deployment package check passed. Existing compiler and NuGet warnings remain recorded in the build logs, including NU1902 for System.Net.Http.WinHttpHandler 10.0.0.

## VPS verification

The deployment created a fresh backup before switching releases. The existing persistent database and configuration directories remain attached to the new release.

Verification after startup checked the actual executable through the service's live process, its SHA-256 against the release manifest, and the agreement between the service PID and the API PID. The server executable and seven relevant Ohwymi content files matched the package, including dialogues, objectives, encounters, NPC spawns, linked plate circuits, victory/respawn gates and monster groups.

The API's `version` field describes the protocol contract, rather than the PTS release identifier. The deployment verifier therefore checks those identities separately. An initial probe that compared the two fields was corrected; no game-server change was required.

The final connection smoke passed **20/20 checks**: DNS, trusted TLS on all five public endpoints, protocol and release identity, module hashes, ordinary login for the dedicated validation account, character listing, launch reservation, Zaap negotiation, game-token issuance, protobuf ping and identification, unchanged characters and reservation cleanup.

### Native gameplay scope

The native Ohwymi routes and rewards were validated before this deployment, as documented in [the quest report](ohwymi-quest-validation.md). This deployment did not repeat graphical gameplay on the VPS. The active local development server occupies the loopback ports required by the unmodified PTS launcher; the current local clients and server were kept running. The post-deployment checks exercised authentication and game connection through the real public gateway without selecting a character or entering the world.

## Player kit

- [PTS portal](https://v2202612477912576572.luckysrv.de/)
- [Windows PTS kit](https://v2202612477912576572.luckysrv.de/downloads/DofusInfinite-PTS-20261210-ohwymi-cec6a77aa2b2-win-x64.zip)
- [Versioned kit manifest](https://v2202612477912576572.luckysrv.de/downloads/DofusInfinite-PTS-20261210-ohwymi-cec6a77aa2b2-win-x64.manifest.json)

The public archive is **54,772,270 bytes**, SHA-256 `6eb3b59ad327cbc2b62b3f253ede50c263f2d0a71370a1bfd920d0d89d718242`. Its remote bytes and HTTPS download were verified before the portal download link was changed. The previous downloads and prior portal index remain available for recovery.

The dedicated local player kit in `PTS-Joueurs` was updated to this release and all eight allowlisted files were verified. The prior files were backed up. The shared game client was not modified and no active local process was stopped.
