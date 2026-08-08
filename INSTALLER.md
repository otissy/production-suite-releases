# Installing and updating the OBS plugins

This explains how to install or update the plugins using one program.

## Running the installer

1. Close OBS if it's open.
2. Download `production-suite-installer.exe` from this repo's
   [Releases page](../../releases).
3. Double-click it, or run it from a terminal. It doesn't need anything
   installed first.
4. Wait for it to finish. It prints a line for each plugin as it goes, and a
   summary at the end.
5. Open OBS again.

That's it — one program, no per-plugin steps. Running it again later checks
for anything newer and updates only what's changed; plugins already up to
date are left alone and reported as such.

If OBS is open when you run it, it will tell you to close OBS and stop right
there, without downloading or changing anything. This is intentional: it
either updates everything or touches nothing, never something in between.

## What it does and doesn't do

- It installs all six plugins to the folder OBS looks in for them. You don't
  need to move any files yourself or know where that folder is.
- One of the six, **CasterView**, also needs a separate, third-party OBS
  plugin called "Source Clone" already installed — this installer places
  CasterView's own file but cannot install or check for Source Clone (that's
  someone else's plugin, distributed separately). If it isn't installed,
  CasterView will sit there doing nothing, and the installer will tell you
  this every time it installs or updates CasterView, so it's never a silent
  gap.
- It does not run in the background and does not check for updates on its
  own. It only ever does anything when you run it yourself.
- It does not need — and never asks for — any login, password, or account
  access. It downloads publicly published files, the same as clicking a
  download link in a browser.

## If something goes wrong

- **"OBS is currently running"** — close OBS, then run the installer again.
- **A plugin shows "FAILED"** — everything else still installed normally;
  just run the installer again afterward, it'll retry only what failed.
  If it keeps failing, something is worth reporting rather than retrying
  forever.
- **Nothing seems to have changed** — if every plugin says "already up to
  date," you already have the latest version. That's the expected result on
  a repeat run when nothing's changed.
