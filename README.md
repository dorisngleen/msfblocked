# Child's POV VR (Unity starter)

A VR experience from a child's point of view on moving day, while their parents fight. It follows the 9-panel storyboard.

This repo is a **working greybox**. The rooms, Mom and Dad are simple blocks for now. The story system, child-height camera, dialogue, doors, lift and controller rumble are all real, so the whole experience can be built and tested before the final home scene and character models arrive. Then you swap them in (see [SWAP_IN_GUIDE.md](SWAP_IN_GUIDE.md)).

## Quick start

1. Install **Unity 6 (6000.0 LTS)** with **Android Build Support** (for Quest) from Unity Hub.
2. Unity Hub > **Add** > **Add project from disk** > pick this folder. The first open takes a few minutes while packages install.
3. **Window > Package Manager > XR Interaction Toolkit > Samples > Starter Assets > Import.** This gives you the proper VR rig with hands and grabbing. (If Unity asks to fix Input System or interaction layers, click **Fix / Yes**.)
4. Top menu **Child POV > Build Greybox Scene**. This creates `Assets/ChildPOV/Scenes/ChildPOV_Greybox.unity` with everything wired up.
5. Press **Play**.
   - No headset: hold **right mouse** to look around. **N** skips to the next beat, **1-9** jumps to a beat, **R** restarts.
   - Quest Link / Air Link: just put the headset on.

### Building to Meta Quest

1. **Edit > Project Settings > XR Plug-in Management**: on the **Android** tab tick **OpenXR**, and under OpenXR add the **Meta Quest Touch Pro / Oculus Touch Controller Profile** and enable **Meta Quest Support**. On the **Windows** tab tick **OpenXR** too (for Quest Link testing).
2. **File > Build Profiles** > Android > Switch Platform, then Build And Run with the Quest plugged in.

## Real furniture and characters

If **Furniture Mega Pack** and **Minimal Poly Free** are in `Assets`, **Child POV > Build Greybox Scene** uses them automatically:

- **Currently switched off** (the low-poly greybox furniture is used instead). To turn it back on, set `UseFurniturePack = true` in `GreyboxSceneBuilder.cs`. When on, furniture is placed to match the original screenshots, and the matching grey blocks are switched off. To swap a piece (for example a different sofa), move it or resize it, edit `Assets/ChildPOV/FurnitureLayout.asset` and build again. Each entry has the prefab, position, which way its front faces, the space it must fit in, and an *Extra Turn* in case a model ends up backwards.
- Mommy and Daddy become the Minimal Poly woman and man, scaled to 1.62 m and 1.75 m, with the pack's Stand and Walk animations hooked up (`Assets/ChildPOV/Animation/Parent.controller`). The controller also has the triggers *Shout, Stomp, Grab, Glare, Phone*. Drop more animations onto those to bring the fight to life.

Both packs were made for URP, but this project uses Unity's built-in renderer, which is why they were pink. Their materials have been switched to the built-in Standard shader. If you ever import another URP pack, run **Child POV > Fix Pink Materials**.

## How the story works

Select the **Story** object in the scene. Its children are the beats, one per storyboard panel, and they run top to bottom:

| # | Beat | What the player does |
|---|------|----------------------|
| 1 | Present day, as a teenager (eyes at 1.5 m): packing at the far side of the table, facing the kitchen. To your right, older grey-haired Daddy at the main door: "Eh, faster leh! Movers are here liao.." | Look down at and pick up the old shoes |
| 2 | Memory (warm tint, child height): the fight, watched from the hallway by the bedroom door, holding the yellow plush | Watch |
| 3 | Same spot, no fade: Daddy shoves Mommy, she storms past you, "I CAN'T STAND YOU!", and slams the side door | Watch, controllers jolt at the push |
| 4 | The plush drops. Daddy: "Let's go." He grabs your arm and pulls you to the main door | Pulled along, rumble |
| 5 | Shoes at the main door: "Daddy, tie.. (the shoes)" / "Faster..." / "HURRY UP!" | Look down at your feet |
| 6 | Dragged down the corridor, a shoe slips off: "my... my shoe.." / "Daddy, why are you and mummy fighting.." | Pulled along |
| 7 | In the lift, Daddy vents: "WHO SAYS WE'RE FIGHTING..." The light goes dark | Listen |
| 8 | Back at the packing table, a teenager again | Pick up the old shoes again |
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
  Scripts/Player    PlayerRig (child height, teleport, glide, desktop look), Haptics
  Scripts/Actors    StoryActor (Mom/Dad: walk, face, animator triggers, voice)
  Scripts/Props     SwingDoor (front door + slam), SlidingDoors (lift)
  Scripts/UI        SubtitleDisplay (speech bubbles), ScreenFader (fades + flashback tint)
  Editor            GreyboxSceneBuilder (menu: Child POV > Build Greybox Scene)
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
