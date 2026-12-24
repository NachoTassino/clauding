# Our own engine

C# on .NET 10, with SDL3 (window, keys, mouse, picture; later, sound) and Box2D.NET (a port of Box2D v3 to C#). Decided on 2026-12-24, for speed and full control; the game will be published, so nothing experimental.

**The game's code is not here**: `engine.csproj` compiles `../core/Assets/Scripts` as it is, the same files the Unity build uses, so a fix there is for both. `src/` is what stands where Unity stood, with the names of Unity that the game uses and no more:

- `Numbers.cs`: vectors, colours, turns, dice, `Mathf`. `Physics.cs`: `Unity.U2D.Physics` over Box2D.NET.
- `Screen.cs`: pictures, `GUI`, words (Windows draws the letters, once each, and they are kept). `Model.cs`: bones, skin and the camera that draws the astronaut, on the processor.
- `Sdl.cs`: what is used of SDL3. `Program.cs`: the window, the round of a frame, the keys. `Trial.cs`: `--try-input`.

Something of Unity used by the game for the first time does not compile here until it is added: that is the sign to add it.

- Build: `Tools/build.ps1` (some two seconds). The result: `bin/Release/net10.0/Core.exe`.
- All the tests, on this engine: `../core/Tools/test.ps1 -engine`. Keys and mouse through the real queue, with the window hidden: `Core.exe --try-input -logFile Logs/try.log`. A picture, also hidden: `Core.exe -screen-width 1720 -screen-height 980 --self-test Logs/shot.json --sections Picture`.
- `lib/`: SDL3 3.4.22 (official, zlib licence) and Box2D.NET 3.1.654 (NuGet, MIT), with their licences.
