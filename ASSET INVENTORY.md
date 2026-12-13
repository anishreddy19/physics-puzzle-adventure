# Asset credits and GameObject inventory

ChatGPT assisted with customizing C# scripts and building GameObjects from Unity primitives. The project files are the source for that work. [OpenAI ChatGPT](https://chatgpt.com/)

The Assets folder contains no imported model or audio files. Its single PNG is the Unity URP template icon. [Template icon](Assets/TutorialInfo/Icons/URP.png)

## Saved GameObjects

The CSV lists 2551 objects across the seven build scenes. It gives each object's scene, ID, name, serialized active flag, and attached scripts. [Open complete GameObject inventory](GameObjects.csv)

- [Assets/Scenes/LevelSelect.unity](Assets/Scenes/LevelSelect.unity) · 0 saved objects
- [Assets/Level1/Scenes/Gauntlet.unity](Assets/Level1/Scenes/Gauntlet.unity) · 172 saved objects
- [Assets/Scenes/level_2_updated.unity](Assets/Scenes/level_2_updated.unity) · 252 saved objects
- [Assets/Level3/Scenes/Level3.unity](Assets/Level3/Scenes/Level3.unity) · 571 saved objects
- [Assets/Level4/Scenes/Level4.unity](Assets/Level4/Scenes/Level4.unity) · 595 saved objects
- [Assets/Level5/Scenes/Quantum Reactor.unity](Assets/Level5/Scenes/Quantum%20Reactor.unity) · 684 saved objects
- [Assets/Level6/Scenes/Break the Circuit.unity](Assets/Level6/Scenes/Break%20the%20Circuit.unity) · 277 saved objects

## Custom GameObjects created during Play Mode

| Scene | Custom objects | Source |
|---|---|---|
| Menu | Level selector, menu camera, completion prompt | [LevelSelect](Assets/LevelSelect.cs), [CampaignProgress](Assets/CampaignProgress.cs) |
| 1 | Hammers, rolling ball, checkpoints and moving walls | [Gauntlet](Assets/Level1/Scripts/Gauntlet.cs) |
| 2 | Branch rooms, lifts, flame and spike rows, sliding door panels | [TurnRoomLayout](Assets/Level2Updated/TurnRoomLayout.cs), [BranchStartTrigger](Assets/script/BranchStartTrigger.cs) |
| 3 | Emitters, mirrors, receivers and scanners | [Level3LaserRoom](Assets/Level3/Scripts/Level3LaserRoom.cs) |
| 4 | Laser equipment, gravity board, cube, stops and socket | [Level4LaserRoom](Assets/Level4/Scripts/Level4LaserRoom.cs) |
| 5 | Magnetic carrier, optics equipment, water, rafts, balance weights, modules and reactor sockets | [Facility](Assets/Level5/Scripts/Facility.cs), [Facility.Puzzles](Assets/Level5/Scripts/Facility.Puzzles.cs) |
| 6 | Battery, rotor, power cell, lift, shuttles, relays, breakers and shock strips | [Circuit](Assets/Level6/Scripts/Circuit.cs) |

## Package links and versions

Unity resolves the direct and transitive dependencies from the project manifests. The table shows direct dependencies, including Unity's built-in modules and template packages. [Package manifest](Packages/manifest.json) · [Dependency lockfile](Packages/packages-lock.json) · [Unity package documentation](https://docs.unity3d.com/Manual/PackagesList.html)

| Package | Version |
|---|---|
| com.unity.ai.navigation | 2.0.14 |
| com.unity.collab-proxy | 2.13.5 |
| com.unity.ide.rider | 3.0.38 |
| com.unity.ide.visualstudio | 2.0.26 |
| com.unity.inputsystem | 1.20.0 |
| com.unity.multiplayer.center | 1.0.1 |
| com.unity.render-pipelines.universal | 17.5.0 |
| com.unity.test-framework | 1.7.0 |
| com.unity.timeline | 1.8.12 |
| com.unity.ugui | 2.5.0 |
| com.unity.visualscripting | 1.9.12 |
| com.unity.modules.accessibility | 1.0.0 |
| com.unity.modules.adaptiveperformance | 1.0.0 |
| com.unity.modules.ai | 1.0.0 |
| com.unity.modules.androidjni | 1.0.0 |
| com.unity.modules.animation | 1.0.0 |
| com.unity.modules.assetbundle | 1.0.0 |
| com.unity.modules.audio | 1.0.0 |
| com.unity.modules.cloth | 1.0.0 |
| com.unity.modules.director | 1.0.0 |
| com.unity.modules.imageconversion | 1.0.0 |
| com.unity.modules.imgui | 1.0.0 |
| com.unity.modules.jsonserialize | 1.0.0 |
| com.unity.modules.particlesystem | 1.0.0 |
| com.unity.modules.physics | 1.0.0 |
| com.unity.modules.physics2d | 1.0.0 |
| com.unity.modules.physicscore2d | 1.0.0 |
| com.unity.modules.screencapture | 1.0.0 |
| com.unity.modules.terrain | 1.0.0 |
| com.unity.modules.terrainphysics | 1.0.0 |
| com.unity.modules.tilemap | 1.0.0 |
| com.unity.modules.ui | 1.0.0 |
| com.unity.modules.uielements | 1.0.0 |
| com.unity.modules.umbra | 1.0.0 |
| com.unity.modules.unityanalytics | 1.0.0 |
| com.unity.modules.unitywebrequest | 1.0.0 |
| com.unity.modules.unitywebrequestassetbundle | 1.0.0 |
| com.unity.modules.unitywebrequestaudio | 1.0.0 |
| com.unity.modules.unitywebrequesttexture | 1.0.0 |
| com.unity.modules.unitywebrequestwww | 1.0.0 |
| com.unity.modules.vectorgraphics | 1.0.0 |
| com.unity.modules.vehicles | 1.0.0 |
| com.unity.modules.video | 1.0.0 |
| com.unity.modules.wind | 1.0.0 |
| com.unity.modules.xr | 1.0.0 |
