# AGENTS.md - BOOM HEADSHOT (7 Days to Die V3.4 mod)

Onboarding for AI agents working on this repo. Read this first.

## What this project is

A small client-side mod for **7 Days to Die V3.4**: a "BOOM HEADSHOT!!" sound bite plays
when the player lands a fatal headshot. Three things make it more than a one-liner:

- **Kill detection** via a single Harmony prefix on `EntityAlive.Kill(DamageResponse)`.
- **Runtime audio without a Unity asset bundle**: the DLL parses a PCM `.wav` itself and
  builds an `AudioClip` in code.
- **Optional Gears integration** read purely by reflection, so the mod degrades to hard
  defaults when Gears is absent. 7DTD 3.0.1 has no dependency system at all
  (`Mod`/`ModInfo` expose only Name/DisplayName/Description/Author/Version/Website), so
  "optional dependency" has to be handled inside the mod, never declared.

## Repository layout

| Path | What |
|---|---|
| `BOOMHEADSHOT/` | The deployable 7DTD mod: `ModInfo.xml`, `ModSettings.xml` (Gears), `BoomHeadshot.dll`, `Config/Localization.csv`, `Resources/BOOM_HEADSHOT.wav` + `…_FEMALE.wav` |
| `src/dll/` | C# Harmony source + `.csproj` |
| `src/audio/` | Source `.mp3` and the localization generator |
| `nexus/` | Nexus mod page description (BBCode) and its notes |
| `.github/workflows/release.yml` | CI: tag `v*` → validate → zip → GitHub Release → Nexus upload |

## Docs map

Detailed documentation lives in `docs/`:

- [`docs/architecture/mechanisms.md`](docs/architecture/mechanisms.md) - the three custom
  mechanisms (kill hook, WAV to AudioClip, Gears-by-reflection) with the IL evidence for
  each, plus a file-to-mechanism map.
- [`docs/conventions/modding.md`](docs/conventions/modding.md) - the verified 7DTD
  conventions and traps this mod depends on: `Localization.csv` naming and quoting, MO2
  nesting, the `LogLibrary` reference, zip packaging.
- [`docs/build-and-release.md`](docs/build-and-release.md) - building the DLL, converting
  the audio, regenerating localization, the tag-driven CI release and the Nexus setup.

Keep these in sync with the code: any change to behavior, structure or conventions updates
the matching `docs/` file in the same commit.

## Environment (this machine)

