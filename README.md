# Child's POV VR (Unity starter)

A VR experience from a child's point of view on moving day, while their parents fight. It follows the 9-panel storyboard.

This repo is a **working greybox**. The rooms are simple low-poly blocks, and Mom and Dad are the Minimal Poly characters. The story system, child-height camera, dialogue, doors, lift and controller rumble are all real, so the whole experience can be built and tested before the final home scene and character models arrive. Then you swap them in (see [SWAP_IN_GUIDE.md](SWAP_IN_GUIDE.md)).

## Quick start

1. Install **Unity 6000.3.13f1** with **Android Build Support** (for Quest) from Unity Hub.
2. Unity Hub > **Add** > **Add project from disk** > pick this folder. The first open takes a few minutes while packages install.
3. Open **`Assets/ChildPOV/Scenes/ChildPOV_Greybox.unity`**. Everything is already in the scene file: rooms, Mom, Dad, the player rig, subtitles and all 9 beats. There is no menu to run.
4. Press **Play**.

### Controls

| | Keyboard + mouse | VR (Quest) |
|---|---|---|
| Look around | Hold **right mouse** and move | Turn your head |
| Walk | **W A S D** or arrow keys | Left thumbstick (right thumbstick snap-turns) |
| Interact (pick up, use) | Look at it, press **E** (or left click) | Point the right controller at it (or touch it), pull the **trigger** or **grip** |
| Next subtitle line | **Space** or **Enter** | **A** button |
| Testing only | **N** skip beat, **1-9** jump to a beat, **R** restart | |

D is part of WASD walking, so "next" is on Space instead.

The player can walk in every beat except while Daddy is pulling them along. In the crucial beats (the fight, Mommy storming out, the shoes, the lift) they can move and look around but are kept inside a small circle around their spot. Each beat's **Allow Walking** and **Roam Radius** set this (0 = walk anywhere).

**Voice acting:** every subtitle line has a **Clip** slot (Story > a beat > Lines). Drop the recording in and the subtitle stays up exactly as long as the clip. Mommy's and Daddy's lines play from their bodies, the child's lines play "inside your head".

### Building to Meta Quest

1. **Edit > Project Settings > XR Plug-in Management**: on the **Android** tab tick **OpenXR**, and under OpenXR add the **Meta Quest Touch Pro / Oculus Touch Controller Profile** and enable **Meta Quest Support**. On the **Windows** tab tick **OpenXR** too (for Quest Link testing).
2. **File > Build Profiles** > Android > Switch Platform, then Build And Run with the Quest plugged in.

## Characters

