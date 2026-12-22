# Core: the small physics core (see DISENO.md)

Only what the design lists goes in, and each stage is tried by the user before the next. Stage 1 (grid, brush, web Box2D) and stage 2 (player and displacement) stage 3 (wooden bodies) and stage 4 (fire, lava, smoke, steam) are done; stage 4 is waiting for the user's try.

- `Assets/Scripts/Sim/`: the simulation, plain C# with nothing from Unity. `Materials.cs` (one row per material), `Cells.cs` (the grid), `Heat.cs` (fire, smoke, steam, lava), `Reactions.cs` (acid, ice, molten metal, explosions), `Player.cs` (the player), `Shape.cs` (the pixel drawing of a rigid body). `Cells.MakeRoom` is the displacement rule that the player and the bodies share.
- `Assets/Scripts/App.cs`: window, input, drawing. `Bodies.cs`: the wooden rigid bodies and Box2D. `SelfTest.cs`: the checks.
- Build: `Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod Build.Windows` (or `-buildTarget WebGL ... Build.Web`).
- Test: `Build\Core.exe --self-test Logs\test.json` (every check `passed: true`; a picture lands beside it).
- The simulation alone can be iterated much faster in a console project that compiles `Assets/Scripts/Sim/*.cs`.
