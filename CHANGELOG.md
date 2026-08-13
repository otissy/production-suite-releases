# Changelog

High-level summary of what changed in each release. For full technical
detail, see each release's own notes on the [Releases page](../../releases).

## v0.2.5
- Fixed a real crash that could happen when closing OBS with Stinger Editor
  or the delay/cuttable-stream plugin loaded.
- Stinger Editor: newly added layers now show up immediately in the
  animation timeline; the on-screen selection box now follows a rotated
  layer correctly; double-clicking a source opens its properties.

## v0.2.0 - v0.2.4
- Added **Stinger Editor** -- a new plugin for building layered, animated
  scene transitions (add sources as layers, animate them with keyframes and
  easing curves, duplicate motion across a grid, export as a video file or
  a live scene transition).
- Sidechain ducking added to the audio bus plugin (casters duck the game
  automatically).
- Track monitor: a single device can now monitor more than one track at
  once.
- CasterView: fixed a scene-detection gap with Aitum canvases, a clipping
  issue with its preview clones, and a dock-resize issue; its output scene
  items are now locked in place.
- Delay/cuttable-stream plugin: now controllable from OBS's own normal
  Start/Stop Streaming button, and requires an explicit confirmation before
  actually starting a live stream through it.
- The installer now also auto-installs the third-party "Source Clone"
  plugin CasterView depends on, if it's missing.

## v0.1.0 - v0.1.2
- First public releases: obs-replace, obs-audio-bus, obs-track-monitor,
  obs-delay-cut, obs-auto-color, and CasterView.
- Added the self-contained installer (`production-suite-installer.exe`)
  and a manual-install option for anyone who'd rather not run a downloaded
  program.
