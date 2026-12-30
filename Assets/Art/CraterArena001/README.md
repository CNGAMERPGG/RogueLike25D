# CRATER ARENA 001

This folder is populated by `RogueLike25D/Build Crater Arena 001` in Unity 6.
The builder imports the editable Blender map at
`Blender/CraterArena001_Map.fbx`, creates Unity materials and reusable prefabs,
adds map colliders, and writes `Assets/Scenes/CraterArena001.unity`.

The Blender source remains available at `Blender/CraterArena001_Map.blend`.
The source textures and hand-painted material files remain in this folder for
future shader tuning.

The scene is intentionally limited to the first-room scope. It contains the
imported environment, a 1.7m CharacterController placeholder, a fixed
orthographic follow camera, and lighting. It does not add enemies, combat,
skills, UI, networking, or room progression.
