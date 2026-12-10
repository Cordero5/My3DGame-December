# Ocean Saver

A 3D educational game built on the **Circular Economy** theme. You play as a character on a beach, collecting plastic bottles to clean the ocean and earn points. Every bottle collected represents plastic waste removed from the environment — promoting recycling and responsible waste management.

## Controls

| Action | Key |
|--------|-----|
| Move forward/backward | W / S |
| Move left/right | A / D |
| Rotate camera | Mouse |
| Pause | Esc |

## How to Play

1. Open **SampleScene** in Unity.
2. Press **Play** — the OceanBuilder automatically creates the beach, ocean, player character, camera, and 15 plastic bottles.
3. Walk up to a plastic bottle and touch it to collect it (+10 points each).
4. Your score is tracked in the Console window.
5. Collect all bottles to clean the beach!

## Project Structure

- `Assets/Scripts/PlayerController.cs` — third-person character movement (WASD).
- `Assets/Scripts/ThirdPersonCamera.cs` — camera follows the player.
- `Assets/Scripts/Bottle.cs` — collectible plastic bottle with rotation animation.
- `Assets/Scripts/GameManager.cs` — singleton score tracker.
- `Assets/Scripts/OceanBuilder.cs` — auto-generates the beach scene on Play.

## Learning Objectives

- Understand the importance of recycling.
- Reduce plastic waste.
- Protect marine life and ocean environments.
- Practice responsible waste management.
- Understand the importance of a circular economy.

## Setup

This is a Unity 6 URP (Universal Render Pipeline) project. Open the `My3DGame December` folder in Unity Hub, open `Assets/Scenes/SampleScene.unity`, and press Play.

**Note:** No pre-made 3D models are included — the builder creates primitive geometry (planes for beach/ocean, capsule for player, cylinders for bottles) at runtime so you can play immediately. Replace the primitives with your own art assets by assigning prefabs to OceanBuilder's fields.
