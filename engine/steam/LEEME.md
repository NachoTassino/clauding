# Subir a Steam

Todo esto se hace con tu cuenta de Steamworks; ningún programa de acá guarda ni pide tu contraseña.

## Una vez
1. En Steamworks, crear la aplicación. Una **demo** y un **acceso anticipado** son dos cosas distintas para Steam: la demo es gratis, tiene su propio AppID y cuelga del juego; el acceso anticipado es el juego mismo, en venta o gratis, con su cuestionario. Sirve el mismo paquete para las dos.
2. Bajar el SDK de Steamworks (pide iniciar sesión) y tener a mano `sdk\tools\ContentBuilder\builder\steamcmd.exe`.
3. En `app_build.vdf`, cambiar `APPID` y `DEPOTID` por los números que dio Steamworks.
4. En la página de la aplicación:
   - **Instalación > Opciones de lanzamiento**: ejecutable `Corefall.exe`, sistema Windows, 64 bits.
   - **Instalación > Redistribuibles**: ninguno. El .NET va adentro.
   - **Steam Cloud > Auto-Cloud**: raíz `WinAppDataLocal`, subcarpeta `Corefall`, patrón `partida.sav`, sin subcarpetas. Las opciones no se sincronizan: son de cada computadora.
   - Requisitos: Windows 10 de 64 bits. Los demás, después de probar en otras máquinas.

## Cada versión
1. Cambiar el número en `src/Game.cs` (`Version`) y en `engine.csproj` (`Version`).
2. `Tools\test.ps1` y `Tools\publish.ps1`: lo que se sube queda en `Release\Corefall`, ya probado.
3. `steamcmd +login TU_USUARIO +run_app_build "C:\claudio-corefall\engine\steam\app_build.vdf" +quit`
4. En Steamworks > Compilaciones, ponerla primero en una rama de prueba (`beta`), probarla desde Steam, y recién entonces en la principal.

## Lo que no está
La API de Steam (logros, estadísticas): necesita el AppID y el SDK. El juego funciona sin ella, y el guardado en la nube tampoco la pide.

Si cambia el nombre del juego: `Name` en `src/Game.cs`, `AssemblyName` y `Product` en `engine.csproj`, y la subcarpeta de Auto-Cloud. Hacerlo antes de publicar, porque de él sale la carpeta de las partidas.
