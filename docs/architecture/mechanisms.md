# Mechanisms

Three custom mechanisms carry this mod. Each claim below was verified against the installed
`Assembly-CSharp.dll` (7DTD 3.0.1) or against Gears' own assemblies, not inferred from
documentation - 7DTD ships none.

## File to mechanism map

| File | Mechanism |
|---|---|
| `src/dll/BoomHeadshot.cs` → `Patch_EntityAlive_Kill` | 1. Headshot kill detection |
| `src/dll/BoomHeadshot.cs` → `Boom` | 2. WAV to AudioClip playback |
| `BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav` | 2. the clip itself |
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

1. `File.ReadAllBytes` on `Resources/BOOM_HEADSHOT.wav`.
2. Walk the RIFF chunk list for `fmt ` (format, channels, sample rate, bit depth) and
   `data`. Chunk sizes are clamped against the real file length, and odd-sized chunks are
   padded, per the RIFF spec.
3. Convert to `float[]`. 8-bit unsigned, 16-bit and 24-bit signed PCM and 32-bit IEEE float
   are all handled, so replacing the clip does not require a specific export setting.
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
  .CurrentValue                                     // IGlobalValueSetting -> string
```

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
