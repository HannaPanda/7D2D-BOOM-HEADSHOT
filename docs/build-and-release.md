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
`C:\Modlists\Smorgasbord-3.4\mods\[NoDelete]BOOM HEADSHOT\BOOMHEADSHOT\`. **Close 7DTD first**, a running
game holds a lock on the file.

A clean build proves the API usage against the real game assemblies. It proves nothing about
runtime behavior: check `%APPDATA%\7DaysToDie\logs\output_log_client__*.txt` for
`[BOOM HEADSHOT]`, which reports the mod path, whether Gears was found, and the decoded clip
format.

## Sound

The two shipped clips in `BOOMHEADSHOT/Resources/` are converted from the sources in
`src/audio/`:

```
ffmpeg -y -i src/audio/BOOM_HEADSHOT.mp3 -acodec pcm_s16le -ar 44100 -ac 1 \
       BOOMHEADSHOT/Resources/BOOM_HEADSHOT.wav
ffmpeg -y -i src/audio/BOOM_HEADSHOT_FEMALE.mp3 -acodec pcm_s16le -ar 44100 -ac 1 \
       BOOMHEADSHOT/Resources/BOOM_HEADSHOT_FEMALE.wav
```

Any PCM wav works: the parser handles 8/16/24-bit integer and 32-bit float, 1-8 channels,
4-192 kHz. Uncompressed audio is the point - it removes the Unity Editor from the build
chain entirely (see `docs/architecture/mechanisms.md`). At 44.1 kHz mono, one second is
roughly 88 KB, so keep the clips short.

### Testing the custom voice

Custom files live in `%APPDATA%\7DaysToDie\BOOMHEADSHOT\` and each is re-read when its size
or timestamp changes, so error paths can be exercised in one session without restarting -
swap a file, land a headshot, read the popup and the log. Worth walking at least: one valid
wav, several valid wavs (the pick must change between headshots), an `.mp3` next to working
wavs (must be named in the log, everything else keeps playing), an empty folder, an `.mp3`
renamed to `.wav`, a compressed wav (`ffmpeg -acodec adpcm_ms`), and a truncated file
(`head -c 200`). One broken file next to a good one must skip, not silence: the good file
should still play and only the log should mention the bad one.

⚠ **The test bench uses a different folder.** Every version there is launched with
`-UserDataFolder=E:\Games\_TestUserData\<version>[-gui]`, so the drop folder is
`…\_TestUserData\<version>[-gui]\BOOMHEADSHOT`, *not* `%APPDATA%`. Copy the test sounds there
before a GUI run, or the mod correctly reports an empty folder and falls back to male. The
startup log line names the resolved path - read it rather than assuming.

The headless smoke test does **not** exercise any of this: nothing dies, so
`Boom.GetCustomClip` never runs. Custom-sound behaviour is GUI-only territory.

## Localization

```
python src/audio/gen_localization.py
```

Rewrites `BOOMHEADSHOT/Config/Localization.csv` from the table in the script, with correct
RFC-CSV quoting. Add or change strings in the script, never in the CSV.

## Release

CI (`.github/workflows/release.yml`) packages and publishes on a version tag:

0. **Re-run the smoke matrix if `BoomHeadshot.dll` changed since the last run.** The tested
   version list in `README.md`, `CHANGELOG.md`, the release body and
   `nexus/description.bbcode` is only valid for the exact DLL it was run against - a Harmony
   patch whose target signature moved is the one thing that breaks silently on a new game
   build. Pure text or `.wav` changes do not invalidate it.
1. Bump `<Version>` in `BOOMHEADSHOT/ModInfo.xml`, update `CHANGELOG.md`, the tested
   version in `README.md` and the release body, and the hand-maintained **Changelog** band
   in `nexus/description.bbcode` (player-facing, latest one or two versions; it is *not*
   generated from `CHANGELOG.md`).
2. `git tag vX.Y.Z && git push origin vX.Y.Z`.
3. The workflow validates every XML, checks the installable structure (ModInfo, DLL, wav
   present; no `meta.ini`), zips `BOOMHEADSHOT` with the mod folder at the zip root, and
   publishes a GitHub Release with the zip attached. With the Nexus variable set it then
   uploads the zip, appends this version's `CHANGELOG.md` bullets to the Nexus Changelogs
   tab, and replaces the mod page description with `nexus/description.bbcode`.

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
- Description: paste `nexus/description.bbcode` into the editor (the rich-text view
  converts the BBCode correctly; later tags update it automatically). The screenshots are hotlinked out of `nexus/images/` in this repo, so
  **push before pasting** or they render broken; the `[youtube]` embed needs a look in the
  Nexus preview. Details in `nexus/README.md`.
- Also upload the screenshots to the **Images** tab and the demo to the **Videos** tab - the
  gallery and thumbnail come from those, not from the description body.

Afterwards, set these in **Settings → Secrets and variables → Actions** to automate updates:

| Kind | Name | Value |
|---|---|---|
| Secret | `NEXUSMODS_API_KEY` | personal API key from the Nexus account settings |
| Variable | `NEXUSMODS_FILE_ID` | mod page → Files tab → "API Info" on the file entry |

Every tag then pushes a new version through
[`Nexus-Mods/upload-action`](https://github.com/Nexus-Mods/upload-action). The tag becomes
the Nexus version with the leading `v` stripped. The step is skipped while
`NEXUSMODS_FILE_ID` is unset, so tagging is safe before the mod page exists.

Two more things happen on the same tag, both keyed to the mod UID in the workflow's
`NEXUS_MOD_UID` (the v3 API wants the UID, not the number in the page URL):

- **Changelogs tab**: the bullets of this version's `CHANGELOG.md` section, one entry per
  bullet, Markdown stripped. The endpoint only appends, so re-running a tag posts the lines
  twice. Write those bullets for players - they are what the tab shows.
- **Description**: `nexus/description.bbcode` is sent as is through the v3 `PATCH
  /mods/{uid}` endpoint (marked Experimental by Nexus). The repo file is therefore the only
  place the description is edited; a change made on the website is overwritten by the next
  tag. Images are hotlinked from `main`, so they must be pushed before the tag.
