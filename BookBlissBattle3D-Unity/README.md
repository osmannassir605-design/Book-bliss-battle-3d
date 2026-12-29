# Book Bliss Battle 3D — Unity / C#

The 3D game rebuilt as a complete Unity project in C#. The 2D version is dropped.
English only. No music (short generated sound effects only). Tuned for mid-range phones.

## What is in the game

- 3D arena shooter with jetpack flight, twin-stick touch controls, and keyboard/mouse for editor testing.
- 4 maps: Green Valley, Snow Cabin, Desert Fort, Neon Rooftops.
- 4 modes: Deathmatch, Team Deathmatch, Capture the Flag, Survival waves.
- 1–9 bots with line-of-sight hunting, strafing, jetpack pursuit and grenades.
- 6 weapons: Pistol, AK-47, M4, Shotgun, Sniper, SMG — pickups, reload, recoil, muzzle flash.
- Realistic grip: rear hand on the grip, support hand under the handguard; bullets leave the muzzle.
- Swept bullets: fast shots stop on ground, barriers and platforms and never pass through cover.
- Grenades with a real arc, bounce, roll, fuse, and blast damage blocked by cover.
- Health, armor, grenade and jetpack-fuel pickups; respawn; kill feed; results table.
- Graphics Low / Medium / High (effects only, never gameplay) for weaker phones.
- Landscape, 60 FPS target, no imported assets and no package downloads needed to open.

## Open and play

1. Install **Unity 2022.3 LTS** (2022.3.40f1 or any newer 2022.3.x) from Unity Hub.
2. In Unity Hub choose **Open** and select this folder (`BookBlissBattle3D-Unity`).
3. Open `Assets/Scenes/Main.unity` and press **Play**.
4. Controls in the editor: A/D move, W or Space jetpack, mouse aim + click fire,
   G grenade, R reload, Q switch weapon. On a phone: left stick moves and
   pushing it up flies; right stick aims and fires.

## Build the APK

1. In Unity Hub, add **Android Build Support** (with Android SDK, NDK and OpenJDK)
   to your Unity 2022.3 install.
2. Open the project, then use the menu **Build > Android APK**.
3. The APK is written to `Builds/BookBlissBattle3D.apk`
   (package `com.bookbliss.battle3d`, ARM64, minimum Android API 24).
4. Copy the APK to the phone and install it.

Command line alternative:

```
Unity -batchmode -quit -projectPath . -executeMethod BookBlissBattle3D.EditorTools.BuildAndroid.BuildFromCommandLine
```

## Project layout

- `Assets/Scenes/Main.unity` — the only scene; everything is built by code at startup.
- `Assets/Scripts/GameManager.cs` — menu, maps, match flow, HUD, flags, quality.
- `Assets/Scripts/Combatant.cs` — soldier motor, jetpack, weapons, health, respawn.
- `Assets/Scripts/Controllers.cs` — twin-stick player input and bot AI.
- `Assets/Scripts/CharacterFactory.cs` — procedural 3D soldier with two-hand grip.
- `Assets/Scripts/Projectiles.cs` — swept bullets, grenades, pickups.
- `Assets/Scripts/Effects.cs` — particles and synthesized sound effects (no music).
- `Assets/Editor/BuildAndroid.cs` — one-click APK build.

## AI design prompts (art replacement)

The shipped models are clean primitives so the project plays immediately with no
downloads. To upgrade the art, generate assets with an AI image/model tool using
these prompts, then swap the parts inside `CharacterFactory` and `GameManager.BuildWorld`:

- Soldier: "Stylized low-poly 3D soldier character, side-view arena shooter,
  helmet, tactical vest, jetpack with twin tanks, holding an assault rifle with
  both hands, clean game-ready model, T-pose, plain background."
- Map: "Stylized low-poly 3D arena map, floating platforms, crates, barriers,
  small houses and trees in the background, bright daylight, mobile game level."
- Icon: "Mobile game icon, cartoon soldier with jetpack firing a rifle,
  bold colors, no text, square composition."

## Notes

- Multiplayer is bots in this build. Online/local Wi-Fi play is the next step
  (for example Unity Netcode or Mirror) and is not claimed as included.
- If Unity asks to upgrade the project, accept; the code uses only stable
  Unity 2022.3 APIs and built-in modules.

## Publish a direct play link (Unity Play, free)

1. In Unity Hub, add **WebGL Build Support** to your Unity 2022.3 install.
2. Open the project and use the menu **Build > WebGL (Unity Play)**.
   The build is written to `Builds/WebGL`.
3. Zip the `Builds/WebGL` folder.
4. Go to the Unity Play upload page, sign in with your Unity account,
   upload the zip, set title/description/visibility, and save.
   You get a direct link anyone can open and play in the browser.

## Open this project from GitHub in Unity Hub

Unity Hub > **Add** dropdown > **Add from repository** > provider **GitHub** >
select `osmannassir605-design/Book-bliss-battle-3d`, branch `main`, then choose
the `BookBlissBattle3D-Unity` project and a local folder > **Add project**.
