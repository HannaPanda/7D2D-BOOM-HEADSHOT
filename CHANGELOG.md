# Changelog

## 1.2.0 - 2026-11-26

- **Built for 7 Days to Die V 3.4.**
- **Works with Gears 8.** Gears 8 only loads the new settings format, so with 1.1.0 the
  BOOM HEADSHOT page was missing from the Mods menu and the mod ran on its defaults. The
  page is back with the same four settings (Enabled, Voice, Chance, Volume), and changes
  still apply on the next headshot without a restart.
- Defaults, voices and the custom sound folder are unchanged.
- **Tested on V 3.4.**

## 1.1.0 - 2026-07-31

- **Voice selector**: `Male` (the original clip), `Female` (new), or `Custom`. Exposed as a
  Gears selector; without Gears the mod uses `Male`, as before.
- **Custom sounds**: put WAV files in `<user data>/BOOMHEADSHOT/` (the folder is created and
  its path logged at startup). Gears has no free-text setting, so a fixed drop location is
  the only way to point at a file.
- **Every `.wav` in that folder is in the pool, and one is drawn at random on each headshot**
  - names do not matter, `custom.wav` is just the usual name for a single file.
- Each file is cached on size + timestamp, so **adding, removing or replacing files takes
  effect without restarting** the game.
- A non-WAV file **next to** working ones is skipped, and now says so once in the log
  (`ignoring 1 non-WAV file(s) in …`). Previously that case was silent, which from the
  outside is indistinguishable from "my sound does not play"; the "that is not a WAV"
  message only ever fired when there was no playable file at all.
- **Every failure is named, not swallowed.** Missing folder, folder without a `.wav`,
  empty/truncated file, oversized file (> 25 MB), unreadable file, non-WAV content
  (MP3/Ogg/FLAC/AIFF/MP4/Matroska/ZIP are identified by their magic bytes, so an MP3 renamed
  to `.wav` says so), RIFF-but-not-WAVE, missing `fmt `/`data` chunk, compressed encodings
  (ADPCM, A-law, mu-law, GSM, MP3-in-WAV - reported by name), unsupported bit depth, and
  implausible channel counts or sample rates. Each logs the reason plus the ffmpeg command
  that fixes it. A bad file is **skipped for that roll** so the others keep working; only
  when nothing usable is left does the mod show an in-game popup and fall back to the male
  voice.
- `WAVE_FORMAT_EXTENSIBLE` (format code `0xFFFE`) is now resolved through its SubFormat
  GUID, so PCM files written by encoders that use it load instead of being rejected.
- An unknown value in the `Voice` setting (hand-edited settings file) logs a warning once
  and falls back to `Male`.
- New localization keys `uiBoomHeadshotVoice`, `tipBoomHeadshotVoice` and
  `msgBoomHeadshotCustomFailed`, in all 13 languages.
- Voice suggestions are welcome - see the README. New designed voices, yes; cloned real
  voices, no.
- **Tested on V 3.0.0, V 3.0.1 and V 3.1.0**, both headless (mod loaded, Harmony applied,
  Gears wrote the `Voice` setting, 0 ERR / 0 EXC / 0 XML problems) and in game (all three
  voices played, the random pick drew different custom files across kills, `Voice` switched
  live in the Gears menu, and a stray MP3 in the drop folder was named in the log). 3.0.1 was
  additionally played on a real modded save, not a fresh world.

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