- **Game**: `C:\Steam\steamapps\common\7 Days To Die` - `Assembly-CSharp.dll` and
  `LogLibrary.dll` under `7DaysToDie_Data\Managed\`, Harmony under `Mods\0_TFP_Harmony\`.
- **Live deployment** (MO2 "Smorgasbord" modlist):
  `C:\Modlists\Smorgasbord-3.4\mods\[NoDelete]BOOM HEADSHOT\BOOMHEADSHOT\`
  - this is the running copy; the repo's `BOOMHEADSHOT/` mirrors it. **Keep them in sync.**
  - MO2 maps the *contents* of `mods\BOOM HEADSHOT\` into the game Mods folder, which is
    why the real mod sits one level down in `BOOMHEADSHOT\`. The live tree also has an
    `_src\` folder (7DTD ignores folders without a `ModInfo.xml`) and a `meta.ini`; neither
    belongs in the repo or in a release zip.
- **Optional at runtime**: Gears (Nexus mod 4017, by Laydor), installed in the modlist as
  `00000-Gears`. Gears itself requires Quartz.
- **ffmpeg** for the audio conversion, **Python 3** for the localization generator.

## How the three mechanisms are wired

1. **Headshot kill hook** - `src/dll/BoomHeadshot.cs`, `Patch_EntityAlive_Kill`. Harmony
   prefix on `EntityAlive.Kill(DamageResponse)`. Fires when `HitBodyPart` has the `Head`
   bit, the victim is not the local player, and `Source.getEntityId()` equals
   `world.GetPrimaryPlayerId()`. Guarded by `!__instance.IsDead()` because `Kill` can be
   re-entered.
2. **Audio** - `Boom.LoadWav` walks the RIFF chunks, converts samples to `float[]`, then
   `AudioClip.Create(name, samples/channels, channels, rate, false)` + `SetData`. Played
   on a lazily created `DontDestroyOnLoad` GameObject with `spatialBlend = 0`. Three
   voices: the two clips in `Resources/`, plus player-supplied WAVs in
   `GameIO.GetUserGameDataDir()/BOOMHEADSHOT/` - **every `.wav` there is a candidate and one
   is drawn at random per headshot**. Each file is cached on size+timestamp; a rejected file
   is logged and skipped for that roll, and only when no candidate is left does the mod show
   an in-game popup and fall back to the male clip.
3. **Settings** - `Settings.EnsureGears` finds the `GearsAPI` assembly in
   `AppDomain.CurrentDomain.GetAssemblies()` and walks
   `GearsSettingsManager.GetGearsMod(name) → GlobalSettings → GetTab → GetCategory →
   GetSetting`, reading `IGlobalValueSetting.CurrentValue` on Gears 7 and the typed
   `SettingValue` on Gears 8 (see `docs/architecture/mechanisms.md`). The tab/category/setting names
   must match `BOOMHEADSHOT/ModSettings.xml`, and the mod name must match
   `ModInfo.xml`'s `<Name>`.

## Common tasks

- **Change a default** → the `Default*` constants in `src/dll/BoomHeadshot.cs` **and** the
  `defaultValue` attributes in `BOOMHEADSHOT/ModSettings.xml`. They are two independent
  sources; a user without Gears only ever sees the C# ones.
- **Add or rename a setting** → `ModSettings.xml` (name, displayKey, tooltipKey), the
  matching keys in `src/audio/gen_localization.py`, then regenerate the CSV, then the
  reader in `Settings`.
- **Add/fix a translation** → `src/audio/gen_localization.py`, then
  `python src/audio/gen_localization.py`. Never hand-edit the CSV: unquoted commas shift
  every later language column.
- **Replace a shipped sound** → drop a new `.mp3` into `src/audio/`, re-run the ffmpeg
  command in `docs/build-and-release.md`. The parser also accepts 8/16/24-bit PCM and
  32-bit float, so a different source format is fine.
- **Add a voice** → a clip in `BOOMHEADSHOT/Resources/`, a value in the `Voice` selector's
  `allowedValues` in `ModSettings.xml`, a member in `VoiceKind`, and a case in
  `Settings.ReadVoice` + `Boom.GetBuiltInClip`. All four, or the selector offers a value
  the DLL silently maps back to `Male`.
- **Rebuild the DLL** → `cd src/dll && DOTNET_ROLL_FORWARD=LatestMajor dotnet build -c Release -o out`,
  then copy `out/BoomHeadshot.dll` into `BOOMHEADSHOT/` and into the live MO2 path.
- **Test in-game** → close 7DTD (a running game locks the DLL), copy, relaunch through MO2.
  XML and the DLL load at **startup** only; Gears slider values are the one thing that
  applies live.

## Release flow

1. Bump `<Version>` in `BOOMHEADSHOT/ModInfo.xml`, update `CHANGELOG.md`, the tested
   version in `README.md` and the release body, and the hand-maintained Changelog band in
   `nexus/description.bbcode`.
2. `git tag vX.Y.Z && git push origin vX.Y.Z`.
3. CI validates XML, checks the installable structure, builds an MO2/Vortex zip (mod folder
   at zip root, forward slashes), publishes a GitHub Release, and then uploads to Nexus:
   the file, this version's `CHANGELOG.md` bullets for the Changelogs tab, and
   `nexus/description.bbcode` as the mod page description.

**Nexus automation** (Settings → Secrets and variables → Actions):

| Kind | Name | Value |
|---|---|---|
| Secret | `NEXUSMODS_API_KEY` | personal API key |
| Variable | `NEXUSMODS_FILE_ID` | Files tab → "API Info" on the mod page |

The tag becomes the Nexus version with the leading `v` stripped. The upload step is skipped
while the variable is unset, so tagging works before the mod page exists: setting or
clearing the variable is the on/off switch.

- CI **cannot** build `BoomHeadshot.dll` (it needs the game's `Assembly-CSharp.dll`), so the
  DLL stays committed. Same for the `.wav`. **Do not remove them.**
- **Nexus upload: the first one is manual.** The v3 Upload API has no endpoint that creates
  a mod page, so page and file entry are made by hand once; every tag after that updates
  them through [`Nexus-Mods/upload-action`](https://github.com/Nexus-Mods/upload-action).
  Disclose "contains DLL", "EAC must be off" and the AI-generated audio.

## Gotchas (all verified on this machine)

- **`Log` lives in `LogLibrary.dll`, not `Assembly-CSharp.dll`.** Without that reference the
  build fails with `CS0103: The name 'Log' does not exist`, which looks like a namespace
  problem but is a missing assembly.
- **Mod localization must be `Config/Localization.csv`.** `Localization.LoadPatchDictionaries`
  tests exactly that filename; a `Localization.txt` is silently ignored.
- **Unquoted commas in `Localization.csv` silently break parsing** (text truncates at the
  first comma, later columns shift). Generate the file.
- **`EnumBodyPartHit` is a bit field** (`Head = 2`), so test with `&`, never `==`.
- A **running game locks `BoomHeadshot.dll`** → overwrite fails with "Permission denied".
- **PowerShell 5.1 `Compress-Archive` writes backslash zip paths** (malformed per the ZIP
  spec) - build release zips with `zip` (CI) or Python `zipfile`, never Compress-Archive.
- **Do not reference `GearsAPI.dll` at compile time** if Gears is meant to stay optional.
  Reflection over the loaded assembly avoids any assumption about the load context 7DTD
  uses for mod DLLs.

## Deeper 7DTD knowledge

Verified engine/API notes (the Kill/DamageResponse chain, Gears internals, audio APIs,
localization loading) live in the user's `7d2d-modding` Claude skill `LEARNINGS.md`
(outside this repo), entry 2026-07-27. Interrogate `Assembly-CSharp.dll` with that skill's
`dump-*` scripts rather than guessing engine behavior.
