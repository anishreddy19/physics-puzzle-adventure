# Physics Puzzle Adventure

A six-level first-person puzzle game built with Unity 6000.5.8f1.

## Project goal

We built a game in which players use timing and physics-inspired mechanics to progress through six levels. We divided the work into individual level mechanics, a shared level selection and progression system, and testing and documentation.

## Assets, packages and AI assistance

We used Unity primitives, project materials, and custom C# scripts. ChatGPT assisted with creating and adapting scripts and assembling custom GameObjects from Unity components. The source files and exact package versions are included with the Unity project. [Asset credits, package links and custom GameObject inventory](../ASSET%20INVENTORY.md)

## Implementation steps

| Level | How it was built |
|---|---|
| 1 · The Gauntlet | Build a maze from primitive floors and walls, add checkpoint pads, and script staggered hammers. Guide a Rigidbody ball along the slope. Place alcoves outside its path and use timed moving walls before the finish. |
| 2 · Gravity Branches | Connect four corridors to a central hub. Generate trap rows, select room elevations, and apply gravity and movement values by branch. Assign independent health and 40-second delivery timers. Open the hatch after the four cubes reach their matching slots. |
| 3 · Laser Laboratory | Place chamber gates and receivers. Trace beams with raycasts and reflect them using the mirror surface normal. Rotate mirrors in 15-degree steps until the beam reaches the receiver. |
| 4 · Gravity and Lasers | Add a sliding-cube gravity board to power each chamber. Move the cube until a stop or edge halts it. Power the laser puzzle by landing on the socket. |
| 5 · Quantum Reactor | Build four chambers around a hub. Use magnetic forces, laser reflection, rising water with floating platforms, and momentum and balance puzzles to collect four modules. Install them to start the reactor escape. |
| 6 · Break the Circuit | Use a battery, power cell, counterweight and freight lift to reach the shuttles. Add a relay sequence, timed bridges, five linked breakers and a timed sprint to the exit. |
| Integration | Register all seven scenes in build order. Add the level selector, completion prompts, controls, health and timer displays, and the damage-check command. |

## Recreate and run

1. Add the folder containing Assets, Packages and ProjectSettings in Unity Hub. Open it with Unity 6000.5.8f1 and allow packages to import.
2. To reproduce the project from a fresh folder, copy those three folders with their .meta files. The scene files store the exact authored geometry, transforms, colliders, and component settings. The runtime scripts linked in the inventory define the objects created during play.
3. Open Assets/Scenes/LevelSelect.unity and press Play. Select Level 1 for the full campaign or choose another level. Move with WASD and the mouse, jump with Space, and follow each level's on-screen controls. Use L to return to the selector and Enter to continue after winning.
4. Keep the selector first in the build scene list, followed by Levels 1 through 6. [Build scene settings](../ProjectSettings/EditorBuildSettings.asset)

## Script attachments

Attach scene scripts in Edit Mode after creating the scene and its colliders. The supplied scenes already contain these components. The table gives the exact saved GameObject names and files. The active flag is the local scene setting.

