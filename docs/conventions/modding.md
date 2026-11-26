# Conventions and gotchas

Verified against the installed game (7DTD 3.0.1) and this machine. Do not guess these; each
one has cost real debugging time.

## Assembly references

| Type used | Assembly |
|---|---|
| `EntityAlive`, `DamageResponse`, `EnumBodyPartHit`, `World`, `Mod`, `IModApi` | `Assembly-CSharp.dll` |
| **`Log`** | **`LogLibrary.dll`** |
| `Harmony`, `HarmonyPatch` | `Mods\0_TFP_Harmony\0Harmony.dll` |
| `GameObject`, `Time`, `Mathf`, `Random` | `UnityEngine.CoreModule.dll` |
| `AudioSource`, `AudioClip` | `UnityEngine.AudioModule.dll` |

`Log` being in its own assembly is the trap: without that reference the build fails with
`CS0103: The name 'Log' does not exist in the current context`, which reads like a missing
`using` but is a missing assembly.

## Localization

- The file **must** be `<mod>/Config/Localization.csv`.
  `Localization.LoadPatchDictionaries` tests exactly `_folder + "/Localization.csv"`;
  a `Localization.txt` is loaded for nothing. Several published mods ship a dead `.txt`.
- Real **RFC-4180 CSV**. An unquoted comma inside a value splits the field, truncating the
  text and shifting every later language column. Generate with
  `python src/audio/gen_localization.py` (`csv.QUOTE_MINIMAL`) rather than editing by hand.
- Column order after `Context / Alternate Text`: german, spanish, french, italian,
  japanese, koreana, polish, brazilian, russian, turkish, schinese, tchinese.
- Set `UsedInMainMenu` to `x` for anything visible before a world is loaded. Gears settings
  are reachable from the main menu, so every row in this mod sets it.
- UTF-8, with or without BOM. Umlauts, CJK and Cyrillic are fine.
- **A line break is the two-character sequence `\n`, never a real newline.** The reader is
  line based, so an embedded newline - which a correct CSV writer would happily quote -
  breaks the row. This is the vanilla convention: 1399 rows of the game's own
  `Data/Config/Localization.csv` use `\n`, none use a quoted multi-line field
  (`Localization.WriteCsv` even converts `\n` back on save). In the Python generator that
  means writing `\\n`.

## Gears

- `ModSettings.xml` goes in the **mod root**, not `Config/`.
- The mod is keyed by `ModInfo.xml`'s `<Name>` (`BOOMHEADSHOT`).
- **Gears 8 (shipped with Smorgasbord for 7DTD 3.4) only loads `<ModSettings version="2">`.**
  A file without the attribute is skipped with an `ERR [Gears] ... V1 schema` line and the
  menu does not appear. Control types used: `<Switch type="bool">`, `<Slider type="int">`
  with an `<Incremental increment= minValue= maxValue=/>` child, `<Selector type="string">`
  with `<List allowedValues="..."/>` and `<Wrap wrap="true"/>`. Tooltips are a
  `<Description key="..."/>` child. Parser: `Gears.SettingsManager.Settings.XmlLoading.XmlSettingsParserV2`.
- Up to Gears 7 every control exposes its value as a **string** through
  `IGlobalValueSetting.CurrentValue`; in Gears 8 that interface is generic, so the reader
  falls back to the typed `SettingValue` (see `docs/architecture/mechanisms.md`). Either way,
  parse defensively and fall back to the C# default.
- **There is no text-input control.** The complete set is `ISliderGlobalSetting`,
  `ISwitchGlobalSetting`, `ISelectorGlobalSetting`, `IColorSelectorGlobalSetting`,
  `IControlBindingSetting`. Anything that needs a free-form value (a file path, a name)
  needs a convention outside the settings menu - this mod uses a fixed drop folder.
- **`allowedValues` are rendered verbatim**, not localized: Gears calls `Localization.Get`
  only for display names and tooltips. Put the explanation in the tooltip.
- Gears itself requires **Quartz**. That is Gears' problem, not this mod's, but it is why a
  user who "installed Gears" may still see nothing.

## MO2 packaging

MO2 maps the *contents* of `mods\<MO2 mod>\` into the game's Mods folder, so the real 7DTD
mod has to sit one level down:

```
mods\BOOM HEADSHOT\          <- MO2 mod (meta.ini lives here)
  meta.ini
  _src\                      <- source; 7DTD ignores folders without a ModInfo.xml
  BOOMHEADSHOT\              <- the actual mod
    ModInfo.xml
    ...
```

A flat layout would deploy `ModInfo.xml` straight into `Mods\` and fail. `meta.ini` is
MO2-internal and must never end up inside a release zip; CI checks for that.

The MO2 warning *"contains no esp/esm/esl and no asset directory"* is a Bethesda-oriented
check and is expected for every 7DTD mod.

## Packaging and tooling

- **PowerShell 5.1 `Compress-Archive` writes zip entries with backslash separators**, which
  is malformed per the ZIP spec and can break MO2, Vortex and Linux extraction. Build
  release zips with `zip` (CI does) or Python `zipfile`.
- A **running game locks `BoomHeadshot.dll`**; overwriting it fails with "Permission
  denied". Close 7DTD before deploying.
- XML and the DLL load at **startup only**. The single exception is Gears slider values,
  which this mod re-reads on every kill.
- The MO2 profile enables a mod through a `+<MO2 mod name>` line in
  `profiles\Smorgasbord\modlist.txt`. That file has **no BOM**; writing it with PowerShell's
  `Set-Content -Encoding utf8` adds one. Use `[System.IO.File]::WriteAllLines` with
  `UTF8Encoding($false)`.

## Audio

- `AudioClip.Create` takes the sample count **per channel**; `SetData` takes the
  interleaved array. Getting this wrong changes pitch and length.
- Do not scale playback volume by `OptionsOverallAudioVolumeLevel`: the game already applies
  it through `AudioListener.volume`, so doing it again scales twice.
- ffmpeg conversion used for the shipped clips:
  `ffmpeg -y -i in.mp3 -acodec pcm_s16le -ar 44100 -ac 1 out.wav`.
- **Walk the RIFF chunks; a WAV header is not 44 bytes.** ffmpeg writes a `LIST`/`INFO`
  chunk between `fmt ` and `data` often enough that a fixed offset silently reads metadata
  as audio. Chunks are word aligned: `pos = body + size + (size & 1)`.
- **`WAVE_FORMAT_EXTENSIBLE` (`0xFFFE`) is still PCM.** The real format code sits in the
  first two bytes of the SubFormat GUID at `fmt +24`. Rejecting `0xFFFE` outright rejects
  ordinary files from encoders that use it for >2 channels or >16 bit.

## User files

- The game's user data folder is `GameIO.GetUserGameDataDir()`
  (`%APPDATA%\7DaysToDie` by default, and redirected by `-UserDataFolder`). Use it - not the
  mod folder - for anything the player supplies, so a mod update does not delete it.
- Do **not** put such a folder under the user data `Mods/` subfolder: the game scans that
  for mods.
- Anything read from a player-supplied file must state *why* it was rejected. A silent
  fallback and a broken mod look identical from the outside.
