# Mechanisms

Three custom mechanisms carry this mod. Each claim below was verified against the installed
`Assembly-CSharp.dll` (7DTD 3.0.1) or against Gears' own assemblies, not inferred from
documentation - 7DTD ships none.

## File to mechanism map

| File | Mechanism |
|---|---|
| `src/dll/BoomHeadshot.cs` → `Patch_EntityAlive_Kill` | 1. Headshot kill detection |
| `src/dll/BoomHeadshot.cs` → `Boom` | 2. WAV to AudioClip playback, voice selection, custom file handling |
| `BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav`, `…_FEMALE.wav` | 2. the shipped clips |
| `src/dll/BoomHeadshot.cs` → `Settings` | 3. Gears integration |
| `BOOMHEADSHOT/ModSettings.xml` | 3. the settings Gears renders |
| `BOOMHEADSHOT/Config/Localization.csv` | 3. labels and tooltips for those settings |

## 1. Headshot kill detection

**Hook:** Harmony prefix on `EntityAlive.Kill(DamageResponse _dmResponse)`.

Why that method carries everything we need, from the IL of `EntityAlive.damageEntityLocal`:

```
IL_0050  dr.HitBodyPart = _damageSource.GetEntityDamageBodyPart(this)
IL_05cc  if (dr.Strength >= Health) dr.Fatal = true
IL_0730  this.ProcessDamageResponseLocal(dr)
```

and inside `ProcessDamageResponseLocal`:

```
IL_08e7  this.entityThatKilledMe = <attacker>
IL_08f7  callvirt Entity::Kill(dr)
```

So by the time `Kill` runs, the same `DamageResponse` still holds the body part that landed
the killing blow and the `DamageSource` that dealt it. No second hook, no state tracking.

**Conditions, in order:**

| Check | Why |
|---|---|
| `!__instance.IsDead()` | `Kill` starts with `if (IsDead()) { SetDead(); return; }`, so it can be re-entered. Without this the sound could fire twice. |
| `(HitBodyPart & EnumBodyPartHit.Head) != 0` | `EnumBodyPartHit` is a **bit field** (`None 0`, `Torso 1`, `Head 2`, `LeftUpperArm 4`, …). An `==` comparison would miss any combined value. |
| `entityId != world.GetPrimaryPlayerId()` | Do not celebrate the player's own death. Other players are deliberately still eligible. |
| `Source.getEntityId() == world.GetPrimaryPlayerId()` | Only the local player's own kills. |

**Coverage:** `Kill` is overridden only by `EntityPlayer`. `EntityZombie`, `EntityEnemy` and
`EntityAnimal` all inherit `EntityAlive.Kill`, so one patch covers zombies, animals, bandits
and NPCs.

The whole prefix body is wrapped in `try/catch`: a bug in a sound gimmick must never break
the kill path.

## 2. WAV to AudioClip, without a Unity asset bundle

The documented way to ship custom audio in 7DTD is a `sounds.xml` entry pointing at
`#@modfolder:Resources/x.unity3d?clip.wav`, which means opening Unity to build a bundle.
This mod skips that entirely:

1. `File.ReadAllBytes` on the selected `.wav`.
2. Walk the RIFF chunk list for `fmt ` (format, channels, sample rate, bit depth) and
   `data`. Chunk sizes are clamped against the real file length, and odd-sized chunks are
   padded, per the RIFF spec. **Do not assume a 44-byte header** - encoders routinely insert
   a `LIST`/`INFO` chunk between `fmt ` and `data`.
3. Convert to `float[]`. 8-bit unsigned, 16-bit and 24-bit signed PCM and 32-bit IEEE float
   are all handled, so replacing the clip does not require a specific export setting.
   `WAVE_FORMAT_EXTENSIBLE` (`0xFFFE`) is resolved to its real code from the first two bytes
   of the SubFormat GUID at `fmt +24`; encoders emit it for >2 channels or >16 bit, and
   treating it as "unsupported" would reject perfectly ordinary PCM.
4. `AudioClip.Create(name, total / channels, channels, sampleRate, false)` then
   `clip.SetData(samples, 0)`. **`Create` wants the sample count per channel; `SetData`
   wants the interleaved whole array.** Mixing those up gives a clip at the wrong pitch or
   length.

