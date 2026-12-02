# Pak Eagle

Offline first-person shooter set in a Pakistani village outskirt: sun-baked
streets, mud-plaster houses, scrub and dead trees at the village edge.
Built entirely in code with Godot 4. **No internet required. No account required.**

## Install (Android)

1. Uninstall the old **Pak Village FPS** demo if it's still on your phone —
   Pak Eagle uses its own package (`com.pakeagle.fps`).
2. On GitHub: **Actions → Build Pak Eagle APK (Godot)** → latest green run →
   download the **PakEagle-apk** artifact → `PakEagle.apk`.
3. Copy to your phone and install ("Install from unknown sources" must be allowed).

## Controls

- **Left thumb** — move (virtual joystick)
- **Right side drag** — look
- **Red FIRE** (bottom right) — shoot
- **Blue button** — reload
- **Tap** — respawn after death
- Desktop: WASD move, mouse look, click fire, R reload, Shift run, Esc release mouse

## Features

- Real physics: shootable/pushable supply crates, ejecting shell casings,
  impact debris, enemy knockback, weapon recoil.
- ACES-tonemapped sun + sky lighting, warm fog, photoreal-style ground and
  plaster textures.
- CC0 animated soldiers (24 animation clips: idle/walk/run/death/fire).
- Optimized: ETC2/ASTC textures, 1024 shadow map, 60 FPS cap, capped enemy count.

## Status & honest limits

This is a fast-moving prototype. The weapons, enemy animation and nature packs
are **stylized low-poly CC0 placeholders** (Quaternius). They are not, and
cannot become, photorealistic. The ground/plaster textures are AI-generated.
True "realistic" graphics need realistic PBR assets (soldiers in Pakistani
uniforms, weapons, buildings, vehicles), which must come from the shared
Drive or from asset packs you provide. See the roadmap below.

## On-device acceptance checklist

- [ ] World renders (not a black screen) with the new color-ambient lighting
- [ ] Smooth 60 FPS on your phone
- [ ] Enemies chase, fight, die, drop
- [ ] Crates fly apart when shot
- [ ] Shell casings eject from the gun

If anything fails, tell me your phone model, Android version, and what you
see on screen.

## Asset credits

- Ultimate Stylized Nature / Ultimate Gun Pack / Ultimate Modular Women —
  Quaternius, CC0 1.0 (Public Domain). See `assets/licenses/Quaternius_CC0.txt`.
- Ground and plaster textures — AI-generated for this project.
- Everything else (code) — this repository.

## Roadmap

- Realistic PBR weapon/soldier/building packs from the user's Drive
- Pakistani flag/eagle icon (in progress), muzzle-flash sprite, hit markers
- Sound effects (real gunshots), background ambience (azaan, street sounds)
- More maps: old city (Lahore), mountain pass, check-post, market
