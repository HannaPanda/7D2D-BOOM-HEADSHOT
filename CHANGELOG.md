# Changelog

## 1.0.0 - 2026-07-27

Initial release for 7 Days to Die V3.0.

- Plays a "BOOM HEADSHOT!!" sound bite on a fatal headshot dealt by the local player,
  with a 10% default chance.
- Harmony prefix on `EntityAlive.Kill(DamageResponse)`: fires only when the head bit is
  set in `HitBodyPart` and the damage source is the local player. Guarded against
  re-entry and against the player's own death.
- The clip is a plain PCM `.wav` decoded by the DLL into an `AudioClip` at runtime, so
  the mod needs no Unity asset bundle. Played 2D; the game's master volume applies
  automatically through `AudioListener.volume`.
- Optional Gears integration (`ModSettings.xml`): on/off, chance (0-100%) and volume
  (0-100%), read fresh on every kill so slider changes apply without a restart. Gears is
  resolved by reflection over the loaded `GearsAPI` assembly, so the mod runs on its
  built-in defaults when Gears is not installed.
- Localized into 13 languages (EN, DE, ES, FR, IT, JA, KO, PL, PT-BR, RU, TR, ZH-Hans,
  ZH-Hant).
