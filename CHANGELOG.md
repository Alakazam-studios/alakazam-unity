# Changelog

## [0.2.0] - 2026-07-03

### Removed
- **Layer-S (real-time stylization) removed.** Dropped the camera→WebSocket stylization controller (`AlakazamController`), its editor inspector, the image picker / file-drop inputs, the `ShowcaseUI` + demo scene, and the streaming-seconds usage tracking in `AlakazamAuth`. The SDK is now purely the `/v1` programmable-worlds + AI-characters API (`AlakazamClient`, `AlakazamCharacter`, `AlakazamAuth`). Removed the "Add to Current Scene" editor menu item; the setup wizard is now API-key + consent only.

## [0.1.1] - 2026-07-03

### Fixed
- `AlakazamClient` request bodies are now hand-built (like `ImportWorld`) so empty/null optional fields are **omitted** from the wire instead of sent as `""` — fixes a divergence vs the Unreal port where a server reading `name ?? default` would treat Unity's `""` as a real value. Applies to `CreateWorld`, `CreateCharacter`, `MintSession`, `CharacterImage`. Retired the now-unused `CreateWorldRequest` / `CreateCharacterRequest` / `MintSessionRequest` / `ImageRequest` DTOs.
- `SetupWizard` API-key format hint now accepts the real `sk_` (secret) / `pk_` (publishable) prefixes instead of the non-existent `ak_`.

### Added
- `AlakazamClient` parity fields matching the Unreal port: `CreateWorld` / `CreateCharacter` take an optional `frameB64` (`frame_b64`); `ListWorlds` / `ListCharacters` take an optional `cursor` for pagination; `MintSession` takes an optional `ttlSeconds` (sent only when > 0, so the server default/clamp of 60–3600 is honored).

### Changed
- Renamed `AlakazamAuth.StoreCaputresOnline` → `StoreCapturesOnline` (typo fix; underlying PlayerPrefs key unchanged, so stored prefs are preserved).
- Tightened the `AlakazamCharacter.worldId` inspector tooltip to state it MUST equal `characterId` for a talk-to character (leave empty to default to `characterId`).

## [0.1.0] - 2026-07-03

### Added
- `AlakazamClient` — REST client for the `/v1` programmable-worlds API (create/get/list/fork/edit worlds, create/list characters, mint session tokens, character say/tts/image turns, usage).
- `AlakazamCharacter` — drop-in AI-NPC component wrapping the Connect → Say → auto-TTS turn loop, with reply/error events and show-image support.
- **AlakazamPortal → Add AI Character to Scene** editor menu item (adds the component wired to an AudioSource for voice).
- README now documents both capability layers and the two-token rule.

### Changed
- Rebrand: account/signup → `play.alakazam.gg`, docs → `docs.alakazam.gg`, support → `alakazam.gg/support`, terms → `alakazam.gg/terms`; git URL org → `alakazamworld`. Retired all `alakazam.ai` / `alakazam.io` links.

## [0.0.1] - 2024-12-25

### Added
- Initial release
- Real-time render streaming controller
- Showcase UI with style presets
- Editor menu integration
