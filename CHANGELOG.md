## 1.1.0

### Fixed
- **Ridden Mount Speed Scaling:** Fixed speed multipliers not applying when riding mounts by loading and patching on both client and server (`Universal` mod side), matching Jaunt/Vintage Story's client-side movement execution for player-controlled mounts.
- **Dedicated Server Authority:** Fixed clients applying their own local `jauntspeedpatchConfig.json` on multiplayer servers instead of the server's settings.
- **Swimming & Zero-Walk Flight Edge Cases:** Ensured swimming horizontal velocity scales properly with the walk multiplier and flying velocity (`FlyVector`) scales independently even if the walk multiplier is set to `0`.

### Added
- **Server-to-Client Config Sync:** Dedicated servers now automatically send their active `JauntSpeedConfig` to connecting players upon joining so all riders use server-configured speeds.
- **Per-Side & Match-Source Diagnostics:** Improved startup and first-seen entity logs to display the active side (`Client`/`Server`), matched config tier (`SpecificOverride`, `DomainDefault`, or `Global`), and applied `Walk`/`Fly` multipliers.

### Changed
- **Mod Side Requirement:** Switched from server-only to both: the server and connecting clients must now have the mod installed.