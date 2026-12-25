# Swapping in your friend's home scene and characters

The greybox was built so the real assets can replace it without redoing the story. Pick **one** of the two routes below.

## Route A: bring the friend's assets into this project (easiest)

1. In your friend's project, select the folders with the home scene, furniture, Mom/Dad models, animations and materials. Then use **right-click > Export Package...** (tick **Include dependencies**). Import that `.unitypackage` here with **Assets > Import Package > Custom Package**.
2. Open `ChildPOV_Greybox.unity`, then drag the friend's home (as a prefab, or copy-paste its root object from their scene) into this scene.
3. Line it up with the greybox. The greybox front door is at **x = 11**, and the living room is the north-west corner. Then **disable** the object `Environment (greybox - replace with friend's scene)`. Don't delete it yet, it's handy to compare.
4. If the friend's project uses **URP** and materials turn pink, install URP: **Package Manager > Universal RP**, then **Edit > Project Settings > Graphics** and assign their URP asset. Also run **Window > Rendering > Render Pipeline Converter** if needed.

## Route B: drop this story into the friend's project

1. Copy the whole `Assets/ChildPOV` folder into their project's `Assets` folder.
2. Make sure their project has **XR Interaction Toolkit** (with the Starter Assets sample), **OpenXR** and **Input System** installed.
3. Open `Assets/ChildPOV/Scenes/ChildPOV_Greybox.unity`, copy the `Story`, `Waypoints`, `XR Origin (child)`, `Characters` and `XR Interaction Manager` objects, and paste them into their home scene.

## Replacing Mom and Dad

For each of **Mommy** and **Daddy** under `Characters`:

1. Drag the friend's model in as a **child** of the `Mommy` / `Daddy` object, at local position 0,0,0, facing +Z (the same way as the placeholder's nose).
2. Delete the child `Placeholder Model (delete when adding real model)`.
3. On the `StoryActor` component, drag the model's **Animator** into the **Animator** slot.

The story drives the Animator through these parameters. Add them to the character's Animator Controller and connect them to the Asset Store animations:

| Parameter | Type | Used for |
|-----------|------|----------|
| `Speed` | Float | Walking (0 = idle). Blend idle into walk on it. |
| `Shout` | Trigger | Panel 3, Daddy shouting during the fight |
| `Stomp` | Trigger | Panel 4, Mommy storming off |
| `Grab` | Trigger | Panel 5, Daddy grabbing the arm |
| `Glare` | Trigger | Panel 7 |
| `Phone` | Trigger | Panel 9, Daddy on his phone in the lift |

You can rename these or add more. They are just text in each beat's **Characters** cue list.

**Mixamo / Asset Store tip:** if a walk animation moves the character by itself (root motion), untick **Apply Root Motion** on the Animator, because `StoryActor` already moves them.

## Moving the waypoints onto the real layout

Everything the story needs to know about positions lives under **Waypoints**. Each one is an empty object named with who it's for and a short note: `t -` the teen, `c -` the child, `d -` Daddy, `m -` Mommy, `look -` a spot the view turns to (e.g. `t - open box pos`, `c - watch fight pos`, `m - side door pos`). Names marked `(unused)` aren't used by the story any more. Move and rotate them so they sit on the friend's floor. The blue arrow (Z) is the way the person faces.

- Child waypoints are where the **child's feet** go. The eyes are put 1.1 m above that (set on the `PlayerRig` component, `Child Eye Height`).
- Then re-wire anything that's real in the friend's scene:
  - **Front door:** add `SwingDoor` to the hinge of the friend's door. Then in beats 1, 2, 3, 5 and 7 (`On Beat Start`) and beat 4 (the Mommy cues' `On Cue Done`), drag in the new door in place of the greybox one.
  - **Lift doors:** add `SlidingDoors` and assign the two panels. Re-point beats 8 and 9.
  - **Old shoes box:** add `XR Grab Interactable` to the friend's box. Drag it into beat 1's **Grab Target**.

## Voiceover and sound

- Put clips in `Assets/ChildPOV/Audio`.
- **Voice:** in each beat under **Dialogue**, drag the clip into the line's **Clip**. Daddy's and Mommy's lines play from their bodies in 3D. The child's lines play "inside your head".
- **Sound effects:** use each beat's **Beat Sound**, `SwingDoor` (open and slam sounds) and `SlidingDoors` (ding).
