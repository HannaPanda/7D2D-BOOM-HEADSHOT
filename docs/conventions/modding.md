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

## Gears

- `ModSettings.xml` goes in the **mod root**, not `Config/`.
- The mod is keyed by `ModInfo.xml`'s `<Name>` (`BOOMHEADSHOT`).
- Control types used: `<Switch>` (two labelled values), `<Slider>` (`incrementalValuesInt`
  or `incrementalValuesFloat` with `increment`/`minValue`/`maxValue`), `<Selector>`
  (`arrayValues`). Every one of them exposes its value as a **string** through
  `IGlobalValueSetting.CurrentValue`, so parse defensively and fall back to the C# default.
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
- ffmpeg conversion used for the shipped clip:
  `ffmpeg -y -i in.mp3 -acodec pcm_s16le -ar 44100 -ac 1 out.wav`.