Playback uses one lazily created `DontDestroyOnLoad` GameObject with an `AudioSource`,
`spatialBlend = 0` (2D, always audible regardless of where the corpse is) and
`PlayOneShot(clip, volume)`. A 0.15 s minimum interval prevents a shotgun blast that scores
several head kills in one frame from stacking the clip on itself.

**The game's master volume needs no handling.** 7DTD drives `AudioListener.volume` from
`OptionsOverallAudioVolumeLevel` (`GameOptionsManager.OnGamePrefChanged`, `ApplyAllOptions`
and `EntityPlayerLocal.Update` all call `AudioListener::set_volume`), and that scales every
`AudioSource` in the scene. Multiplying by the pref in the mod as well would scale twice.

### 2b. The custom voice

**Why a fixed path and not a setting.** Gears has exactly five setting types - `Slider`,
`Switch`, `Selector`, `ColorSelector`, `ControlBinding` (see the `I*GlobalSetting`
interfaces in `GearsAPI.dll`). **There is no free-text input**, so a file path cannot be
typed into the settings menu. The mod therefore defines a drop folder instead:

```
GameIO.GetUserGameDataDir() + "/BOOMHEADSHOT/"
```

The user data folder (not the mod folder) so the file survives mod updates, and *not* under
its `Mods/` subfolder, which the game scans for mods. `InitMod` creates the folder and logs
the resolved path, because a convention nobody can discover is not a feature.

**The pool is every `.wav` in the folder** (`Boom.ListCustomFiles`), name irrelevant, and
`Boom.GetCustomClip` draws one with `UnityEngine.Random.Range` **per headshot** - not once
per session, so five files give five punchlines. `custom.wav` is only the name suggested for
the single-file case; it carries no special meaning in code.

**Cache: one entry per file, keyed on size + last write time** (`Boom.LoadCustom`). Adding,
removing or replacing a file while the game runs therefore applies on the next headshot, and
the entry holds either the clip *or* the reason it was rejected, so a broken file is not
re-parsed every kill but is also not forgotten if it gets fixed.

**A broken file is skipped, not fatal.** `GetCustomClip` draws, and if that file's cache
entry carries an error it drops that candidate from the list and draws again. Only when every
candidate has failed does it notify and fall back to male. One corrupt file among five does
not take the other four with it.

**Every failure names what is wrong**, and the failure paths are the whole point of this
mechanism - the files come from the player, so "it does not work" is not an answer. Folder
missing, folder with no `.wav` in it, empty/truncated file, file over 25 MB, unreadable file,
non-RIFF content, RIFF-but-not-WAVE, missing `fmt `/`data`, compressed encodings, odd bit
depth, implausible channel count or sample rate. Non-WAV content is identified by magic
bytes (`ID3`/frame sync → MP3, `OggS`, `fLaC`, `FORM`, `ftyp`, `1A 45 DF A3`, `PK`) so the
common mistake - renaming an MP3 to `.wav` - is diagnosed by name, and compressed WAV codecs
are reported by name too (ADPCM, A-law, mu-law, GSM, MP3-in-WAV). Each message carries the
`ffmpeg` command that fixes it.

**Files that are not `.wav` at all are reported too** (`Boom.NoteIgnoredFiles`, once per
distinct set). Without that line the case "one MP3 among three working WAVs" is completely
silent - the "that is not a WAV" error only fires when *no* playable file exists, so a stray
file next to working ones would look identical to a mod that ignores you. The ignored list is
derived by subtracting the pool from the full listing rather than re-testing the extension,
because Win32 matches a three-letter pattern like `*.wav` against `.wave` as well and the two
checks would otherwise disagree about what is actually played.

Per-file reasons go to the log with `Log.Error`. The in-game popup fires only for the
"nothing usable left" case, once per distinct reason, via
`GameManager.ShowTooltip(player, "msgBoomHeadshotCustomFailed", reason, …)`.

