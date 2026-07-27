# Nexus mod page assets

`description.bbcode` is the source of truth for the Nexus Mods description. Edit it here,
then paste it into the mod page's description field (the Nexus editor has a **BBCode**
toggle - paste into that, not the rich-text view, or the tags get escaped).

## Image placeholders

The file contains two `%%IMG_*%%` placeholders. Nexus cannot host an image from a
description alone, it has to exist in the mod page's **Images** tab first:

1. Mod page → **Images** → upload the screenshot.
2. Open the uploaded image, copy its **direct image URL**
   (`https://staticdelivery.nexusmods.com/mods/.../images/....jpg`).
3. Replace the placeholder with that URL.

| Placeholder | What to shoot |
|---|---|
| `%%IMG_HERO%%` | The thumbnail people judge the mod by. A zombie head mid-explosion at point-blank range, or the crosshair on a head with the shot about to land. Sound mods are hard to screenshot, so sell the moment, not the feature. |
| `%%IMG_SETTINGS%%` | The Gears settings page with the three options visible. This is the actual selling point over a hardcoded sound mod, and it proves Gears support at a glance. |

A short **video or GIF** is worth more than either image here: this is an audio mod, and no
screenshot conveys a sound. If you record one, put it in the Videos tab and it becomes the
page's strongest asset.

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

- The clip is **ElevenLabs** output, generated on a **paid plan**, which covers commercial
  use and redistribution of the generated audio. Attribution to ElevenLabs is a free-tier
  requirement and does not apply.
- The voice was **designed from tags**, not cloned from a recording, so it is not a
  likeness of any person and in particular not of FPSDoug.
- "Boom headshot" is credited to *Pure Pwnage* in the description as an homage. That is
  courtesy, not a licensing obligation: a short catchphrase carries no protection on its
  own, and the delivery here is an independent generated voice.
