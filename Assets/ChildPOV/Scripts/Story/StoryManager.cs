using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace ChildPOV
{
    [System.Serializable] public class BoolEvent : UnityEvent<bool> { }

    /// <summary>
    /// Plays the storyboard beat by beat. Beats are the StoryBeat children of this object, in hierarchy order.
    /// Keys while playing: Space / Enter (or A on the right VR controller) = next subtitle line.
    /// Testing shortcuts: N = skip to next beat, R = restart, 1-9 = jump to that beat.
    /// </summary>
    public class StoryManager : MonoBehaviour
    {
        public PlayerRig player;
        public SubtitleDisplay subtitles;
        public ScreenFader fader;
        public List<StoryActor> actors = new List<StoryActor>();
        [Tooltip("Plays the child's own lines (2D, 'inside your head').")]
        public AudioSource childVoice;
        [Tooltip("Plays each beat's Beat Sound.")]
        public AudioSource sfx;
        [Tooltip("The memory look and dark rooms (on the camera). Found by itself if empty.")]
        public ViewEffects view;
        [Tooltip("The child's crayon heart (on the camera). Found by itself if empty.")]
        public HeartMeter heart;

        [Header("Flow")]
        public bool playOnStart = true;
        [Tooltip("Start from this beat (0 = first). Handy for testing one panel.")]
        public int startBeat = 0;
        public float fadeSeconds = 0.6f;
        public float pauseBetweenBeats = 0.6f;
        public bool enableDebugKeys = true;

        [Header("Events")]
        public UnityEvent onStoryFinished = new UnityEvent();
        [Tooltip("Called with true when a memory (flashback) beat starts and false when back in the present. Hook post-processing / colour grading here.")]
        public BoolEvent onFlashback = new BoolEvent();
        bool? _flashbackState;

        public List<StoryBeat> Beats { get; private set; } = new List<StoryBeat>();
        public int CurrentIndex { get; private set; } = -1;
        public StoryBeat Current => CurrentIndex >= 0 && CurrentIndex < Beats.Count ? Beats[CurrentIndex] : null;

        bool _skip, _skipLine;
        readonly Dictionary<string, string> _choices = new Dictionary<string, string>();
        StoryScreens _screens;
        ChoiceCards _choiceCards;
        EmpathyBell _bell;
        float _peakUntil;
        InputAction _begin;



        /// <summary>What the player chose for a choice key (e.g. "fight"), or null.</summary>
        public string Choice(string key) => key != null && _choices.TryGetValue(key, out var v) ? v : null;

        bool Allowed(StoryBeat beat)
        {
            if (string.IsNullOrEmpty(beat.onlyIfChoice)) return true;
            int eq = beat.onlyIfChoice.IndexOf('=');
            if (eq < 0) return true;
            string key = beat.onlyIfChoice.Substring(0, eq).Trim(), want = beat.onlyIfChoice.Substring(eq + 1).Trim();
            string got = Choice(key);
            // nothing chosen yet (e.g. jumping straight here to test): follow the first option of whichever beat asks
            if (got == null) foreach (var b in Beats) if (b.choiceKey == key && b.choices.Count > 0) { got = b.choices[0].value; break; }
            return got == want;
        }
        PlayerMovement _movement;
        PlayerInteractor _interactor;
        ChildHands _hands;
        bool _pulling;
        StoryInteractable[] _interactables = new StoryInteractable[0];
        InputAction _nextLine;
        bool _black;
        float _defaultEye = -1f;
        Coroutine _run;
        readonly List<Coroutine> _beatRoutines = new List<Coroutine>();

        void Awake()
        {
            Beats.Clear();
            GetComponentsInChildren(true, Beats);
            if (childVoice == null) { childVoice = gameObject.AddComponent<AudioSource>(); childVoice.spatialBlend = 0f; childVoice.playOnAwake = false; }
            if (sfx == null) { sfx = gameObject.AddComponent<AudioSource>(); sfx.spatialBlend = 0f; sfx.playOnAwake = false; }
            _choiceCards = UIKit.GetOrAdd<ChoiceCards>(gameObject);
            _bell = UIKit.GetOrAdd<EmpathyBell>(gameObject);
            _screens = UIKit.GetOrAdd<StoryScreens>(gameObject);
            if (player && player.head)
            {
                if (view == null) view = UIKit.GetOrAdd<ViewEffects>(player.head.gameObject);
                if (heart == null) heart = UIKit.GetOrAdd<HeartMeter>(player.head.gameObject);
            }
            if (player) { _movement = player.GetComponent<PlayerMovement>(); _interactor = player.GetComponent<PlayerInteractor>(); _hands = player.GetComponent<ChildHands>(); }
            _interactables = FindObjectsByType<StoryInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _begin = new InputAction("Begin", InputActionType.Button);
            _begin.AddBinding("<Keyboard>/space"); _begin.AddBinding("<Keyboard>/e"); _begin.AddBinding("<Keyboard>/enter"); _begin.AddBinding("<Mouse>/leftButton");
            _begin.AddBinding("<XRController>{RightHand}/{TriggerButton}"); _begin.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
            _begin.AddBinding("<XRController>{RightHand}/{PrimaryButton}"); _begin.AddBinding("<Gamepad>/buttonSouth");
            _nextLine = new InputAction("Next Line", InputActionType.Button);
            _nextLine.AddBinding("<Keyboard>/space");
            _nextLine.AddBinding("<Keyboard>/enter");
            _nextLine.AddBinding("<XRController>{RightHand}/{PrimaryButton}");
            _nextLine.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable() { _nextLine?.Enable(); _begin?.Enable(); }
        void OnDisable() { _nextLine?.Disable(); _begin?.Disable(); }

        /// <summary>Cut the current subtitle short and go to the next line.</summary>
        public void NextLine() => _skipLine = true;

        IEnumerator Start()
        {
            // Wait for the rig to finish shrinking the player to child height.
            yield return new WaitForSeconds(0.6f);
            if (playOnStart) Play(startBeat);
        }

        public void Play(int fromBeat)
        {
            if (_run != null) StopCoroutine(_run);
            StopBeatRoutines();
            if (fader) fader.HideCard();
            if (fromBeat <= 0) _choices.Clear();
            ChoiceCards.ClearAll();
            if (subtitles) subtitles.Hide();
            if (_interactor) _interactor.SetHint(null);
            StopPull();
            AudioListener.volume = 1f;
            _run = StartCoroutine(RunFrom(Mathf.Clamp(fromBeat, 0, Mathf.Max(0, Beats.Count - 1))));
        }

        /// <summary>Stop everything and hold on a black screen with a message (the event's stop button). Play(0) starts again.</summary>
        public void Halt(string message)
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            StopBeatRoutines();
            ChoiceCards.ClearAll();
            if (subtitles) subtitles.Hide();
            if (_interactor) _interactor.SetHint(null);
            StopPull();
            if (heart) heart.Show(false);
            if (fader) { StartCoroutine(fader.FadeOut(0.5f)); if (!string.IsNullOrEmpty(message)) fader.ShowCard(message); }
            _black = true;
            CurrentIndex = -1;
        }

        /// <summary>True while a beat is playing.</summary>
        public bool IsPlaying => _run != null;

        /// <summary>A hard jolt in both controllers, for the push.</summary>
        public void PushRumble() => Haptics.Pulse(HandSide.Both, 0.8f, 0.25f);

        /// <summary>The current beat's Pulled By character takes the child's hand and starts dragging them. Call from a cue's On Cue Done or On Beat Start.</summary>
        public void StartPull()
        {
            var b = Current;
            if (b == null || b.pulledBy == null) return;
            _pulling = true;
            if (_hands) _hands.Pull(b.pulledBy);
        }

        void StopPull()
        {
            _pulling = false;
            if (_hands) _hands.Release();
        }

        /// <summary>Skip the rest of the current beat. Call from a button, a trigger or a UnityEvent.</summary>
        public void Next() => _skip = true;

        void Update()
        {
            if (_nextLine != null && _nextLine.WasPressedThisFrame()) NextLine();
            if (!enableDebugKeys) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.nKey.wasPressedThisFrame) Next();
            if (kb.rKey.wasPressedThisFrame) Play(0);
            for (int i = 0; i < 9; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame && i < Beats.Count) Play(i);
        }

        IEnumerator RunFrom(int index)
        {
            for (int i = index; i < Beats.Count; i++)
            {
                if (i != index && !Allowed(Beats[i])) continue;   // a branch the player didn't choose
                CurrentIndex = i;
                yield return RunBeat(Beats[i], i == index);
                if (pauseBetweenBeats > 0) yield return new WaitForSeconds(pauseBetweenBeats);
            }
            if (subtitles) subtitles.Hide();
            if (fader && !_black) yield return fader.FadeOut(2f);
            _black = true;
            onStoryFinished.Invoke();
            _run = null;
        }

        IEnumerator RunBeat(StoryBeat beat, bool first)
        {
            _skip = false;
            Debug.Log($"[Story] {beat}");

            // 1. Move the player.
            bool glide = beat.playerMove == PlayerMove.GlideAlongPath;
            bool teleport = beat.playerMove == PlayerMove.TeleportWithFade || beat.playerMove == PlayerMove.TeleportInstant
                            || (glide && beat.fadeToAnchorFirst);
            bool needsFade = first || beat.playerMove == PlayerMove.TeleportWithFade || (glide && beat.fadeToAnchorFirst);
            // Coming from a branch somewhere else (e.g. hiding in the bedroom): fade and move to where this beat starts.
            if (!first && !teleport && beat.playerAnchor && player && player.head)
            {
                Vector3 off = player.head.position - beat.playerAnchor.position; off.y = 0;
                if (off.magnitude > 1.5f) { teleport = true; needsFade = true; }
            }
            float fs = beat.fadeSecondsOverride > 0 ? beat.fadeSecondsOverride : fadeSeconds;
            bool white = beat.whiteFlash && needsFade && !first;
            if (white && fader && !_black)
            {
                StartCoroutine(SoundDip(0.15f, fs));
                yield return fader.FadeTo(Color.white, fs);
                if (!string.IsNullOrEmpty(beat.flashCard))
                {
                    fader.ShowMemoryCard(beat.flashCard);
                    float ct = 0; while (ct < 2.8f && !_skip) { ct += Time.deltaTime; yield return null; }
                    fader.HideCard();
                    yield return new WaitForSeconds(0.3f);
                }
            }
            else if (needsFade && fader && !_black) yield return fader.FadeOut(first ? 0f : fs);
            if (needsFade) _black = true;
            if (teleport && beat.playerAnchor) player.TeleportTo(beat.playerAnchor);
            else if (first)
            {
                // Jumping straight to this beat for testing: put the player where the beat starts.
                if (beat.playerAnchor) player.TeleportTo(beat.playerAnchor);
                else if (glide && beat.glidePath.Count > 0) player.TeleportTo(beat.glidePath[0]);
            }
            // While the screen is black, put everyone in place so nobody is seen sliding into position.
            if (first || _black) SnapActorsToFirstPositions(beat);
            if (beat.faceOnArrive && player && (teleport || first)) player.FaceNow(beat.faceOnArrive.position);
            if (_defaultEye < 0 && player) _defaultEye = player.childEyeHeight;
            if (player) player.SetEyeHeight(beat.eyeHeight > 0 ? beat.eyeHeight : _defaultEye, _black ? 0f : 0.9f);   // kneel / stand up smoothly

            if (_flashbackState != beat.flashback)
            {
                _flashbackState = beat.flashback; onFlashback.Invoke(beat.flashback);
                if (view) view.SetMemory(beat.flashback, _black);
            }
            if (view) view.SetDarkness(beat.darkness, _black);
            if (heart)
            {
                if (beat.heartAtStart >= 0f) heart.ResetHeart(beat.heartAtStart);
                heart.Show(beat.showHeart);
            }
            SetMuffled(beat.muffleVoices);
            if (_movement)
            {
                _movement.canWalk = beat.allowWalking && !glide;
                Vector3 centre = beat.playerAnchor ? beat.playerAnchor.position : player.head.position;
                _movement.SetArea(centre, glide ? 0f : beat.roamRadius);
            }
            if (beat.interactTarget) beat.interactTarget.ResetUse();
            // The thing to use is offered once the dialogue is over (or straight away if the action comes first).
            bool offerNow = beat.playerActionBeforeDialogue || beat.lines.Count == 0;
            foreach (var it in _interactables) if (it) it.Available = !it.onlyWhenStoryAsks || (it == beat.interactTarget && offerNow);
            if (_interactor) _interactor.SetHint(null);
            beat.onBeatStart.Invoke();
            _lookBeat = beat;
            if (beat.desktopLookAt) StartBeatRoutine(LookAtWhileBeat(beat, beat.desktopLookAt));
            if (beat.beatSound && sfx) sfx.PlayOneShot(beat.beatSound);

            var cardList = new List<string>();
            string echo = EchoText(beat);
            if (beat.screen != ScreenKind.None && _screens && player && player.head)
            {
                // a full screen (start, warning, end): on black, the echoes go under the end message
                if (fader && !_black) yield return fader.FadeOut(fs);
                _black = true;
                if (fader) fader.HideCard();
                yield return _screens.Show(beat.screen, player.head, echo, beat.cardSeconds, () => _skip, EchoClips(beat));
                if (_screens.RestartRequested) { StartCoroutine(RestartNextFrame()); yield break; }
                echo = null;
            }
            if (!string.IsNullOrEmpty(echo)) cardList.Add(echo);
            if (beat.cards != null) cardList.AddRange(beat.cards);
            if (cardList.Count > 0)
            {
                if (fader && !_black) yield return fader.FadeOut(fs);
                _black = true;
                foreach (var card in cardList)
                {
                    if (_skip) break;
                    if (fader) fader.ShowCard(beat.cardsWaitForUse ? card + "\n\n<size=26><i>Pull the trigger to continue</i></size>" : card);
                    float t = 0;
                    if (beat.cardsWaitForUse)
                    {
                        yield return new WaitForSeconds(0.8f);   // so a press from the last visitor doesn't skip it
                        while (!_skip && !_begin.WasPressedThisFrame()) yield return null;
                    }
                    else while (t < beat.cardSeconds && !_skip) { t += Time.deltaTime; yield return null; }
                    if (fader) fader.HideCard();
                    yield return new WaitForSeconds(0.4f);
                }
            }
            else if (_black && !beat.stayBlack && fader && beat.screen == ScreenKind.None)
            {
                if (white) StartCoroutine(SoundDip(1f, fadeSeconds * 2f));
                yield return fader.FadeIn(white ? fadeSeconds * 2f : fadeSeconds);
                _black = false;
            }
            if (!white && AudioListener.volume < 1f) AudioListener.volume = 1f;

            // 2. Run characters, player movement and rumble side by side.
            var running = new HashSet<string>();
            Track(running, "cues", RunCues(beat));
            if (beat.playerMove == PlayerMove.GlideAlongPath) Track(running, "glide", beat.pulledBy ? Pulled(beat, running) : Glide(beat));
            if (beat.armTugRumble) StartBeatRoutine(TugWhile(beat, running));

            // 3. Dialogue and the player's action, in the order the beat asks for.
            if (beat.playerActionBeforeDialogue)
            {
                yield return WaitForAdvance(beat);
                if (!_skip) yield return RunDialogue(beat);
            }
            else
            {
                yield return RunDialogue(beat);
                while (running.Count > 0 && !_skip) yield return null;
                if (!_skip) yield return WaitForAdvance(beat);
            }

            while (running.Count > 0 && !_skip) yield return null;
            while (ShoeFumble.AnyFumbling && !_skip) yield return null;   // the child is still fighting with the laces

            // Before a choice or a bell, everything that moves the player or turns their view stops,
            // so they can look at and point at the cards freely.
            bool asks = (beat.choices.Count > 0 && !string.IsNullOrEmpty(beat.choiceKey)) || !string.IsNullOrEmpty(beat.empathyGuide);
            if (asks && !_skip)
            {
                _lookBeat = null;                       // stop turning the view towards the beat's Desktop Look At
                StopBeatRoutines();
                if (_movement) _movement.canWalk = false;
                yield return null;
            }

            // 4. A choice at the end of the beat (cards in front of the player).
            if (beat.choices.Count > 0 && !string.IsNullOrEmpty(beat.choiceKey))
            {
                if (subtitles) subtitles.Hide();
                int picked = 0;
                if (!_skip) yield return _choiceCards.Ask(player, beat.choices, beat.choiceSeconds, i => picked = i, () => _skip);
                var opt = beat.choices[Mathf.Clamp(picked, 0, beat.choices.Count - 1)];
                _choices[beat.choiceKey] = opt.value;
                if (heart) heart.Hurt(opt.hurt);
                Debug.Log($"[Story] chose {beat.choiceKey}={opt.value}");
            }

            // 5. The empathy guide: a bell the player must tap before the story goes on.
            if (!string.IsNullOrEmpty(beat.empathyGuide) && !_skip)
            {
                if (subtitles) subtitles.Hide();
                yield return _bell.Run(player, _interactor, beat.empathyGuide, () => _skip, beat.empathyGuideClip);
            }

            if (_skip) { StopBeatRoutines(); FinishInstantly(beat); }
            StopPull();
            _lookBeat = null;
            if (subtitles) subtitles.Hide();
            beat.onBeatEnd.Invoke();
        }

        // ---------- pieces ----------

        StoryBeat _lookBeat, _lookRunning;
        Transform _lookTarget;
        IEnumerator LookAtWhileBeat(StoryBeat beat, Transform target)
        {
            _lookTarget = target; _lookRunning = beat;
            while (_lookTarget && player && _lookBeat == beat) { player.LookTowards(_lookTarget.position, 1.5f); yield return null; }
            if (_lookRunning == beat) _lookRunning = null;
        }

        /// <summary>A line's Look At: turn the view to it (the beat's own look comes back after the last line).</summary>
        void LookForLine(StoryBeat beat, Transform target)
        {
            if (target == null || _lookBeat != beat) return;
            if (_lookRunning == beat) _lookTarget = target;
            else StartBeatRoutine(LookAtWhileBeat(beat, target));
        }

        IEnumerator RunCues(StoryBeat beat)
        {
            for (int i = 0; i < beat.actorCues.Count; i++)
            {
                var cue = beat.actorCues[i];
                if (_skip) yield break;
                if (cue.delay > 0) yield return new WaitForSeconds(cue.delay);
                if (cue.actor == null) { cue.onCueDone.Invoke(); continue; }
                // A walk straight into another walk (same person, no delay) carries on without stopping.
                var next = i + 1 < beat.actorCues.Count ? beat.actorCues[i + 1] : null;
                bool keepGoing = cue.action == CueAction.WalkTo && cue.waitUntilDone && next != null && next.actor == cue.actor
                                 && next.action == CueAction.WalkTo && next.delay <= 0f;
                IEnumerator work = CueRoutine(cue, keepGoing);
                if (cue.waitUntilDone) yield return work;
                else StartBeatRoutine(work);
            }
        }

        IEnumerator CueRoutine(ActorCue cue, bool keepGoing = false)
        {
            var a = cue.actor;
            switch (cue.action)
            {
                case CueAction.SnapTo: a.gameObject.SetActive(true); a.SnapTo(cue.target); break;
                case CueAction.StartAt:
                    if (cue.target && (!a.gameObject.activeSelf || Vector3.Distance(Flat(a.transform.position), Flat(cue.target.position)) > 0.5f)) a.SnapTo(cue.target);
                    a.gameObject.SetActive(true);
                    break;
                case CueAction.WalkTo:
                    a.gameObject.SetActive(true);
                    a.Trigger(cue.animTrigger);
                    yield return a.WalkTo(cue.target, cue.speed, !keepGoing);
                    break;
                case CueAction.FacePlayer: if (player && player.head) yield return a.FaceTowards(player.head.position); break;
                case CueAction.AnimTrigger: a.Trigger(cue.animTrigger); break;
                case CueAction.Show: a.gameObject.SetActive(true); break;
                case CueAction.Hide: a.gameObject.SetActive(false); break;
                case CueAction.Shove: yield return a.ShoveTo(cue.target, cue.speed > 0 ? cue.speed : 0.3f); break;
            }
            cue.onCueDone.Invoke();
        }

        IEnumerator Glide(StoryBeat beat)
        {
            if (beat.glideDelay > 0) yield return new WaitForSeconds(beat.glideDelay);
            // Face the way we're going, unless the beat has its own look (then that wins, e.g. Mummy and Daddy as I come out of my room)
            yield return player.GlideAlong(beat.glidePath, beat.glideSpeed, beat.desktopLookAt == null);
            // In the headset the view can't be turned for the player: on arrival, turn the whole rig once so they face the beat's look
            if (beat.desktopLookAt && player.HeadsetActive && _lookBeat == beat) player.FaceNow(beat.desktopLookAt.position);
        }

        /// <summary>Dragged by the hand: trail behind the puller while their cues run, then settle on the last path point.</summary>
        IEnumerator Pulled(StoryBeat beat, HashSet<string> running)
        {
            var who = beat.pulledBy.transform;
            while (!_pulling)
            {
                if (_skip || !running.Contains("cues")) { StartPull(); break; }   // nobody called StartPull: start once the cues are done
                yield return null;
            }
            while (running.Contains("cues") && !_skip)
            {
                Vector3 head = player.head.position; head.y = 0;
                Vector3 side = who.position - who.right * 0.4f;   // walk at Daddy's left side, a little behind
                Vector3 to = side - head; to.y = 0;
                float slack = to.magnitude - beat.pullDistance;
                if (slack > 0.01f)
                {
                    float step = Mathf.Min(slack, Mathf.Max(slack * 6f, 0.5f) * Time.deltaTime, 2.2f * Time.deltaTime);
                    player.rigRoot.position += to.normalized * step;
                }
                // look at Daddy while he pulls, unless a line is turning the view somewhere else (e.g. back at the lost shoe)
                if (!(_lookRunning == beat && _lookTarget)) player.LookTowards(who.position + Vector3.up * 1.2f);
                yield return null;
            }
            if (beat.glidePath.Count > 0)
            {
                var last = new List<Transform> { beat.glidePath[beat.glidePath.Count - 1] };
                yield return player.GlideAlong(last, 0.8f, false);
            }
            // still holding hands: the hand is let go when the beat ends (side by side at the lift until then)
        }

        IEnumerator TugWhile(StoryBeat beat, HashSet<string> running)
        {
            yield return new WaitForSeconds(beat.glideDelay);
            while (!_skip && (running.Contains("glide") || running.Contains("cues")))
                yield return Haptics.Tugging(beat.tugHand, beat.tugStrength, 0.6f);
        }

        IEnumerator RunDialogue(StoryBeat beat)
        {
            bool lineLooks = false;
            foreach (var line in beat.lines)
            {
                if (_skip) break;
                if (line.lookAt) { LookForLine(beat, line.lookAt); lineLooks = true; if (line.turnClockwise && player) player.StartCoroutine(player.TurnClockwiseTo(line.lookAt.position)); }
                if (line.delayBefore > 0) yield return new WaitForSeconds(line.delayBefore);
                bool hasText = !string.IsNullOrEmpty(line.text);
                bool parent = line.speaker == Speaker.Daddy || line.speaker == Speaker.Mommy;
                var who = line.thought ? null : ActorFor(line.speaker);
                if (subtitles && hasText) subtitles.Show(line.speaker, line.text, who ? who.transform : null, line.thought, beat.muffleVoices && parent);
                if (heart && line.hurt > 0f) heart.Hurt(line.hurt);
                if (heart && line.mendsHeart) heart.Mend();
                _skipLine = false;
                AudioSource src = null;

                float duration = hasText ? EstimateSeconds(line.text) : line.placeholderSeconds;
                if (line.clip)
                {
                    src = VoiceFor(line.speaker);
                    if (src) src.PlayOneShot(line.clip);
                    duration = line.clip.length;
                }
                if (line.rumble) Haptics.Pulse(HandSide.Both, 0.9f, Mathf.Min(duration, 0.6f));
                var speaker = line.thought ? null : ActorFor(line.speaker);
                if (speaker) speaker.Speak(duration, IsShouting(line.text));
                // the loudest shouting in a memory, when the heart is already badly hurt: the edges go dark and the world goes muffled
                if (beat.flashback && parent && heart && heart.Hurt01 >= 0.45f && IsShouting(line.text))
                {
                    if (view) view.Peak(duration + 0.3f);
                    _peakUntil = Time.time + duration + 0.3f;
                    Haptics.Pulse(HandSide.Both, 0.35f, 0.3f);
                }

                float t = 0, total = duration + line.holdAfter;
                while (t < total && !_skip && !_skipLine) { t += Time.deltaTime; yield return null; }
                if (_skipLine && src) src.Stop();
                if (speaker) speaker.StopSpeaking();
                _skipLine = false;
                if (subtitles) subtitles.Hide();
            }
            // back to the beat's own look (or free)
            if (lineLooks && _lookBeat == beat && _lookRunning == beat) _lookTarget = beat.desktopLookAt;
        }

        IEnumerator WaitForAdvance(StoryBeat beat)
        {
            float t = 0, lookDown = 0;
            if (beat.advanceWhen == AdvanceWhen.PlayerInteracts && beat.interactTarget)
            {
                if (beat.interactAfterSeconds > 0f)
                {
                    beat.interactTarget.Available = false;
                    float w = 0; while (w < beat.interactAfterSeconds && !_skip) { w += Time.deltaTime; yield return null; }
                }
                beat.interactTarget.Available = true;
                if (_interactor && beat.hintAfterSeconds <= 0f && !string.IsNullOrEmpty(beat.interactHint)) _interactor.SetHint(beat.interactHint);
            }
            bool timeout() => beat.fallbackTimeout > 0 && t >= beat.fallbackTimeout;
            while (!_skip)
            {
                t += Time.deltaTime;
                switch (beat.advanceWhen)
                {
                    case AdvanceWhen.AfterEverythingPlays: yield break;
                    case AdvanceWhen.AfterSeconds: if (t >= beat.seconds) yield break; break;
                    case AdvanceWhen.PlayerGrabs:
                        if (beat.grabTarget == null || beat.grabTarget.isSelected || timeout()) yield break; break;
                    case AdvanceWhen.PlayerLooksDown:
                        lookDown = player.LookDownAmount >= beat.lookDownThreshold ? lookDown + Time.deltaTime : 0;
                        if (lookDown >= beat.lookDownHoldSeconds || timeout()) yield break; break;
                    case AdvanceWhen.PlayerReachesPoint:
                        if (beat.reachPoint == null || timeout()) yield break;
                        Vector3 d = player.head.position - beat.reachPoint.position; d.y = 0;
                        if (d.magnitude <= beat.reachRadius) yield break; break;
                    case AdvanceWhen.PlayerInteracts:
                        if (beat.interactTarget == null || beat.interactTarget.WasUsed || timeout())
                        {
                            if (_interactor) _interactor.SetHint(null);
                            yield break;
                        }
                        if (_interactor && t >= beat.hintAfterSeconds && !string.IsNullOrEmpty(beat.interactHint)) _interactor.SetHint(beat.interactHint);
                        break;
                    case AdvanceWhen.ManualOnly: break;
                }
                yield return null;
            }
        }

        // ---------- helpers ----------

        /// <summary>The lines of a beat's Choice Echoes that match what the player chose, joined into one card.</summary>
        IEnumerator RestartNextFrame() { yield return null; Play(0); }

        /// <summary>The voiceovers of the echo lines that match the player's choices, in the same order as EchoText.</summary>
        List<AudioClip> EchoClips(StoryBeat beat)
        {
            var list = new List<AudioClip>();
            if (beat.choiceEchoes == null) return list;
            for (int i = 0; i < beat.choiceEchoes.Length; i++)
            {
                string e = beat.choiceEchoes[i];
                if (string.IsNullOrEmpty(e)) continue;
                int bar = e.IndexOf('|'), eq = e.IndexOf('=');
                if (bar < 0 || eq < 0 || eq > bar) continue;
                if (Choice(e.Substring(0, eq).Trim()) != e.Substring(eq + 1, bar - eq - 1).Trim()) continue;
                list.Add(beat.choiceEchoClips != null && i < beat.choiceEchoClips.Length ? beat.choiceEchoClips[i] : null);
            }
            return list;
        }

        string EchoText(StoryBeat beat)
        {
            if (beat.choiceEchoes == null || beat.choiceEchoes.Length == 0) return null;
            var sb = new System.Text.StringBuilder();
            foreach (var e in beat.choiceEchoes)
            {
                if (string.IsNullOrEmpty(e)) continue;
                int bar = e.IndexOf('|'), eq = e.IndexOf('=');
                if (bar < 0 || eq < 0 || eq > bar) continue;
                string key = e.Substring(0, eq).Trim(), val = e.Substring(eq + 1, bar - eq - 1).Trim();
                if (Choice(key) != val) continue;
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append(e.Substring(bar + 1).Trim());
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        IEnumerator SoundDip(float to, float seconds)
        {
            float from = AudioListener.volume;
            for (float t = 0; t < seconds; t += Time.deltaTime) { AudioListener.volume = Mathf.Lerp(from, to, t / seconds); yield return null; }
            AudioListener.volume = to;
        }

        /// <summary>Mommy and Daddy's voices as if through a wall.</summary>
        bool _beatMuffled;
        void SetMuffled(bool on) { _beatMuffled = on; ApplyMuffle(); }

        void LateUpdate()
        {
            bool peak = Time.time < _peakUntil;
            float want = _beatMuffled ? 650f : peak ? 1400f : 22000f;
            if (Mathf.Abs(want - _muffleNow) > 1f) ApplyMuffle();
        }
        float _muffleNow = 22000f;

        void ApplyMuffle()
        {
            bool peak = Time.time < _peakUntil;
            _muffleNow = _beatMuffled ? 650f : peak ? 1400f : 22000f;
            bool on = _muffleNow < 20000f;
            foreach (var a in actors)
            {
                if (a == null || a.voice == null) continue;
                var lp = a.voice.GetComponent<AudioLowPassFilter>();
                if (lp == null) { if (!on) continue; lp = a.voice.gameObject.AddComponent<AudioLowPassFilter>(); }
                lp.cutoffFrequency = _muffleNow;
                lp.enabled = on;
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void SnapActorsToFirstPositions(StoryBeat beat)
        {
            // When jumping straight to a beat, put each actor where this beat expects them to start.
            bool leading = true;
            foreach (var cue in beat.actorCues)
            {
                if (cue.actor && cue.target && (cue.action == CueAction.SnapTo || cue.action == CueAction.StartAt)) cue.actor.SnapTo(cue.target);
                // Show / Hide right at the start of the beat happen while it's still black too.
                if (cue.delay > 0f || cue.action == CueAction.WalkTo || cue.action == CueAction.Shove || cue.action == CueAction.FacePlayer) leading = false;
                if (leading && cue.actor && cue.action == CueAction.Show) cue.actor.gameObject.SetActive(true);
                if (leading && cue.actor && cue.action == CueAction.Hide) cue.actor.gameObject.SetActive(false);
            }
        }

        void FinishInstantly(StoryBeat beat)
        {
            foreach (var cue in beat.actorCues)
            {
                if (cue.actor == null) continue;
                if ((cue.action == CueAction.WalkTo || cue.action == CueAction.SnapTo || cue.action == CueAction.StartAt || cue.action == CueAction.Shove) && cue.target) { cue.actor.gameObject.SetActive(true); cue.actor.SnapTo(cue.target); }
                if (cue.action == CueAction.Hide) cue.actor.gameObject.SetActive(false);
                if (cue.action == CueAction.Show) cue.actor.gameObject.SetActive(true);
            }
            if (beat.playerMove == PlayerMove.GlideAlongPath && beat.glidePath.Count > 0)
                player.TeleportTo(beat.glidePath[beat.glidePath.Count - 1]);
        }

        StoryActor ActorFor(Speaker who)
        {
            if (who != Speaker.Daddy && who != Speaker.Mommy) return null;
            foreach (var a in actors) if (a && a.who == who && a.isActiveAndEnabled) return a;
            return null;
        }

        /// <summary>Shouting = an exclamation mark, or mostly capital letters.</summary>
        static bool IsShouting(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (text.Contains("!")) return true;
            int upper = 0, letters = 0;
            foreach (char c in text) if (char.IsLetter(c)) { letters++; if (char.IsUpper(c)) upper++; }
            return letters > 0 && upper > letters * 0.6f;
        }

        AudioSource VoiceFor(Speaker who)
        {
            if (who == Speaker.Child || who == Speaker.Narrator) return childVoice;
            foreach (var a in actors) if (a && a.who == who) return a.voice;
            return childVoice;
        }

        static float EstimateSeconds(string text)
        {
            if (string.IsNullOrEmpty(text)) return 1f;
            int words = text.Split(' ').Length;
            return Mathf.Max(1.6f, words * 0.38f);
        }

        void Track(HashSet<string> running, string key, IEnumerator routine)
        {
            running.Add(key);
            StartBeatRoutine(Wrap(routine, () => running.Remove(key)));
        }

        static IEnumerator Wrap(IEnumerator routine, System.Action done)
        {
            yield return routine;
            done();
        }

        void StartBeatRoutine(IEnumerator r) => _beatRoutines.Add(StartCoroutine(r));

        void StopBeatRoutines()
        {
            foreach (var c in _beatRoutines) if (c != null) StopCoroutine(c);
            _beatRoutines.Clear();
            // Actors run nested coroutines on the manager, so stopping here stops them too.
        }
    }
}
