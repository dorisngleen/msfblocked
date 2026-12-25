# In My Little Shoes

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
| Tie your laces (beat 5b) | Press **E** again and again | Pull the **trigger** again and again |
| Stop at any time | **Esc** | Hold **both grips** for 2 seconds |
| Testing only | **N** skip beat, **1-9** jump to a beat, **R** restart | |

D is part of WASD walking, so "next" is on Space instead. The number keys jump to the first nine beats in hierarchy order: **1** = start screen, **2** = before you begin, **3** = 1 (open the box), **4** = 1b (pick up the box), **5** = 2 (fight), **6** = 2b, **7** = 3 (push), **8** = 3a, **9** = 3b (hiding). For later beats, set **Start Beat** on the Story Manager (counting from 0).

During the fight, Mommy storming out, being pulled along and the last scene the player can't walk, only look around. At the shoes and in the lift they can move a little inside a small circle around their spot. Each beat's **Allow Walking** and **Roam Radius** set this (0 = walk anywhere).

**Voice acting:** every subtitle line has a **Clip** slot (Story > a beat > Lines). Drop the recording in and the subtitle stays up exactly as long as the clip. Mommy's and Daddy's lines play from their bodies, the child's lines play "inside your head".

### Building to Meta Quest

1. **Edit > Project Settings > XR Plug-in Management**: on the **Android** tab tick **OpenXR**, and under OpenXR add the **Meta Quest Touch Pro / Oculus Touch Controller Profile** and enable **Meta Quest Support**. On the **Windows** tab tick **OpenXR** too (for Quest Link testing).
2. **File > Build Profiles** > Android > Switch Platform, then Build And Run with the Quest plugged in.

## Who does what

| Person | Owns | Where it plugs in |
|---|---|---|
| **Doris** | Interactions and VR, walking and roam limits, story flow and beat timing, positioning (waypoints, where everyone stands), subtitle text | `Story` beats (each beat > **Lines** > **Text**), `Waypoints`, `XR Origin (child)`, `Scripts/` |
| **Jade** | Voice recordings, the real home scene (after the 26th) | Each beat > **Lines** > **Clip**: drop the recording in and the subtitle lasts exactly as long as the clip. Home scene: see [SWAP_IN_GUIDE.md](SWAP_IN_GUIDE.md) |
| **Edith** | End cards | Beat **09 End cards** > **Cards** (2 empty slots, 5 s each). The text shows on `Main Camera > Card Canvas > Card Text`, restyle it freely |
| **Likaelle** | Post-processing, sound effects and background music | See below |

