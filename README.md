# BOOM HEADSHOT - 7 Days to Die (V3.0)

![BOOM HEADSHOT](nexus/images/HeadshotHero.jpg)

Plays a **"BOOM HEADSHOT!!"** sound bite when you kill something with a headshot.

▶ **[Watch all three voices](https://www.youtube.com/watch?v=H2DeWbkMPXw)** - male, female, and a custom
one (a fart, because it was funny). Chance is turned up to 100% in the video so every kill
fires; the default is 10%.

- Fires on a **fatal head hit** dealt by you: guns, bows, melee, anything the engine
  reports as `EnumBodyPartHit.Head`.
- **10% chance by default**, so it stays a punchline instead of a nuisance.
- **Three voices**: male, female, or **your own WAV files** - drop in as many as you like and
  one is drawn at random on every headshot.
- **Configurable in-game** through [Gears](https://www.nexusmods.com/7daystodie/mods/4017):
  on/off, voice, chance, volume. Changes apply immediately, no restart.
- **Gears is optional.** Without it the mod runs on its built-in defaults.
- Localized into **13 languages** (EN, DE, ES, FR, IT, JA, KO, PL, PT-BR, RU, TR,
  ZH-Hans, ZH-Hant).
- **No Unity asset bundle.** The clips are plain PCM `.wav` files the DLL decodes at runtime.

## Tested game versions

**1.1.0 was launched and played on V 3.0.0, V 3.0.1 and V 3.1.0.** Those three are the
compatibility claim - not "3.x".

Each version got both passes:

- **Headless** (`-batchmode -nographics -dedicated`): mod loaded, Harmony applied, Gears
  accepted the `Voice` setting, 0 errors, 0 exceptions, 0 XML problems.
- **In game**: real headshots with all three voices, the random pick drawing different custom
  files across kills, switching `Voice` in the Gears menu mid-session without a restart, and
  a non-WAV file in the drop folder being named in the log instead of silently ignored.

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
| Voice | Male | Male / Female / Custom | Male |
| Chance (%) | 10 | 0-100, step 1 | 10 |
| Volume (%) | 100 | 0-100, step 5 | 100 |

Values are read fresh on every kill, so moving a slider takes effect on the next headshot.

![The Gears settings page](nexus/images/HeadshotOptions.jpg)

## Using your own sounds

Set **Voice** to **Custom** and put WAV files here:

```
%APPDATA%\7DaysToDie\BOOMHEADSHOT\
```

That is the game's user data folder, so the files survive mod updates. The mod creates the
folder on startup and writes the full path to the log (`[BOOM HEADSHOT] custom sounds … go
here:`) - on a non-default user data folder, read the path from there.

- **Every `.wav` in that folder is in the pool**, whatever it is called, and one is **drawn at
  random on each headshot**. A single file is usually just named `custom.wav`.
- Files are re-read when they change, so you can add, remove or swap them **while the game
  runs**.
- Accepted: uncompressed PCM (8/16/24/32 bit) and 32-bit float WAV, 1-8 channels,
  4-192 kHz, up to 25 MB per file. Convert anything else:

  ```
  ffmpeg -i "yourfile.mp3" -acodec pcm_s16le -ar 44100 -ac 1 "%APPDATA%\7DaysToDie\BOOMHEADSHOT\custom.wav"
  ```

Anything that is not a `.wav` is ignored, and the log names it once
(`ignoring 1 non-WAV file(s) in …`) so a stray MP3 in the folder does not just quietly do
nothing.

If a `.wav` is not really a WAV (an MP3 renamed to `.wav` is detected as such), uses a
compressed encoding, or is damaged, the mod **says why** in the log and skips it for that
roll - the other files keep working. Only when nothing usable is left does it show an
in-game popup with the reason and fall back to the male voice instead of going silent.

**Watch the path.** The folder follows the game's user data folder, so a launcher or test
setup that passes `-UserDataFolder=…` moves it. The startup log line
`[BOOM HEADSHOT] custom sounds … go here:` always names the folder the running instance
actually reads.

## Voice suggestions welcome

I have an **ElevenLabs subscription** and I am happy to generate more voices for the mod. If
you have a funny idea - a line, a delivery, an accent - open an issue or leave a comment on
the Nexus page.

One limit: **I do not clone real people's voices.** Every voice shipped here is designed from
tags, not copied from a recording. If you want a specific person, that is your own project,
not this one - and the Custom voice option exists precisely so you can do it locally without
anyone else having to host it.

## How it works

- **Trigger** - a Harmony prefix on `EntityAlive.Kill(DamageResponse)`. The engine fills
  `DamageResponse.HitBodyPart` in `damageEntityLocal` and calls `Kill` once the blow is
  fatal, so that one hook sees both the body part and the attacker. It fires only when the
  head bit is set and the damage source is the local player.
- **Sound** - the `.wav` files in `Resources/` (and your custom file) are parsed by the DLL
  (RIFF chunks) into an `AudioClip` via `AudioClip.Create` + `SetData`, then played through
  a 2D `AudioSource`. No `.unity3d` bundle and no Unity Editor involved. The game's master
  volume applies automatically because 7DTD drives `AudioListener.volume`.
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

**Sound**: the shipped `.wav` files are converted from the sources in `src/audio/`:

```
ffmpeg -y -i src/audio/BOOM_HEADSHOT.mp3 -acodec pcm_s16le -ar 44100 -ac 1 \
       BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav
ffmpeg -y -i src/audio/BOOM_HEADSHOT_FEMALE.mp3 -acodec pcm_s16le -ar 44100 -ac 1 \
       BOOMHEADSHOT/Resources/BOOM_HEADSHOT_FEMALE.wav
```

**Localization**: `python src/audio/gen_localization.py` regenerates
`BOOMHEADSHOT/Config/Localization.csv` with correct RFC-CSV quoting.

## AI-generated content

Both voice lines were generated with **ElevenLabs** text-to-speech, from voices designed by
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
