# A / Soot / 煤球 — animation v1

Four character concepts remain in Design/Concepts. This iteration implements A only.

## Included
- Five hand-drawn, genuinely transparent directional part atlases; 9 parts each (45 sprites total).
- Eight facings: down, down-right, right, up-right, up, up-left, left, down-left.
- Right-side artwork is mirrored for left-side facings.
- Idle: breathing, slight head motion, tail swing, scarf movement. Period: 2.4 seconds.
- Walk: alternate leg lift/swing, counter-swinging arms, body bob, tail/scarf follow-through. Period: 0.8 seconds.
- Shift uses the same walk pose cycle at a faster rate; there is no separate authored run cycle yet.

## Unity use
Open Assets/Scenes/RogueLike25D.unity and press Play. The existing player automatically loads A from Resources, replaces the placeholder visual at runtime and responds to WASD / arrow keys. Stop moving to retain the last facing and idle.

Reusable prefab: Assets/Prefabs/SootCharacter.prefab.
Data: Assets/Resources/Characters/Soot/SootLibrary.asset.
Source art: Assets/Art/Characters/Soot/SourceSheets.
Runtime code: Assets/Scripts/Characters/Soot.
Tools > Soot > Export animation previews regenerates the frame sequences.
The current open scene is not replaced or saved by the animation importer.

## Previews
soot-idle-8directions.gif and soot-walk-8directions.gif: 1280x800, 24 frames, 10 FPS, infinite loop.
Top row: DOWN / DOWN-RIGHT / RIGHT / UP-RIGHT.
Bottom row: UP / UP-LEFT / LEFT / DOWN-LEFT.
Original Unity renders are in Frames (24 idle + 24 walk PNGs).

## Verification
- Actual Unity editor compilation succeeded.
- All eight facing/mirror mappings passed assertions.
- All 45 sprite references were checked.
- Both preview sequences were rendered by the installed URP pipeline and visually reviewed.
- Both GIFs were decoded again: 24 frames and 100 ms delay per frame.
- Keyboard-driven gameplay should be reviewed in Play Mode; automated offscreen checks do not simulate keyboard movement.

Artwork generated with built-in image_gen, using the saved A concept as identity reference. Full prompts are in prompts.json.
