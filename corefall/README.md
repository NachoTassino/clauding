# Corefall

An original 2D side-view space game inspired by the way Noita plays: jet around, load spells into wands, use a world that burns, flows and blows apart pixel by pixel, and you only get one life. Its name, art, sounds and levels are its own.

The look follows the NULLSPEED moodboard. The world is simulated as flat cells (about 0.067 m) and drawn by shaders (`Assets/Resources/Terrain*`) as solid rock with relief and side faces, soft shadows, reflections, flowing liquids and light in the air. Frame rate has only been measured on an RTX 3080 Ti. The runner, creatures and props are the rigged 3D models, shown in three-quarter side view.

The mood is lonely and uneasy: muted lighting, a dark ambient score, and now and then a sound from somewhere out in the dark. All audio is synthesised in `Assets/Scripts/Sound.cs`.

Run `Build/Game.exe`. The earlier third-person 3D version is kept at `Backup3D/Build/Game.exe`.

A / D move, W or Space jump and jet, S crouch, mouse aim, left click fire, right click throw flask, F kick, E use, Tab inventory, 1-8 or wheel switch, Esc pause, F1 debug panel (jump to any layer and map kind, or to the safe deck). Point the mouse at anything to see its name in the bottom left corner.

Numbers: `MECHANICS.md`. Options: `--screenshot file.png`, `--self-test file.json`.
