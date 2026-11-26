# Nexus mod page assets

`description.bbcode` is the source of truth for the Nexus Mods description. Edit it here;
every release tag sends it to the mod page through the v3 API (see
`docs/build-and-release.md`), so an edit made on the website is overwritten by the next tag.
Pasting by hand is only needed while the Nexus automation is switched off. The rich-text
editor converts the BBCode correctly on paste, so no mode switch is needed.

The **Changelog** band at the end is hand-maintained and belongs to every release: add the
new version before tagging, player-visible changes only, and keep the latest one or two
versions (the full history is linked).

## Images

Same setup as the Adamant repo: the description **hotlinks the screenshots straight out of
this repo**, so a new one is a commit and not a round trip through the Nexus Images tab:

```
https://raw.githubusercontent.com/HannaPanda/7D2D-BOOM-HEADSHOT/refs/heads/main/nexus/images/<file>
```

| File | What it shows |
|---|---|
| `HeadshotHero.jpg` | Title card: the shot lined up on a zombie, bullet hole through the wordmark. The thumbnail people judge the mod by. A sound mod has nothing to photograph, so it sells the moment instead of the feature. |
| `HeadshotOptions.jpg` | The Gears settings page with all four options visible, including the Voice selector. This is the actual selling point over a hardcoded sound mod, and it proves Gears support at a glance. Chance reads 100 because the shot was taken during the video recording - the caption says so, otherwise it contradicts the "10% by default" line above it. |

**To swap an image:** drop the new file in `nexus/images/` under the same name, commit, push.
The description needs no edit and the mod page updates on its next load.

- **JPEG, max 1600 px wide, `-q:v 3`:**
  ```
  ffmpeg -y -i in.png -vf "scale='min(1600,iw)':-2" -q:v 3 out.jpg
  ```
  The 1080p PNG originals are ~2.2-2.5 MB each; converted the pair is ~550 KB.
- **Keep the filenames stable.** They are baked into the description; renaming one silently
  breaks a live mod page.
- **Push before pasting the description.** The URLs resolve only once `nexus/images/` is on
  GitHub.
- **Still upload the screenshots to the Images tab as well.** The gallery, the thumbnail and
  the search preview come from there, not from the description.

## Video

The description embeds the demo with `[youtube]H2DeWbkMPXw[/youtube]`
(<https://www.youtube.com/watch?v=H2DeWbkMPXw>). For an audio mod this is worth more than
both screenshots put together - it is the only asset that actually conveys the sounds.

**Check it in the Nexus preview before saving.** The exact tag set Nexus accepts is not
publicly documented, and `[youtube]` is the one tag in this file that is not plain BBCode. If
it does not render, replace that block with a plain `[url=https://www.youtube.com/watch?v=H2DeWbkMPXw]…[/url]`
line and add the video to the mod page's **Videos** tab instead.

## Notes

- Nexus renders on a **dark** background. The accent colour `#ff8a50` is a warm orange
  picked to stay readable there; pure red (`#ff0000`) vibrates against dark grey and reads
  as an error message.
- The `━` separator lines are plain Unicode box-drawing characters, not a BBCode tag, so
  they render everywhere. Nexus has no reliable horizontal-rule tag.
- The `▸` in the settings path is likewise a plain character.
- Tags used: `size, b, i, color, center, url, img, list, list=1, quote`. All standard, but
  **use the Nexus preview before saving**: the exact tag support is not publicly documented.
- Keep this file in sync when defaults or settings change. It duplicates numbers from
  `BOOMHEADSHOT/ModSettings.xml` and `src/dll/BoomHeadshot.cs` on purpose, since the mod
  page cannot read them.

## Audio provenance

Settled, recorded here so it does not have to be re-derived:

- Both clips are **ElevenLabs** output, generated on a **paid plan**, which covers commercial
  use and redistribution of the generated audio. Attribution to ElevenLabs is a free-tier
  requirement and does not apply.
- The voices were **designed from tags**, not cloned from a recording, so they are not a
  likeness of any person and in particular not of FPSDoug.
- **The "send me voice ideas" offer in the description is bounded on purpose.** Generating a
  new designed voice costs nothing but time; cloning a real person's voice is a different
  thing entirely (consent, likeness rights, and ElevenLabs' own Voice Cloning terms all
  apply), so the answer to that request is the Custom option, not a shipped file. Keep that
  distinction in the wording if the section is ever rewritten.
- "Boom headshot" is credited to *Pure Pwnage* in the description as an homage. That is
  courtesy, not a licensing obligation: a short catchphrase carries no protection on its
  own, and the delivery here is an independent generated voice.
