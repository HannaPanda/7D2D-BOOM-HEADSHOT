# BOOM HEADSHOT - 7 Days to Die (V3.0)

Plays a **"BOOM HEADSHOT!!"** sound bite when you kill something with a headshot.

- Fires on a **fatal head hit** dealt by you: guns, bows, melee, anything the engine
  reports as `EnumBodyPartHit.Head`.
- **10% chance by default**, so it stays a punchline instead of a nuisance.
- **Configurable in-game** through [Gears](https://www.nexusmods.com/7daystodie/mods/4017):
  on/off, chance, volume. Changes apply immediately, no restart.
- **Gears is optional.** Without it the mod runs on its built-in defaults.
- Localized into **13 languages** (EN, DE, ES, FR, IT, JA, KO, PL, PT-BR, RU, TR,
  ZH-Hans, ZH-Hant).
- **No Unity asset bundle.** The clip is a plain PCM `.wav` the DLL decodes at runtime.

## Requirements

- **EasyAntiCheat must be OFF** - this mod ships a Harmony DLL (`SkipWithAntiCheat` is
  set). Works in single-player and on private servers.
- **[Gears](https://www.nexusmods.com/7daystodie/mods/4017)** - *optional*, only needed
  for the in-game settings menu.
- **Multiplayer:** client-side. Install it wherever you want to hear the sound.

## Installation

1. Install the zip with Vortex or MO2, or extract the `BOOMHEADSHOT` folder into your
   `7 Days To Die/Mods/` folder.
2. Launch with EAC disabled.

## Settings

With Gears installed: **main menu or ESC ▸ Mods ▸ BOOM HEADSHOT ▸ Sound**.

| Setting | Default | Range | Without Gears |
|---|---|---|---|
| Enabled | On | On / Off | On |
| Chance (%) | 10 | 0-100, step 1 | 10 |
| Volume (%) | 100 | 0-100, step 5 | 100 |

Values are read fresh on every kill, so moving a slider takes effect on the next headshot.

## How it works

- **Trigger** - a Harmony prefix on `EntityAlive.Kill(DamageResponse)`. The engine fills
  `DamageResponse.HitBodyPart` in `damageEntityLocal` and calls `Kill` once the blow is
  fatal, so that one hook sees both the body part and the attacker. It fires only when the
  head bit is set and the damage source is the local player.
- **Sound** - `Resources/BOOM_HEADSHOT.wav` is parsed by the DLL (RIFF chunks) into an
  `AudioClip` via `AudioClip.Create` + `SetData`, then played through a 2D `AudioSource`.
  No `.unity3d` bundle and no Unity Editor involved. The game's master volume applies
  automatically because 7DTD drives `AudioListener.volume`.
- **Settings** - Gears is read purely by reflection over the loaded `GearsAPI` assembly, so
  the DLL neither references nor requires it.

See [`docs/architecture/mechanisms.md`](docs/architecture/mechanisms.md) for the details
and the IL evidence behind each claim.

## Building from source

**DLL** (`src/dll/`): references the game's `Assembly-CSharp.dll`, `LogLibrary.dll`,
`0Harmony.dll` and `UnityEngine*.dll` by absolute path, so it only builds on a machine with
7DTD installed.

```
cd src/dll
DOTNET_ROLL_FORWARD=LatestMajor dotnet build -c Release -o out
```

Copy `out/BoomHeadshot.dll` into `BOOMHEADSHOT/`.

**Sound**: the shipped `.wav` is converted from `src/audio/BOOM_HEADSHOT.mp3`:

```
ffmpeg -y -i src/audio/BOOM_HEADSHOT.mp3 -acodec pcm_s16le -ar 44100 -ac 1 \
       BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav
```

**Localization**: `python src/audio/gen_localization.py` regenerates
`BOOMHEADSHOT/Config/Localization.csv` with correct RFC-CSV quoting.

## AI-generated content

The voice line was generated with **ElevenLabs** text-to-speech, from a voice designed by
tags rather than cloned from a recording. Code, XML and the translations were written with
the help of Anthropic's Claude and reviewed before release. See the disclosure section in
[`nexus/description.bbcode`](nexus/description.bbcode).

## Credits

- "BOOM HEADSHOT" is a catchphrase from the *Pure Pwnage* web series (FPSDoug, 2004).
- Harmony by Andreas Pardeike.
- [Gears](https://www.nexusmods.com/7daystodie/mods/4017) by Laydor.

## License

MIT - see [LICENSE](LICENSE). The license covers the code and configuration. The audio clip
was generated on a paid ElevenLabs plan, which covers commercial use and redistribution.
