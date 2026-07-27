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

## Before publishing

Two things to settle that are not technical:

- **The audio.** The clip is ElevenLabs output. Whether it may be redistributed inside a
  free public mod depends on the plan it was generated under and on the terms attached to
  the specific voice. Worth confirming before upload rather than after a takedown.
- **The catchphrase.** "Boom headshot" comes from *Pure Pwnage* (FPSDoug, 2004). The
  description credits it as an homage. If the voice was deliberately modelled on that
  performance, that is a stronger claim than a generic line and deserves a second look.

Neither blocks a private or personal release; both matter for a public Nexus page.
