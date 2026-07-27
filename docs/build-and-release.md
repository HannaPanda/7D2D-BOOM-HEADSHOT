# Build and release

## DLL

`src/dll/BoomHeadshot.csproj` references the game's `Assembly-CSharp.dll`,
`LogLibrary.dll`, `0Harmony.dll`, `UnityEngine.CoreModule.dll` and
`UnityEngine.AudioModule.dll` by absolute path
(`C:\Steam\steamapps\common\7 Days To Die\…`), so it only builds on a machine with that
install.

```
cd src/dll
DOTNET_ROLL_FORWARD=LatestMajor dotnet build -c Release -o out
```

Copy `out/BoomHeadshot.dll` into `BOOMHEADSHOT/` and into the live MO2 deployment at
`C:\Modlists\Smorgasbord\mods\BOOM HEADSHOT\BOOMHEADSHOT\`. **Close 7DTD first**, a running
game holds a lock on the file.

A clean build proves the API usage against the real game assemblies. It proves nothing about
runtime behavior: check `%APPDATA%\7DaysToDie\logs\output_log_client__*.txt` for
`[BOOM HEADSHOT]`, which reports the mod path, whether Gears was found, and the decoded clip
format.

## Sound

The shipped `BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav` is converted from
`src/audio/BOOM_HEADSHOT.mp3`:

```
ffmpeg -y -i src/audio/BOOM_HEADSHOT.mp3 -acodec pcm_s16le -ar 44100 -ac 1 \
       BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav
```

Any PCM wav works: the parser handles 8/16/24-bit integer and 32-bit float, mono or stereo,
at any sample rate. Uncompressed audio is the point - it removes the Unity Editor from the
build chain entirely (see `docs/architecture/mechanisms.md`). At 44.1 kHz mono, one second
is roughly 88 KB, so keep the clip short.

## Localization

```
python src/audio/gen_localization.py
```

Rewrites `BOOMHEADSHOT/Config/Localization.csv` from the table in the script, with correct
RFC-CSV quoting. Add or change strings in the script, never in the CSV.

## Release

CI (`.github/workflows/release.yml`) packages and publishes on a version tag:

1. Bump `<Version>` in `BOOMHEADSHOT/ModInfo.xml`, update `CHANGELOG.md`.
2. `git tag vX.Y.Z && git push origin vX.Y.Z`.
3. The workflow validates every XML, checks the installable structure (ModInfo, DLL, wav
   present; no `meta.ini`), zips `BOOMHEADSHOT` with the mod folder at the zip root, and
   publishes a GitHub Release with the zip attached.

CI cannot build the DLL (no game install on the runner), so `BOOMHEADSHOT/BoomHeadshot.dll`
and the `.wav` stay committed. Removing them would produce an incomplete release zip.

## Nexus Mods

The first upload is **manual**: the Nexus v3 Upload API has no endpoint that creates a mod
page, so the page and its first file entry have to be made on the website once.

Mod page checklist:

- Requirements: none hard. Mention **Gears** (mod 4017) as optional for the settings menu.
- Tick **"contains a DLL"** and state that **EasyAntiCheat must be off**.
- Disclose the **AI-generated audio** (ElevenLabs, paid plan, voice designed by tags rather
  than cloned) and the AI-assisted code, as `nexus/description.bbcode` already does.
- Description: paste `nexus/description.bbcode` into the **BBCode** view of the editor, not
  the rich-text view, after replacing the `%%IMG_*%%` placeholders (see `nexus/README.md`).

Afterwards, set these in **Settings → Secrets and variables → Actions** to automate updates:

| Kind | Name | Value |
|---|---|---|
| Secret | `NEXUSMODS_API_KEY` | personal API key from the Nexus account settings |
| Variable | `NEXUSMODS_FILE_ID` | mod page → Files tab → "API Info" on the file entry |

Every tag then pushes a new version through
[`Nexus-Mods/upload-action`](https://github.com/Nexus-Mods/upload-action). The tag becomes
the Nexus version with the leading `v` stripped. The step is skipped while
`NEXUSMODS_FILE_ID` is unset, so tagging is safe before the mod page exists.