**Mom and Dad animations:** they use `Assets/ChildPOV/Animation/Parent.controller` (the pack's Stand and Walk, switched by a float **Speed**). The beats fire the triggers *Shout, Push, Stomp, Grab, PressButton*. Until real clips are added, `ParentGestures` acts these out by bending the arms and spine in code. To use real clips, add them to the controller under those trigger names and untick **Code Gestures** on Mommy and Daddy.

**Angry hands and mouths:** during the fight each parent's arms only move while it's their line, so they take turns. Every second or so it switches between the right hand, the left hand, or both (bigger when the line is shouted). Their mouths open and close while they speak. Each parent's **Parent Gestures** component has **Mouth Open** (how wide the mouth opens, 0 to 2) and **Arm Movement** (how big the arm waving is). Change them in the Inspector and save the scene.

**Solid world:** walls, doors (while closed), furniture, boxes, Mommy and Daddy all block the player. The parents themselves follow their scripted paths.

**Interactions:** things you can use have a bobbing yellow **!** above them and light up when you look or point at them. If a beat is waiting for you, a yellow hint appears at the top straight away (each beat's **Interact Hint**; **Hint After Seconds** can delay it). On a keyboard there is a small dot in the middle of the view so you can tell what you're aiming at.

**Hands and being pulled:** the child has visible low-poly hands with chunky sleeves (meshes in `Resources/Meshes`, set up by **Child Hands**; **Arm Thickness** is the sleeve width) (on the controllers in VR, low in the view on a keyboard). In beats 4 and 6 Daddy reaches back with his left arm and takes the child's right hand: your hand sits inside his (his own hand is hidden and a closed low-poly hand is shown round yours), your arm stretched out towards him, and you're dragged along behind him (each beat's **Pulled By**, started by `StoryManager.StartPull`). On a keyboard the camera smoothly follows Daddy; in VR your view is never turned for you, to avoid motion sickness.

**Memory lighting:** the home's lights dim during the memory. Select **Apartment** and change **Flashback Lighting > Flashback Brightness** (1 = no change, 0.5 = half).

**Arriving in a beat:** while the screen is black, everyone is put in place and doors snap open or shut, so nobody is seen sliding into position. A beat's **Face On Arrive** turns the player to face something (beat 1 faces Daddy at the door). The **Interact Hint** and the **!** only appear after that beat's dialogue, unless **Player Action Before Dialogue** is ticked.

**Shoes and laces:** the child's shoes are rounded, with soles, toe caps and eyelets. Before 5b the laces are untied, their ends lying on the floor. In 5b you glide down to kneel at the shoes, both arms reach down to the shoes and the laces of the two shoes end up knotted together (the pieces are under **Tangled Laces (both shoes knotted together)**). **Child Shoes (main door)** has a **Shoe Fumble** component: **Seconds** is how long the fumbling lasts.

**Moving day:** the present day is an emptied flat. The moving boxes, rolled carpets, the packing box and the old shoes box are under **Moving Day (present day only)**, and all the furniture (plus the red shoes by the door) is under **Furniture (memory only)**. Beats 1 and 8 show the boxes and hide the furniture; beat 2 swaps back. The dining table is in both (**Dining Table (present day too)**), with the old shoes on it.

**On screen:** the interaction prompt ("Pull the trigger to pick up the old shoes", worded for the headset; E still works on a keyboard) is top middle, subtitles are bottom middle. Both follow your view in VR and on a monitor, and always draw on top of the scene so walls and people never hide them (shader `ChildPOV/UI Always On Top`, material `Resources/UIOnTop`).

**Moving the prompt or subtitles:** select `Main Camera > Prompt Canvas (top middle)` or `Subtitle Canvas (bottom middle)` and change **Pos Y** in the Rect Transform (bigger = higher). **Pos Z** is how far in front of your eyes it floats, and **Scale** makes it bigger or smaller. Save the scene.

**Likaelle's hooks:**
- **Post-processing / flashback look:** `Story` > **On Flashback (Boolean)** is called with *true* when a memory beat starts and *false* when back in the present. Point it at a script or Volume that switches the look.
- **Sound effects:** each beat has **Beat Sound** (plays when the beat starts). The doors have **Open Sound** / **Slam Sound**, the lift has **Ding Sound**. Anything else can go on a beat's **On Beat Start / On Beat End**.
- **Music:** add an AudioSource and start or switch it from a beat's **On Beat Start**.

Daddy has two hairstyles under his `head_end` bone: **Hair (dark, memory)** and **Hair (grey, present day)**. Beats 1 and 8 switch on the grey one, beat 2 switches back to dark.

## How the story works

Select the **Story** object in the scene. Its children are the beats, one per storyboard panel, and they run top to bottom:

| # | Beat | What the player does |
|---|------|----------------------|
| 00 | The start screen: the logo, "A story through a child's eyes" and **Begin** | Point at Begin and pull the trigger |
| 00b | Before you begin: what you will see, that it's okay to stop, and how to stop | Point at **I'm ready** and pull the trigger |
| 1 | Present day, as a teenager (eyes at 1.5 m): packing in the emptied flat at the table, facing the kitchen. There is an old shoebox with "Old shoes" written on the lid (the words: **Lid Label 'Old shoes' > World Label**). For the first 2.5 seconds you can only look at it (the beat's **Interact After Seconds**), then the prompt shows. Open it: your old red shoes, faded, a bit dirty, still tied in bows. Daddy isn't here yet | Open the box (**E** / trigger) |
| 1b | Pick up the box: everything goes white | Pick up the box (**E** / trigger) |
| 2 | The screen goes white: "10 years ago..." (beat 2's **Flash Card**). Memory (child height): the fight starts, watched from the hallway holding the yellow plush. Then two cards: **Keep watching** or **Hide in my room** | Pick a card (10 s countdown under the default card, then **Keep watching** happens) |
| 2b | *Keep watching:* the fight gets louder, they mention you | Watch |
| 3 | *Keep watching:* Daddy shoves Mommy, she stomps out and the view follows her. Daddy stops where he is, face in his hands. "Mummy... where you going?" She ignores you, goes through the side door, turns left out of sight, and the door slams. Then the empathy bell | Watch, then tap the bell |
| 3a | *Hide:* you walk slowly to your room, to the corner by the wardrobe. The door stays open | Carried along |
| 3b | *Hide:* you sit on the floor in the dark corner, facing the open door, hugging the plush. "I'm so scared..." The shouting comes in through the open door, muffled. Then it goes quiet. Then the empathy bell | Listen, then tap the bell |
| 3c | *Keep watching:* the view turns to Daddy, in his spot, face in his hands, crying. "Daddy...?" He looks up and wipes his face | Watch |
| 3d | *Hide:* it goes quiet. "Is it finish...?" You come out of your room, back to where you were watching from, facing Mummy and Daddy | Carried along |
| 3e | *Hide:* look anywhere. Mummy stomps off: "Mummy... where you going?" She ignores you and slams the side door | Watch |
| 3f | *Hide:* the view turns to Daddy, in his spot, face in his hands. "Daddy...?" He looks up and wipes his face. Then the empathy bell | Watch, then tap the bell |
| 4 | The plush drops. Daddy walks over. "Go where...?" "Don't ask so much. Come." He takes your hand and pulls you to the main door (you walk at his left side) | Pulled along, rumble |
| 5 | Shoes at the main door. Daddy: "Quickly, wear your shoes." Then two cards: **Ask Daddy for help** or **Try it myself** | Use your shoes, then pick a card |
| 5a | *Ask:* "Daddy... help me tie?" (the view goes up to Daddy's face) "No time! Do it yourself, quickly!" Then back down to the shoes / *Myself:* "I can do it... I big already." | Listen |
| 5b | Daddy steps outside. You kneel and fumble at the laces and only tangle them. He shouts at you to hurry. Then the empathy bell | Watch, then tap the bell |
| 6 | Dragged out, the shoes left tangled at the door: "Daddy! I haven't wear!" (you look back at them), then the view turns right round to Daddy: "Shhh! Keep quiet!" and fades straight into the lift | Pulled along |
| 7 | In the lift: "Daddy... why are you and Mummy fighting?" "WHO SAYS WE'RE FIGHTING". He presses the button, then turns to you, right in front of you (the view goes to his face), and vents about Mommy. Then two cards: **Stay quiet** or **Say sorry** | Pick a card (10 s countdown, then you stay quiet) |
| 7a | *Sorry:* "Okay... sorry..." / *Quiet:* "I don't want to make Daddy angry." Daddy says nothing either way. Then the empathy bell | Listen, then tap the bell |
| 8 | Everything goes white, then you're back in the emptied flat as a teenager, already facing Daddy at the main door, holding the box with your old shoes and looking down at it | Nothing, just watch |
| 8a | You look up at Daddy's face (older, grey hair, a different shirt): "Eh, faster leh! Movers are here liao.." | Listen |
| 8b | You put the box back on the table where it started, sigh, and the lid goes back on. It fades to black as the lid closes (the lid's timing: **Shoebox Lid > Box Lid > Close Delay / Close Seconds**; the fade: beat 8c's **Fade Seconds Override**) | Nothing, just watch |
| 8c | What you chose: one line for each choice this visitor made (this beat's **Choice Echoes**, e.g. "You hid, but you still heard everything.") appears every 2 seconds (**Story Screens > Line Seconds**), then **Continue**. Voiceovers: **Choice Echo Clips**, in the same order as the echoes | Point at Continue and pull the trigger |
| 9 | The end board: "Too young to explain. Never too young to feel.", a thin line, "Supporting a child after a conflict" with three tips, and "Thank you. You may remove the headset now." (words: **Story > Story Screens**) | Read |

**Branches:** a beat with **Only If Choice** (e.g. `fight=hide`) only plays if that was picked. A beat with a **Choice Key** and **Choices** shows the handwritten cards at its end; each choice has a label, a value and how much it hurts the heart. Jumping straight to a branch beat to test follows the first choice.

**Choice cards** always come up where you're looking, also when you're looking down at your shoes or up at Daddy (up to 65 degrees, **Max Pitch** on **Choice Cards**). The cards sit a little below the middle of the view, so they never cover what you're looking at (like Daddy's face). The countdown is always at the bottom, in the middle; when it runs out the default card is picked. They stay put while you look around a little, so you can point at each one, and come closer (and smaller, so they look the same) if a wall, the floor or the shoes would be in the way.

**The child's heart:** the heart in the top left corner (camera > **Heart Meter**) cracks as the fight goes on: each line has a **Hurt** amount (0.1 is about one crack), each choice too. It never heals by itself. It beats, faster the more it hurts, with a heartbeat sound and a pulse in the controllers. Beats with **Show Heart** show it; **Heart At Start** resets it (beat 2 sets it to whole).

**Thoughts:** lines with **Thought** ticked are inside the child's head: yellow italics, no panel.

**Subtitles:** a soft dark rounded panel with the speaker's name in their colour on top (Mummy coral, Daddy blue, Me yellow). If the speaker is out of view, a small arrow next to the name points to them. Names, colours and text size are on `Subtitle Canvas` > **Subtitle Display**. Fonts are Atkinson Hyperlegible (clear) and Patrick Hand (handwriting), both free (OFL), in `Resources/Fonts`.

**Flashback look:** going into the memory, the sound fades and the screen goes white with a beat's **Flash Card** text (handwritten), then the memory is warm and faded with soft hazy edges and a slight echo (camera > **View Effects**; tune Memory Tint, Memory Edges, Memory Haze). Coming back (beat 8) also goes through white. **Darkness** on a beat darkens the view (the bedroom), **Muffle Voices** makes Mommy and Daddy sound like they're through a wall.

**Empathy guide:** a beat's **Empathy Guide** text makes a golden bell appear up and to the right of where you're looking when the beat ends. It then stays still in the room so you can aim at it; if you turn away until it's out of sight, it glides back into view. Point at it and pull the trigger (on a computer, aim the centre dot at it and click or press E). While you point at it, its ring turns white and it says "Pull the trigger". After 5 seconds a prompt at the top says to tap it. Where it appears: **Empathy Bell** > **Appear Offset**. The card shows the words, and **Continue** appears after 3 seconds. **Voiceover:** drag a recording into the beat's **Empathy Guide Clip** and it plays when the card opens; Continue waits until it has finished. Bell settings are on the **Story** object > **Empathy Bell** (added when you press Play).

**Daddy crying:** the cues **Cry** (standing where he is, face in his hands, shoulders shaking), **Despair** (crouch, head in his hands), **Kneel** (down at the child's height, gentle), **Stand** and **WipeFace** are animator triggers that the code poses by itself, like Angry and Shout.

**Layout:** the main door (to the corridor and lift) is on the west wall between the living room and the kitchen. The side door on the east end of the hallway is the one Mommy storms out of.

Each beat is edited in the Inspector, with no code needed:

- **Player**: teleport (with fade), stay put, or be pulled along a path of waypoints.
- **Characters**: a list of cues such as *SnapTo*, *WalkTo*, *FacePlayer*, *AnimTrigger*, *Show* and *Hide*. Each cue can fire an event when it finishes (for example, Mommy reaching the door opens it).
- **Dialogue**: speaker, subtitle text, **voiceover clip** and **placeholder seconds** (used while the line is still empty).
- **Moving on**: after everything plays, after N seconds, when the player uses something (E / trigger), grabs something, looks down, or reaches a point. A fallback timeout means nobody gets stuck.
- **Hooks**: `On Beat Start` / `On Beat End` events for doors, sounds and props.

Waypoints live under **Waypoints** in the scene. Move them to re-block the scene.

## Folder layout

```
Assets/ChildPOV/
  Scripts/Story     StoryManager, StoryBeat (the beat-by-beat system)
  Scripts/Player    PlayerRig (child height, teleport, glide, desktop look), PlayerMovement (walking, roam limits), ChildHands, Haptics
  Scripts/Interaction  StoryInteractable (things you can use), PlayerInteractor (E / trigger, on-screen prompt)
  Scripts/Actors    StoryActor (Mom/Dad: walk, face, animator triggers, voice), ParentGestures (angry arms, stomp, mouth)
  Scripts/Props     SwingDoor (doors + slam), SlidingDoors (lift), StoryProp (shoe box, plush)
  Scripts/UI        SubtitleDisplay (speech bubbles), ScreenFader (fades, end-card text)
  Scenes            ChildPOV_Greybox.unity (the whole experience)
  Shaders, Resources  UI Always On Top (keeps subtitles and prompts above everything)
  Materials         greybox colours
  Audio, Models     put voiceover, SFX and models here
```

All of the project's own work is inside `Assets/ChildPOV`. You can copy that folder into your friend's project as-is.

## Plan until 2 Jan

| When | What |
|------|------|
| 20 to 25 Dec (before your friend is back) | Play the greybox through. Tune timing and waypoints. Record the **voiceover** and drop the clips into the beats. Pick **sound effects** (footsteps, door slam, lift ding, crying) and **animations** from the Asset Store. Test on the headset. |
| 26 to 28 Dec | Friend's home scene + Mom/Dad models go in (see [SWAP_IN_GUIDE.md](SWAP_IN_GUIDE.md)). Move the waypoints onto the real layout. Hook up animator triggers. |
| 29 Dec to 1 Jan | Polish (lighting, audio mix), playtests, final build. |
| 2 Jan | Submit. |

**Tying your laces yourself (5b):** every trigger pull is a tug, and every tug makes the knot worse. Doing nothing, it still tangles by itself, so nobody gets stuck. The story waits until the laces are hopeless.

**Loudest shouting:** when a parent shouts in a memory and the heart is already badly cracked, the edges of the view go dark and the voices go muffled for a moment.

## Event mode (for the showcase)

**Event Mode** (on the Story object) runs the experience one visitor after another, with nobody at the keyboard:

- It starts on the **start screen** (beat **00**) and **Before you begin** (beat **00b**). Each waits for the visitor to point at its button (**Begin**, **I'm ready**) and pull the trigger. On a computer, aim the centre dot at the button and click or press E.
- **Pointer:** in the headset a thin line comes out of the right controller with a dot where it points; both turn gold on something you can use. On a computer it's the centre dot. Both draw on top of the screens and cards, so they always show. Turn the headset line off with **Player Interactor > Show Pointer**.
- **The screens:** a beat's **Screen** setting shows a full screen instead of cards: Start (00), Warning (00b), Choices (8c) and End Message (9, the end board). Every word on them is in the Inspector on **Story > Story Screens** (added when you press Play; add it to the Story object yourself to edit the words before that). **Voiceovers:** Story Screens also has a slot for each screen (**Start Voice**, **Warning Voice**, **End Message Voice**, **For Parents Voice**): drag a recording in and it plays when that screen shows. The end board stays up until its voice has finished. All the screens stay in view: turn away and they glide back in front of you (**Follow View**, **Follow Angle**). Every spoken line in the story already has its own slot: Story > a beat > **Lines** > **Clip**. The logo is `Resources/UI/logo.png`, the start picture `screen_start_bg.png`, the icons `icon_sound/heart/stop.png`: replace a file with one of the same name to change it.
- **Stop at any time:** hold both grip buttons for 2 seconds (or press Esc). The screen goes dark with "Stopped. Take a moment...", then goes back to the title after 8 seconds.
- **Back to the title by itself:** 12 seconds after the last card; 20 seconds after the headset is taken off; or after 90 seconds of the headset not moving at all (for example, a visitor walked away while the empathy bell was waiting).
- Untick **Auto Restart** while you're building, if the restarts get in the way.

**The heart** sits in the top left corner, flat to the view, so it doesn't look like a button. There are no words: the heart's face shows how you feel (happy, worried, scared, very scared and trembling, then broken in two). Each time it changes, it gives one short, strong beat so you notice. Words can be turned back on with **Show Words** (**Feeling Leads** and **Feeling Words**). Pictures: `Resources/UI/heart_0..4` and `heart_mended`.