| Scene | GameObject | Script | Active flag |
|---|---|---|---|
| Gauntlet.unity | Gauntlet Systems | [Gauntlet.cs](../Assets/Level1/Scripts/Gauntlet.cs) | Active |
| level_2_updated.unity | Exit Hatch | [DeliveryHatch.cs](../Assets/Level2Updated/DeliveryHatch.cs) | Active |
| level_2_updated.unity | player | [FirstPersonMovement.cs](../Assets/script/player/FirstPersonMovement.cs) | Active |
| level_2_updated.unity | player | [CubePickup.cs](../Assets/script/player/CubePickup.cs) | Active |
| level_2_updated.unity | cntre floor | [DeliveryCounter.cs](../Assets/script/DeliveryCounter.cs) | Active |
| level_2_updated.unity | pressureplate | [PressurePlateDoor.cs](../Assets/script/player/PressurePlateDoor.cs) | Inactive |
| level_2_updated.unity | levelexit | [LevelExit.cs](../Assets/script/player/LevelExit.cs) | Inactive |
| level_2_updated.unity | Branch 1 Geometry | [TurnRoomLayout.cs](../Assets/Level2Updated/TurnRoomLayout.cs) | Active |
| level_2_updated.unity | Branch 1 Start Trigger | [BranchStartTrigger.cs](../Assets/script/BranchStartTrigger.cs) | Active |
| level_2_updated.unity | Delivery slot 1 | [DeliverySlot.cs](../Assets/script/DeliverySlot.cs) | Active |
| level_2_updated.unity | Branch 2 Geometry | [TurnRoomLayout.cs](../Assets/Level2Updated/TurnRoomLayout.cs) | Active |
| level_2_updated.unity | Branch 2 Start Trigger | [BranchStartTrigger.cs](../Assets/script/BranchStartTrigger.cs) | Active |
| level_2_updated.unity | Delivery slot 2 | [DeliverySlot.cs](../Assets/script/DeliverySlot.cs) | Active |
| level_2_updated.unity | Branch 3 Geometry | [TurnRoomLayout.cs](../Assets/Level2Updated/TurnRoomLayout.cs) | Active |
| level_2_updated.unity | Branch 3 Start Trigger | [BranchStartTrigger.cs](../Assets/script/BranchStartTrigger.cs) | Active |
| level_2_updated.unity | Delivery slot 3 | [DeliverySlot.cs](../Assets/script/DeliverySlot.cs) | Active |
| level_2_updated.unity | Branch 4 Geometry | [TurnRoomLayout.cs](../Assets/Level2Updated/TurnRoomLayout.cs) | Active |
| level_2_updated.unity | Branch 4 Start Trigger | [BranchStartTrigger.cs](../Assets/script/BranchStartTrigger.cs) | Active |
| level_2_updated.unity | Delivery slot 4 | [DeliverySlot.cs](../Assets/script/DeliverySlot.cs) | Active |
| Level3.unity | Laser Room | [Level3LaserRoom.cs](../Assets/Level3/Scripts/Level3LaserRoom.cs) | Active |
| Level4.unity | Laser Room | [Level4LaserRoom.cs](../Assets/Level4/Scripts/Level4LaserRoom.cs) | Active |
| Quantum Reactor.unity | Facility systems | [Facility.cs](../Assets/Level5/Scripts/Facility.cs) | Active |
| Break the Circuit.unity | Circuit | [Circuit.cs](../Assets/Level6/Scripts/Circuit.cs) | Active |

### Inspector references and runtime setup

- **Level 2** Assign the child camera to FirstPersonMovement and CubePickup. Assign each BranchStartTrigger its matching door and use a trigger collider. Assign each TurnRoomLayout its matching Rigidbody cube. Give each DeliverySlot its matching cube and branch trigger. Assign all four slots and the exit hatch to DeliveryHatch. DeliveryCounter finds the slots at startup.
- **Levels 1, 3, 4 and 6** The controllers create the player and camera at startup, add their corresponding movement script, and set its camera reference. Keep the names of gates, shuttles and medicine objects in the laser labs.
- **Level 5** Facility.Puzzles.cs forms part of the Facility class. Facility finds Magnet, Optics, Flood, Momentum and Reactor by their scene names and creates the player and puzzle equipment during startup.
- **Campaign** LevelSelect installs itself when the first scene loads. Each winning level calls CampaignProgress.Complete to create the continuation prompt.

## Verification

Runtime and editor C# compilation passed. Offline checks ran at 30, 50, 60 and 120 FPS. Scene checks found no broken local references. Full Unity Play Mode verification remains pending because the licensing client timed out in the test environment. The project includes a damage check command under Tools → Campaign and a manual test route. [Setup and test guide](../START%20HERE.txt)

## Team contributions

Fill in each member's actual contribution before submitting.

| Member | Work completed | Actual hours | Evidence or feature to demonstrate |
|---|---|---|---|
| 1 | | | |
| 2 | | | |
| 3 | | | |
| 4 | | | |
| 5 | | | |
| 6 | | | |
| 7 | | | |