**The folder follows `-UserDataFolder`.** That is correct behaviour (`GetUserGameDataDir()`
honours the switch) but it means a launcher or multi-version test setup reads a different
folder than a plain Steam start. `InitMod` logging the resolved path is the only thing that
makes this diagnosable; keep that line.
`XUiC_PopupToolTip.QueueTooltipInternal` runs the text through `Localization.Get` and then
`String.Format(text, args)`, so the frame is localized and `{0}` carries the technical
reason. Playback then falls back to the male clip - a mod that goes silent looks broken in
exactly the same way as a mod that is broken.

## 3. Gears integration, by reflection

7DTD 3.0.1 has **no mod dependency system**. `Mod` and `ModInfo` expose only Name,
DisplayName, Description, Author, Version and Website - there is no field that declares a
requirement, let alone enforces one. "Optional dependency" therefore has to be implemented,
not declared.

**Why reflection instead of a project reference to `GearsAPI.dll`:** a compile-time
reference makes the CLR resolve that assembly when the referencing method is JITed, and
whether it resolves depends on which load context 7DTD used for the mod DLL. Scanning
`AppDomain.CurrentDomain.GetAssemblies()` for `GetName().Name == "GearsAPI"` and pulling the
types from that instance sidesteps the question completely, and gives a clean "not
installed" branch.

**The chain**, resolved once and cached:

```
GearsSettingsManager.GetGearsMod("BOOMHEADSHOT")   // static, on GearsAPI.Settings
  .GlobalSettings                                   // IGearsMod
  .GetTab("BoomHeadshot")                           // IModGlobalSettings
  .GetCategory("Sound")                             // IGlobalModSettingsTab
  .GetSetting("Chance")                             // IGlobalModSettingsCategory
  .CurrentValue                                     // IGlobalValueSetting -> string (Gears <= 7)
  .SettingValue                                     // concrete class, typed (Gears 8)
```

**Gears 8** made the value interface generic (`IGlobalValueSetting<T>`), so the non-generic
type no longer resolves and there is no `CurrentValue`. When the lookup comes back null the
reader takes the public `SettingValue` property off the setting's concrete class (cached per
setting) and turns it into a string with `CultureInfo.InvariantCulture`, so everything after
`Read()` stays the same for both Gears versions.

Three details that are easy to get wrong:

- **The key of `GetGearsMod` is `Mod.Name`**, the `<Name>` from `ModInfo.xml`, not the
  folder or display name. Gears builds its dictionary in
  `GearsSettingsManagerImpl.LoadModList` as `modList.Add(mod.get_Name(), GearsMod.LoadFromMod(mod))`.
- **`GetSetting` exists twice**, generic and non-generic. A `GetMethod("GetSetting", …)`
  can throw an ambiguous match, so the code enumerates and filters on
  `!IsGenericMethodDefinition`.
- **Call through the interfaces**, not the concrete Gears classes. `ISliderGlobalSetting`,
  `ISwitchGlobalSetting` and `ISelectorGlobalSetting` all extend `IGlobalValueSetting`, so
  one `CurrentValue` property covers every control type used here.
- **Gears does not localize selector values.** Its only `Localization.Get` calls are in
  `ModSetting.GetDisplayName`/`GetToolTipText` and `GlobalModSettingsTab` - `allowedValues`
  are rendered verbatim. So `Male,Female,Custom` appear untranslated in every language, and
  what `Custom` means is explained in the localized *tooltip* instead.

Only the setting objects are cached; `CurrentValue` is read on each kill. That is a handful
of reflection calls per kill, and it removes any need to rebuild Gears'
`OnSettingChanged` event through reflection while still applying slider changes instantly.

`ModSettings.xml` must live in the **mod root**, not in `Config/`: Gears reads
`mod.Path + "/ModSettings.xml"` (`ModSettingsFromXml.LoadSettingsFromMod`).

### The XML alternative, and why it is not used here

Gears also exposes an xpath function for XML-only mods:

```xml
<conditional>
  <if cond="mod_loaded('Gears') and mod_version('Gears') &gt;= version(3,1,0)">
    <set xpath="...">modsetting('BOOMHEADSHOT', 'global', 'Tab.Category.Setting')</set>
  </if>
</conditional>
```

That is the right tool when the setting feeds an XML value, and it degrades on its own
because the `if` simply does not match without Gears. It is not used here because both
settings are consumed by C# at runtime, and the XML route would only apply at startup.