- Mommy and Daddy are the Minimal Poly woman and man (prefab instances under **Characters**), scaled to 1.62 m and 1.75 m, with the pack's Stand and Walk animations hooked up through `Assets/ChildPOV/Animation/Parent.controller`. The controller also has the triggers *Shout, Push, Stomp, Grab, PressButton*. Drop more animations onto those to bring the fight to life.
- Daddy has two hairstyles under his `head_end` bone: **Hair (dark, memory)** and **Hair (grey, present day)**. Beats 1 and 8 switch on the grey one, beat 2 switches back to dark (see each beat's *On Beat Start*).

Both packs were made for URP, but this project uses Unity's built-in renderer, which is why they were pink. Their materials have been switched to the built-in Standard shader. If you import another URP pack and it turns pink, switch its materials' shader to **Standard**.

## How the story works

Select the **Story** object in the scene. Its children are the beats, one per storyboard panel, and they run top to bottom:

| # | Beat | What the player does |
|---|------|----------------------|
| 1 | Present day, as a teenager (eyes at 1.5 m): packing at the far side of the table, facing the kitchen. To your right, older grey-haired Daddy at the main door: "Eh, faster leh! Movers are here liao.." | Pick up the old shoes (**E** / trigger) |
| 2 | Memory (warm tint, child height): the fight in the living room between the TV and the sofa, Daddy on the door side and Mommy on the window side, watched from behind the sofa holding the yellow plush. Ends with "STOP PRETENDING TO BE THE VICTIM!..." / "IT'S ALWAYS EVERYONE'S FAULT BUT YOURS!..." | Watch |
| 3 | Same spot, no fade: Daddy shoves Mommy, she storms past him, "I CAN'T STAND YOU!", and slams the side door | Watch, controllers jolt at the push |
| 4 | The plush drops. Daddy: "Let's go." He grabs your arm and pulls you to the main door | Pulled along, rumble |
| 5 | Shoes at the main door: "Daddy, tie.. (the shoes)" / "Faster..." / "HURRY UP!" | Use your shoes (**E** / trigger) to ask Daddy to tie them |
| 6 | Dragged down the corridor, a shoe slips off: "my... my shoe.." / "Daddy, why are you and mummy fighting.." | Pulled along |
| 7 | In the lift, Daddy vents: "WHO SAYS WE'RE FIGHTING..." | Listen |
| 8 | Back at the packing table, a teenager again | Pick up the old shoes again (**E** / trigger) |
| 9 | End cards: "TOO LITTLE TO EXPLAIN, NOT TOO LITTLE TO FEEL." / MSF.gov.sg | Read |

**Layout:** the main door (to the corridor and lift) is on the west wall between the living room and the kitchen. The side door on the east end of the hallway is the one Mommy storms out of.

Each beat is edited in the Inspector, with no code needed:

- **Player**: teleport (with fade), stay put, or be pulled along a path of waypoints.
- **Characters**: a list of cues such as *SnapTo*, *WalkTo*, *FacePlayer*, *AnimTrigger*, *Show* and *Hide*. Each cue can fire an event when it finishes (for example, Mommy reaching the door opens it).
- **Dialogue**: speaker, subtitle text and an optional **voiceover clip**. With a clip, the subtitle lasts as long as the clip.
- **Moving on**: after everything plays, after N seconds, when the player grabs something, looks down, or reaches a point. A fallback timeout means nobody gets stuck.
- **Hooks**: `On Beat Start` / `On Beat End` events for doors, sounds and props.

Waypoints live under **Waypoints** in the scene. Move them to re-block the scene.

## Folder layout

```
Assets/ChildPOV/
  Scripts/Story     StoryManager, StoryBeat (the beat-by-beat system)
  Scripts/Player    PlayerRig (child height, teleport, glide, desktop look), PlayerMovement (walking, roam limits), Haptics
  Scripts/Interaction  StoryInteractable (things you can use), PlayerInteractor (E / trigger, on-screen prompt)
  Scripts/Actors    StoryActor (Mom/Dad: walk, face, animator triggers, voice)
  Scripts/Props     SwingDoor (doors + slam), SlidingDoors (lift), StoryProp (shoe box, plush)
  Scripts/UI        SubtitleDisplay (speech bubbles), ScreenFader (fades + flashback tint)
  Scenes            ChildPOV_Greybox.unity (the whole experience)
  Materials, Animation  greybox colours, Mom/Dad animator
  Audio, Models     put voiceover, SFX and models here
```

All of the project's own work is inside `Assets/ChildPOV`. You can copy that folder into your friend's project as-is.

## Plan until 2 Jan

| When | What |
|------|------|
| 20 to 25 Dec (before your friend is back) | Play the greybox through. Tune timing and waypoints. Record the **voiceover** and drop the clips into the beats. Pick **sound effects** (footsteps, door slam, lift ding, crying) and **animations** from the Asset Store. Test on the headset. |
| 26 to 28 Dec | Friend's home scene + Mom/Dad models go in (see [SWAP_IN_GUIDE.md](SWAP_IN_GUIDE.md)). Move the waypoints onto the real layout. Hook up animator triggers. |
| 29 Dec to 1 Jan | Polish (lighting, comfort, audio mix), playtests, final build. |
| 2 Jan | Submit. |
