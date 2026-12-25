using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ChildPOV
{
    [Serializable]
    public class DialogueLine
    {
        public Speaker speaker = Speaker.Daddy;
        [Tooltip("Subtitle text. Leave empty until it's written: the line still takes Placeholder Seconds, so beat timing works.")]
        [TextArea(1, 3)] public string text;
        [Tooltip("Voice recording. When set, the line lasts exactly as long as the clip.")]
        public AudioClip clip;
        [Tooltip("How long the line lasts while it has no clip and no text yet.")]
        public float placeholderSeconds = 3f;
        [Tooltip("Seconds to wait before this line.")]
        public float delayBefore = 0f;
        [Tooltip("Extra seconds the subtitle stays up after the line ends.")]
        public float holdAfter = 0.5f;
        [Tooltip("Controller rumble while this line plays (e.g. 'Ouch! Pain!').")]
        public bool rumble = false;
        [Tooltip("A thought inside the child's head: shown in italics with no panel, not said out loud.")]
        public bool thought = false;
        [Tooltip("How much this line hurts the child's heart (0 = not at all, 0.1 = a crack's worth, 1 = breaks it).")]
        [Range(0f, 1f)] public float hurt = 0f;
        [Tooltip("When this line starts, the heart is mended (plasters over the cracks).")]
        public bool mendsHeart = false;
        [Tooltip("Turn the view to this when the line starts (e.g. Daddy's face, or the shoe left behind). After the last line the view goes back to the beat's Desktop Look At, or is free again.")]
        public Transform lookAt;
        [Tooltip("Turn to Look At the long way round, to the right (clockwise), instead of the shortest way. Desktop only: the view can't be turned in a headset.")]
        public bool turnClockwise;
    }

    [Serializable]
    public class ChoiceOption
    {
        [Tooltip("Written on the card, e.g. 'Keep watching'.")]
        public string label;
        [Tooltip("Remembered as the answer, e.g. 'watch'. Beats with Only If Choice = 'fight=watch' then play.")]
        public string value;
        [Tooltip("How much picking this hurts the heart.")]
        [Range(0f, 1f)] public float hurt = 0f;
        [Tooltip("Picked by itself if the player doesn't choose before the countdown runs out (the countdown shows under this card).")]
        public bool isDefault = false;
    }

    /// <summary>StartAt: puts the actor on the waypoint only if they aren't already there (jumping in to test, or more than half a metre away).
    /// Use it to start a beat where the last one left off, so nobody snaps back or turns around twice.</summary>
    public enum CueAction { SnapTo, WalkTo, FacePlayer, AnimTrigger, Show, Hide, Shove, StartAt }

    [Serializable]
    public class ActorCue
    {
        public StoryActor actor;
        public CueAction action = CueAction.WalkTo;
        [Tooltip("Waypoint for SnapTo / WalkTo.")]
        public Transform target;
        [Tooltip("Animator trigger for AnimTrigger (e.g. 'Shout', 'Phone'). Also fired at the start of a WalkTo if set.")]
        public string animTrigger;
        public float delay = 0f;
        [Tooltip("WalkTo: walk speed override (0 = actor's default). Shove: how many seconds the shove takes.")]
        public float speed = 0f;
        [Tooltip("Wait for this cue to finish before running the next cue in the list.")]
        public bool waitUntilDone = true;
        [Tooltip("Fired when this cue finishes, e.g. open the front door when Mommy reaches it. Actor can be empty for event-only cues.")]
        public UnityEvent onCueDone = new UnityEvent();
    }

    public enum PlayerMove { StayPut, TeleportWithFade, TeleportInstant, GlideAlongPath }
    public enum AdvanceWhen { AfterEverythingPlays, AfterSeconds, PlayerGrabs, PlayerLooksDown, PlayerReachesPoint, ManualOnly, PlayerInteracts }

    /// <summary>
    /// One storyboard panel. Lives as a child of the StoryManager; beats run top to bottom.
    /// Everything is set in the Inspector, so you can retime, rewrite lines and swap waypoints without code.
    /// </summary>
    public class StoryBeat : MonoBehaviour
    {
        [Header("What this beat is")]
        public int storyboardPanel;
        [TextArea(2, 4)] public string description;

        [Header("Player")]
        public PlayerMove playerMove = PlayerMove.StayPut;
        [Tooltip("Where the child's eyes go (floor position + facing) for Teleport moves. Also used when you jump straight to this beat for testing.")]
        public Transform playerAnchor;
        [Tooltip("GlideAlongPath only: fade to black and move to the Player Anchor before the glide starts.")]
        public bool fadeToAnchorFirst = false;
        [Tooltip("Points the child is pulled through for GlideAlongPath.")]
        public List<Transform> glidePath = new List<Transform>();
        public float glideSpeed = 1.1f;
        public float glideDelay = 0.5f;
        [Tooltip("Who is pulling the child along this path. Set it and the child is dragged by the hand behind this character " +
                 "(once StoryManager.StartPull is called, e.g. from a cue's On Cue Done), then finishes at the last path point.")]
        public StoryActor pulledBy;
        [Tooltip("How far behind the puller the child trails, in metres.")]
        public float pullDistance = 0.8f;

        [Tooltip("Eye height for this beat in metres (e.g. 1.5 for the teenager in the present day). 0 = the rig's default child height.")]
        public float eyeHeight = 0f;

        [Tooltip("Let the player walk around during this beat (WASD / left thumbstick). Always off while being pulled along a path.")]
        public bool allowWalking = true;
        [Tooltip("0 = they can walk anywhere. Otherwise they must stay within this many metres of the Player Anchor (move and look around, but can't leave).")]
        public float roamRadius = 0f;

        [Header("Look & feel")]
        [Tooltip("Keep the screen black for this beat (voices in the dark). The next beat fades back in.")]
        public bool stayBlack = false;
        [Tooltip("Fade length for this beat's fade to black. 0 = the Story Manager's default.")]
        public float fadeSecondsOverride = 0f;
        [Tooltip("Full-screen text cards shown on black, one after another (end cards).")]
        [TextArea(2, 4)] public string[] cards = new string[0];
        public float cardSeconds = 5f;
        [Tooltip("This beat is a memory. StoryManager > On Flashback tells post-processing when this changes.")]
        public bool flashback = false;
        [Tooltip("Daddy gripping the child's arm: uneven controller rumble while the beat runs.")]
        public bool armTugRumble = false;
        public HandSide tugHand = HandSide.Right;
        [Range(0, 1)] public float tugStrength = 0.6f;
        [Tooltip("Optional ambience / sound effect started with this beat.")]
        public AudioClip beatSound;

        [Tooltip("Fade through white instead of black when this beat starts (going into or out of the memory). Sound fades too.")]
        public bool whiteFlash = false;
        [Tooltip("Text shown on the white screen, e.g. '2013, I was little'. Only with White Flash.")]
        public string flashCard;
        [Tooltip("Darken the view (0 = normal, 0.6 = a dark room).")]
        [Range(0f, 1f)] public float darkness = 0f;
        [Tooltip("Mommy and Daddy's voices sound muffled, as if through a wall. Subtitles say so too.")]
        public bool muffleVoices = false;
        [Tooltip("Show the child's heart in the corner of the view during this beat.")]
        public bool showHeart = false;
        [Tooltip("Set the heart to this at the start of the beat (0 = whole). -1 = keep it as it is.")]
        public float heartAtStart = -1f;

        [Tooltip("Cards wait for the player to pull the trigger (or press E / Space) instead of moving on by themselves (the title).")]
        public bool cardsWaitForUse = false;
        [Tooltip("Show one of the full screens instead of cards: the start screen, the warning, the end message (with this beat's Choice Echoes under it) or what parents can do. The words are on the Story Manager's Story Screens.")]
        public ScreenKind screen = ScreenKind.None;

        [Header("Branches")]
        [Tooltip("Only play this beat if an earlier choice was this, e.g. 'fight=hide'. Empty = always plays.")]
        public string onlyIfChoice;
        [Tooltip("Name of the choice asked at the end of this beat, e.g. 'fight'. Empty = no choice.")]
        public string choiceKey;
        public List<ChoiceOption> choices = new List<ChoiceOption>();
        [Tooltip("If the player doesn't pick within this many seconds, the first option is picked for them (the child freezes).")]
        public float choiceSeconds = 10f;

        [Tooltip("Cards on black that look back at what the player chose. One per line: 'fight=hide | You hid. You still heard everything.' " +
                 "All the matching lines are shown together on one card, before this beat's Cards.")]
        [TextArea(1, 3)] public string[] choiceEchoes = new string[0];
        [Tooltip("Optional voiceover for each Choice Echo, in the same order: plays when that line appears.")]
        public AudioClip[] choiceEchoClips = new AudioClip[0];

        [Header("Empathy guide")]
        [Tooltip("When this beat ends, a bell appears and the story waits until the player taps it and reads this. Empty = no guide.")]
        [TextArea(3, 6)] public string empathyGuide;
        [Tooltip("Optional voiceover of the guide: plays when the card opens. Continue waits until it has finished.")]
        public AudioClip empathyGuideClip;

        [Header("Characters")]
        public List<ActorCue> actorCues = new List<ActorCue>();

        [Header("Dialogue")]
        public List<DialogueLine> lines = new List<DialogueLine>();

        [Tooltip("When the beat starts, the player is turned to face this (e.g. Daddy at the door).")]
        public Transform faceOnArrive;
        [Tooltip("Keyboard view only: the camera turns to look at this during the beat (e.g. the box being put down). Headset players look where they like.")]
        public Transform desktopLookAt;

        [Header("Moving on")]
        public AdvanceWhen advanceWhen = AdvanceWhen.AfterEverythingPlays;
        [Tooltip("If on, the player has to do the action first, then the dialogue plays (e.g. look down, then 'Daddy, tie...').")]
        public bool playerActionBeforeDialogue = false;
        public float seconds = 3f;
        public XRBaseInteractable grabTarget;
        [Tooltip("For 'Player Interacts': the thing they must use (look at it and press E, or point and pull the trigger in VR).")]
        public StoryInteractable interactTarget;
        [Tooltip("For 'Player Interacts': shown at the top of the view until they find it (after Hint After Seconds).")]
        public string interactHint;
        [Tooltip("0 = the hint shows straight away.")]
        public float hintAfterSeconds = 0f;
        [Tooltip("The thing to use only becomes usable after this many seconds (and its prompt only shows then), so the player gets a good look first. 0 = straight away.")]
        public float interactAfterSeconds = 0f;
        [Range(0.3f, 1f)] public float lookDownThreshold = 0.65f;
        public float lookDownHoldSeconds = 1.2f;
        public Transform reachPoint;
        public float reachRadius = 0.6f;
        [Tooltip("Move on anyway after this many seconds, so a stuck player never gets lost. 0 = never.")]
        public float fallbackTimeout = 30f;

        [Header("Hooks (doors, props, sounds)")]
        public UnityEvent onBeatStart = new UnityEvent();
        public UnityEvent onBeatEnd = new UnityEvent();

        public override string ToString() => $"Panel {storyboardPanel}: {name}";
    }
}
