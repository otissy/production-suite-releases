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

That's it -- one program, no per-plugin steps. Running it again later checks
for anything newer and updates only what's changed; plugins already up to
date are left alone and reported as such.

If OBS is open when you run it, it will tell you to close OBS and stop right
there, without downloading or changing anything. This is intentional: it
either updates everything or touches nothing, never something in between.

## What it does and doesn't do

- It installs all seven plugins to the folder OBS looks in for them. You
  don't need to move any files yourself or know where that folder is.
- One of the seven, **CasterView**, also needs a separate, third-party OBS
  plugin called "Source Clone" already installed -- this installer places
  CasterView's own file and **installs Source Clone too if it isn't already
  present** (fetched fresh from that plugin's own GitHub releases each run).
- Another of the seven, **Stinger Editor**, needs two more third-party OBS
  plugins to actually animate/drive a transition -- "Move" and "Scene as
  Transition." **These two are not auto-installed yet** -- get them from
  their own GitHub releases if you plan to use Stinger Editor's
  animation/export features. Stinger Editor itself still installs fine
  either way; it just won't be able to do much without them.
- It does not run in the background and does not check for updates on its
  own. It only ever does anything when you run it yourself.
- It does not need -- and never asks for -- any login, password, or account
  access. It downloads publicly published files, the same as clicking a
  download link in a browser.

## If something goes wrong

- **"OBS is currently running"** -- close OBS, then run the installer again.
- **A plugin shows "FAILED"** -- everything else still installed normally;
  just run the installer again afterward, it'll retry only what failed.
  If it keeps failing, something is worth reporting rather than retrying
  forever.
- **Nothing seems to have changed** -- if every plugin says "already up to
  date," you already have the latest version. That's the expected result on
  a repeat run when nothing's changed.

See [CHANGELOG.md](CHANGELOG.md) for what's changed release to release.
