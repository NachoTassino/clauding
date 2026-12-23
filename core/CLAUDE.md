# Core: the small physics core (see DISENO.md)

Only what the design lists goes in, and each stage is tried by the user before the next. All four stages are done and tried. Since then: a world of 854 x 484 with a player of 16 x 30, and more materials with their reactions (table in DISENO.md).

- `Assets/Scripts/Sim/`: the simulation, plain C# with nothing from Unity. `Materials.cs` (one row per material), `Cells.cs` (the grid), `Levels.cs` (communicating vessels: which liquid is joined with which, and how it levels), `Heat.cs` (fire, smoke, steam, lava), `Reactions.cs` (acid, ice, molten metal and glass, salt, sodium, cement, explosions), `Energies.cs` (electricity, crystal, cold, magnetism), `Player.cs` (the player), `Shape.cs` (the pixel drawing of a rigid body). `Cells.MakeRoom` is the displacement rule that the player and the bodies share.
- `Assets/Scripts/App.cs`: window, input, drawing. `Bodies.cs`: the objects (rigid bodies of any solid) and Box2D. `Glow.cs`: the light, laid over the picture. `Toolbar.cs`: the bar of materials and tools; a new row in `Materials.cs` gets its button by itself. `SelfTest.cs`: the checks; `MaterialTest.cs`: those of the newer materials, without Unity (every pair of materials, every liquid on every other), so a console project runs them in seconds.
- Build: `Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod Build.Windows` (or `-buildTarget WebGL ... Build.Web`).
- Test: `Build\Core.exe --self-test Logs\test.json` (every check `passed: true`; a picture lands beside it).
- The simulation alone can be iterated much faster in a console project that compiles `Assets/Scripts/Sim/*.cs`.
