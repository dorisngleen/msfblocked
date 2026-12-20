using System.Collections.Generic;
using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ChildPOV.EditorTools
{
    /// <summary>
    /// Menu: Child POV > Build Greybox Scene.
    /// Builds a stand-in of the apartment from the screenshots (living room, child's bedroom, dining/kitchen with
    /// moving boxes, hallway, front door, outside corridor, lift), the child-height XR rig, placeholder Mommy and
    /// Daddy, and all 9 storyboard beats already wired up. Re-run it any time; it overwrites the greybox scene only.
    ///
    /// Map (metres, seen from above, +Z = north):
    ///
    ///   z=10 +----------------+-----------------+
    ///        |  LIVING ROOM   |  CHILD BEDROOM  |
    ///        |                |                 |
    ///   z=5.6|                +--door-----------+
    ///        |  DINING        |   HALLWAY       D  front door (x=11)  ---- corridor ---- [LIFT] (x=19)
    ///   z=3.2|  + KITCHEN     +-----------------+
    ///        |                |  (parents' rm)  |
    ///   z=0  +----------------+-----------------+
    ///       x=0             x=5.2              x=11
    /// </summary>
    public static class GreyboxSceneBuilder
    {
        const string Root = "Assets/ChildPOV";
        const string ScenePath = Root + "/Scenes/ChildPOV_Greybox.unity";
        const string MatFolder = Root + "/Materials";
        const float H = 2.7f;      // ceiling height
        const bool UseFurniturePack = false;
        const float T = 0.12f;     // wall thickness

        static Dictionary<string, Material> _mats;

        [MenuItem("Child POV/Build Greybox Scene", priority = 0)]
        public static void Build()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild the scene?",
                    "This replaces " + ScenePath + " and throws away any changes made to it by hand.\n\n" +
                    "You only need this once. After that, changes come in already made to the scene when you pull.",
                    "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Directory.CreateDirectory(MatFolder);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeMaterials();

            // ---------- lighting ----------
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.76f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.52f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.32f, 0.30f);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 0.6f; sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);

            var env = new GameObject("Environment (greybox - replace with friend's scene)").transform;
            var apt = Group("Apartment", env);
            var outside = Group("Outside Corridor + Lift", env);

            BuildShell(apt);
            BuildLivingRoom(Group("Living Room", apt));
            BuildBedroom(Group("Child Bedroom", apt));
            BuildDiningKitchen(Group("Dining + Kitchen", apt));
            var hall = Group("Hallway", apt);
            BuildHallway(hall);
            var frontDoor = BuildFrontDoor(hall);
            var shoes = BuildShoes(apt);
            var liftDoors = BuildCorridorAndLift(outside);

            // ---------- real furniture (Furniture Mega Pack), if it's in the project ----------
            // Off: Doris prefers the low-poly greybox furniture. Set UseFurniturePack = true to bring the pack back.
            var placed = UseFurniturePack ? RealAssets.Dress(env) : new Dictionary<string, Bounds>();
            if (placed.TryGetValue("Dining table", out var table))
            {
                float top = table.max.y;
                var box = shoes.oldShoesOnTable.transform;
                box.position = new Vector3(box.position.x, top + 0.065f, box.position.z);
                foreach (var t in env.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Moving Box (on table)")
                        t.position = new Vector3(t.position.x, top + t.localScale.y / 2 + 0.002f, t.position.z);
            }

            // ---------- lights ----------
            PointLight("Light Living", new Vector3(2.6f, 2.5f, 7.8f), 7f, apt);
            PointLight("Light Bedroom", new Vector3(8.1f, 2.5f, 7.8f), 6f, apt);
            PointLight("Light Dining", new Vector3(2.6f, 2.5f, 2.8f), 7f, apt);
            PointLight("Light Hallway", new Vector3(8.0f, 2.5f, 4.4f), 5f, apt);
            PointLight("Light Corridor A", new Vector3(13.5f, 2.5f, 4.1f), 5f, outside);
            PointLight("Light Corridor B", new Vector3(17.0f, 2.5f, 4.1f), 5f, outside);
            PointLight("Light Lift", new Vector3(20.1f, 2.4f, 4.1f), 3f, outside);

            // ---------- player ----------
            var rig = BuildPlayerRig(out var head);
            shoes.shoesBox.player = rig; shoes.plush.player = rig;
            BuildHeadUI(head, out var subtitles, out var fader);

            // ---------- characters ----------
            var cast = Group("Characters (placeholders - replace with friend's models)", null);
            var dad = BuildActor("Daddy", Speaker.Daddy, 1.75f, Col("DadShirt"), Col("DadPants"), Col("DadHair"), cast);
            var mom = BuildActor("Mommy", Speaker.Mommy, 1.62f, Col("MomCardigan"), Col("MomPants"), Col("MomHair"), cast);

            // ---------- story ----------
            var wp = Group("Waypoints", null);
            var storyGo = new GameObject("Story");
            var story = storyGo.AddComponent<StoryManager>();
            story.player = rig; story.subtitles = subtitles; story.fader = fader;
            story.actors = new List<StoryActor> { dad, mom };
            BuildBeats(story, wp, dad, mom, frontDoor, liftDoors, shoes);

            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            Selection.activeGameObject = storyGo;
            Debug.Log("[Child POV] Greybox scene built at " + ScenePath + ". Press Play: hold right mouse to look, N skips a beat, 1-9 jumps to a beat. Save the scene (Ctrl+S) and commit it.");
        }

        // =====================================================================
        // Story beats (one per storyboard panel)
        // =====================================================================

        struct ShoeProps { public XRGrabInteractable oldShoesOnTable; public GameObject lostShoe; public StoryProp shoesBox; public StoryProp plush; }

        /// <summary>
        /// The story, following the key visual video:
        /// packing -> voices in the dark -> the fight (watched from the hallway) -> Daddy pushes Mommy and leaves ->
        /// Mommy takes me -> shoes at the door -> dragged to the lift -> in the lift -> back at the table -> end cards.
        /// Everything from the voices to the lift is a memory (warm tint).
        /// </summary>
        static void BuildBeats(StoryManager story, Transform wp, StoryActor dad, StoryActor mom, SwingDoor door, SlidingDoors lift, ShoeProps props)
        {
            Transform W(string n, float x, float z, float yaw) { var t = new GameObject(n).transform; t.SetParent(wp); t.position = new Vector3(x, 0, z); t.rotation = Quaternion.Euler(0, yaw, 0); return t; }

            // Child
            var pTable = W("Child - at the packing table", 2.6f, 1.75f, 0);
            var pWatch = W("Child - by bedroom door, watching the fight", 6.1f, 5.0f, -95);
            var pPull1 = W("Child - pulled down the hallway", 7.8f, 4.35f, 90);
            var pShoes = W("Child - at front door, shoes", 9.75f, 4.25f, 90);
            var pOut1 = W("Child - out the door", 10.7f, 4.15f, 90);
            var pOut2 = W("Child - corridor start", 12.0f, 4.1f, 90);
            var pOut3 = W("Child - corridor", 13.6f, 4.1f, 90);
            var pLiftFront = W("Child - in front of lift", 17.7f, 4.1f, 90);
            var pInLift = W("Child - inside lift", 20.5f, 4.45f, -90);
            // Mommy
            var mPeek = W("Mommy - calling from the hallway", 4.9f, 4.6f, -141);
            var mFight = W("Mommy - fight spot", 4.7f, 4.8f, -90);
            var mPushed = W("Mommy - pushed back", 5.2f, 4.75f, -90);
            var mAround = W("Mommy - steps round", 5.9f, 4.25f, 90);
            var mToKid = W("Mommy - goes to child", 6.6f, 4.6f, -51);
            var mDoor = W("Mommy - at front door", 10.5f, 3.85f, -90);
            var mOut = W("Mommy - corridor", 14.4f, 4.0f, 90);
            var mLift = W("Mommy - at lift", 18.4f, 3.8f, 90);
            var mInLift = W("Mommy - inside lift, pressing buttons", 20.6f, 3.6f, -70);
            // Daddy
            var dFight = W("Daddy - fight spot", 3.7f, 4.7f, 90);
            var dLunge = W("Daddy - after pushing", 4.0f, 4.72f, 90);
            var dHall1 = W("Daddy - storming off 1", 4.9f, 4.2f, 90);
            var dHall2 = W("Daddy - storming off 2", 6.2f, 4.0f, 90);
            var dDoor = W("Daddy - front door", 10.5f, 4.1f, 90);
            var dGone = W("Daddy - gone", 12.2f, 4.1f, 90);

            StoryBeat Beat(int n, string name, string desc)
            {
                var go = new GameObject($"{n:00} {name}");
                go.transform.SetParent(story.transform);
                var b = go.AddComponent<StoryBeat>();
                b.storyboardPanel = n; b.description = desc;
                return b;
            }
            ActorCue Cue(StoryActor a, CueAction act, Transform target = null, string trig = null, float delay = 0, bool wait = true, float speed = 0)
                => new ActorCue { actor = a, action = act, target = target, animTrigger = trig, delay = delay, waitUntilDone = wait, speed = speed };
            DialogueLine Line(Speaker s, string text, float delay = 0, bool rumble = false)
                => new DialogueLine { speaker = s, text = text, delayBefore = delay, rumble = rumble };
            void On(UnityEngine.Events.UnityEvent e, UnityEngine.Events.UnityAction a) => UnityEventTools.AddVoidPersistentListener(e, a);

            // 1 - packing
            var b1 = Beat(1, "Packing - the Old Shoes box", "I pack at our round table. In front of me is a box marked 'Old shoes'. Mommy calls from the hallway: the movers are here.");
            b1.playerMove = PlayerMove.TeleportWithFade; b1.playerAnchor = pTable;
            On(b1.onBeatStart, door.Close); On(b1.onBeatStart, props.shoesBox.ResetToStart); On(b1.onBeatStart, props.plush.ResetToStart);
            UnityEventTools.AddBoolPersistentListener(b1.onBeatStart, props.lostShoe.SetActive, false);
            b1.actorCues.Add(Cue(dad, CueAction.Hide));
            b1.actorCues.Add(Cue(mom, CueAction.SnapTo, mPeek));
            b1.actorCues.Add(Cue(mom, CueAction.Show));
            b1.lines.Add(Line(Speaker.Mommy, "Eh, faster leh! Movers are here liao..", 2.5f));
            b1.advanceWhen = AdvanceWhen.PlayerGrabs; b1.grabTarget = props.oldShoesOnTable; b1.fallbackTimeout = 25f;

            // 2 - black screen, voices only
            var b2 = Beat(2, "Voices in the dark", "Black screen. I only hear them.");
            b2.playerMove = PlayerMove.TeleportWithFade; b2.playerAnchor = pWatch; b2.stayBlack = true; b2.flashback = true;
            b2.fadeSecondsOverride = 1.2f;
            On(b2.onBeatStart, props.shoesBox.ResetToStart); On(b2.onBeatStart, props.plush.Hold);
            b2.actorCues.Add(Cue(dad, CueAction.SnapTo, dFight)); b2.actorCues.Add(Cue(dad, CueAction.Show));
            b2.actorCues.Add(Cue(mom, CueAction.SnapTo, mFight)); b2.actorCues.Add(Cue(mom, CueAction.Show));
            b2.lines.Add(Line(Speaker.Mommy, "Where do you always go, why are you always out?", 1.0f));
            b2.lines.Add(Line(Speaker.Daddy, "I'm outside trying to put food on the table and caring for our bloody family lah!", 0.3f));
            b2.advanceWhen = AdvanceWhen.AfterSeconds; b2.seconds = 0.5f;

            // 3 - the fight, from the hallway, holding my plush
            var b3 = Beat(3, "The fight", "I peek from the hallway, holding my yellow plush. They are very loud and scary.");
            b3.playerMove = PlayerMove.StayPut; b3.playerAnchor = pWatch; b3.flashback = true;
            On(b3.onBeatStart, props.plush.Hold);
            b3.actorCues.Add(Cue(dad, CueAction.SnapTo, dFight)); b3.actorCues.Add(Cue(mom, CueAction.SnapTo, mFight));
            b3.actorCues.Add(Cue(dad, CueAction.Show)); b3.actorCues.Add(Cue(mom, CueAction.Show));
            b3.actorCues.Add(Cue(mom, CueAction.AnimTrigger, null, "Shout", 0.5f));
            b3.actorCues.Add(Cue(dad, CueAction.AnimTrigger, null, "Shout", 3.5f));
            b3.lines.Add(Line(Speaker.Mommy, "Walao, you can't even pick your son up from school... what kind of husband are you??", 0.6f));
            b3.lines.Add(Line(Speaker.Daddy, "It was one bloody time, stop bringing it up leh!", 0.2f));

            // 4 - Daddy pushes Mommy and storms out (same spot, no fade)
            var b4 = Beat(4, "Daddy pushes Mommy and storms out", "Daddy shoves Mommy, then stomps off down the hallway and slams the front door.");
            b4.playerMove = PlayerMove.StayPut; b4.playerAnchor = pWatch; b4.flashback = true;
            b4.actorCues.Add(Cue(dad, CueAction.SnapTo, dFight)); b4.actorCues.Add(Cue(mom, CueAction.SnapTo, mFight));
            b4.actorCues.Add(Cue(dad, CueAction.AnimTrigger, null, "Push", 0.3f));
            b4.actorCues.Add(Cue(dad, CueAction.Shove, dLunge, null, 0, false, 0.25f));
            var shoved = Cue(mom, CueAction.Shove, mPushed, null, 0.12f, true, 0.35f);
            On(shoved.onCueDone, story.PushRumble);
            b4.actorCues.Add(shoved);
            b4.actorCues.Add(Cue(dad, CueAction.WalkTo, dHall1, "Stomp", 1.0f, true, 1.9f));
            b4.actorCues.Add(Cue(dad, CueAction.WalkTo, dHall2, null, 0, true, 1.9f));
            var dadAtDoor = Cue(dad, CueAction.WalkTo, dDoor, null, 0, true, 1.9f);
            On(dadAtDoor.onCueDone, door.Open);
            b4.actorCues.Add(dadAtDoor);
            b4.actorCues.Add(Cue(dad, CueAction.WalkTo, dGone, null, 0.4f, true, 1.9f));
            var dadGone = Cue(dad, CueAction.Hide);
            On(dadGone.onCueDone, door.Slam);
            b4.actorCues.Add(dadGone);

            // 5 - Mommy takes me; I drop my plush
            var b5 = Beat(5, "Mommy - Let's go", "My plush falls at Mommy's feet. She grabs my arm and pulls me to the front door.");
            b5.playerMove = PlayerMove.GlideAlongPath; b5.playerAnchor = pWatch;
            b5.glidePath.Add(pPull1); b5.glidePath.Add(pShoes);
            b5.glideDelay = 4.0f; b5.glideSpeed = 0.9f; b5.armTugRumble = true; b5.flashback = true;
            On(b5.onBeatStart, props.plush.Drop);
            b5.actorCues.Add(Cue(mom, CueAction.SnapTo, mPushed));
            b5.actorCues.Add(Cue(mom, CueAction.FacePlayer, null, null, 1.0f));
            b5.actorCues.Add(Cue(mom, CueAction.WalkTo, mAround, null, 0, true, 1.3f));
            b5.actorCues.Add(Cue(mom, CueAction.WalkTo, mToKid, null, 0, true, 1.2f));
            b5.actorCues.Add(Cue(mom, CueAction.AnimTrigger, null, "Grab"));
            b5.actorCues.Add(Cue(mom, CueAction.WalkTo, mDoor, null, 1.0f, true, 1.0f));
            b5.lines.Add(Line(Speaker.Mommy, "Let's go.", 2.2f, true));

            // 6 - shoes at the front door
            var b6 = Beat(6, "Shoes at the door", "I look down at my shoes and ask Mommy to tie them. She tells me to hurry.");
            b6.playerMove = PlayerMove.StayPut; b6.playerAnchor = pShoes; b6.flashback = true;
            b6.actorCues.Add(Cue(mom, CueAction.SnapTo, mDoor));
            b6.actorCues.Add(Cue(mom, CueAction.FacePlayer));
            b6.advanceWhen = AdvanceWhen.PlayerLooksDown; b6.playerActionBeforeDialogue = true; b6.fallbackTimeout = 15f;
            b6.lines.Add(Line(Speaker.Child, "Mummy, tie.. (the shoes)", 0.3f));
            b6.lines.Add(Line(Speaker.Mommy, "Faster...", 0.3f));
            b6.lines.Add(Line(Speaker.Mommy, "HURRY UP!", 0.6f, true));

            // 7 - dragged out to the lift, losing a shoe
            var b7 = Beat(7, "Dragged to the lift", "Mommy drags me out by the wrist. My shoe slips off. I ask why they are fighting.");
            b7.playerMove = PlayerMove.GlideAlongPath; b7.playerAnchor = pShoes; b7.flashback = true;
            b7.glidePath.Add(pOut1); b7.glidePath.Add(pOut2); b7.glidePath.Add(pOut3); b7.glidePath.Add(pLiftFront);
            b7.glideDelay = 0.8f; b7.glideSpeed = 1.2f; b7.armTugRumble = true; b7.tugStrength = 0.75f;
            On(b7.onBeatStart, door.Open);
            UnityEventTools.AddBoolPersistentListener(b7.onBeatStart, props.lostShoe.SetActive, true);
            On(b7.onBeatEnd, lift.Open);
            b7.actorCues.Add(Cue(mom, CueAction.SnapTo, mDoor));
            b7.actorCues.Add(Cue(mom, CueAction.WalkTo, mOut, null, 0.6f, true, 1.25f));
            b7.actorCues.Add(Cue(mom, CueAction.WalkTo, mLift, null, 0, true, 1.3f));
            b7.lines.Add(Line(Speaker.Child, "my... my shoe..", 1.6f));
            b7.lines.Add(Line(Speaker.Child, "Mummy, why are you and daddy fighting..", 2.5f));

            // 8 - in the lift
            var b8 = Beat(8, "In the lift", "Mommy presses the buttons and vents. The light goes dark.");
            b8.playerMove = PlayerMove.TeleportWithFade; b8.playerAnchor = pInLift; b8.flashback = true;
            On(b8.onBeatStart, lift.Close);
            b8.actorCues.Add(Cue(mom, CueAction.SnapTo, mInLift));
            b8.actorCues.Add(Cue(mom, CueAction.AnimTrigger, null, "PressButton", 0.5f));
            b8.lines.Add(Line(Speaker.Mommy, "WHO SAYS WE'RE FIGHTING", 0.8f));
            b8.lines.Add(Line(Speaker.Mommy, "He's always arguing with me about so many pointless things..", 0.4f));
            b8.lines.Add(Line(Speaker.Mommy, "and why can't he just accept that he's in the wrong for once?", 0.2f));
            b8.lines.Add(Line(Speaker.Mommy, "and like somehow he doesn't even come home you know..", 0.2f));
            b8.advanceWhen = AdvanceWhen.AfterSeconds; b8.seconds = 1.0f;

            // 9 - back at the table
            var b9 = Beat(9, "Back at the table", "Back at the packing table. I hold my old shoes over the box again.");
            b9.playerMove = PlayerMove.TeleportWithFade; b9.playerAnchor = pTable; b9.fadeSecondsOverride = 3f;
            On(b9.onBeatStart, props.shoesBox.ResetToStart); On(b9.onBeatStart, props.plush.ResetToStart);
            On(b9.onBeatStart, door.Close); On(b9.onBeatStart, lift.Close);
            UnityEventTools.AddBoolPersistentListener(b9.onBeatStart, props.lostShoe.SetActive, false);
            b9.actorCues.Add(Cue(mom, CueAction.Hide)); b9.actorCues.Add(Cue(dad, CueAction.Hide));
            b9.advanceWhen = AdvanceWhen.PlayerGrabs; b9.grabTarget = props.oldShoesOnTable; b9.fallbackTimeout = 20f;

            // 10 - end cards
            var b10 = Beat(10, "End cards", "Too little to explain, not too little to feel.");
            b10.playerMove = PlayerMove.StayPut; b10.fadeSecondsOverride = 1.5f; b10.cardSeconds = 5f;
            b10.cards = new[]
            {
                "TOO LITTLE TO EXPLAIN,\nNOT TOO LITTLE TO FEEL.",
                "Don't let your problems affect your children.\nSeek help and guidance at MSF.gov.sg today.",
            };
        }

        // =====================================================================
        // Player rig + head UI
        // =====================================================================

        static PlayerRig BuildPlayerRig(out Transform head)
        {
            GameObject rigGo = null;
            // Prefer the XR Interaction Toolkit "Starter Assets" rig (hands, grabbing, controller models).
            foreach (var guid in AssetDatabase.FindAssets("XR Origin t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path) != "XR Origin (XR Rig).prefab" || !path.Contains("Starter Assets")) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                rigGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                // The child is led around by the story, so switch off free movement/teleport/turning.
                var loco = rigGo.transform.Find("Locomotion");
                if (loco) loco.gameObject.SetActive(false);
                Debug.Log("[Child POV] Using XRI Starter Assets rig: " + path);
                break;
            }
            if (rigGo == null)
            {
                rigGo = BuildMinimalRig();
                Debug.LogWarning("[Child POV] XRI Starter Assets not found, built a minimal head-and-hands rig (no grabbing). " +
                                 "For grabbing: Package Manager > XR Interaction Toolkit > Samples > Starter Assets > Import, then rebuild.");
            }

            var origin = rigGo.GetComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            head = origin.Camera.transform;
            var cam = origin.Camera;
            cam.nearClipPlane = 0.03f;
            cam.tag = "MainCamera";

            var rig = rigGo.AddComponent<PlayerRig>();
            rig.rigRoot = rigGo.transform;
            rig.cameraOffset = origin.CameraFloorOffsetObject.transform;
            rig.head = head;
            foreach (var t in rigGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Right Controller" || t.name == "Right Hand") { rig.rightHand = t; break; }
                if (rig.rightHand == null && t.name.Contains("Right") && (t.name.Contains("Controller") || t.name.Contains("Hand"))) rig.rightHand = t;
            }
            rigGo.transform.position = new Vector3(2.6f, 0, 1.75f);
            return rig;
        }

        static GameObject BuildMinimalRig()
        {
            var root = new GameObject("XR Origin (Minimal)");
            var origin = root.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(root.transform, false);
            var camGo = new GameObject("Main Camera");
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            var tpd = camGo.AddComponent<TrackedPoseDriver>();
            tpd.positionInput = new InputActionProperty(new InputAction("Head Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            tpd.rotationInput = new InputActionProperty(new InputAction("Head Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;

            foreach (var side in new[] { "Left", "Right" })
            {
                var hand = new GameObject(side + " Hand");
                hand.transform.SetParent(offset.transform, false);
                var htpd = hand.AddComponent<TrackedPoseDriver>();
                htpd.positionInput = new InputActionProperty(new InputAction(side + " Position", InputActionType.Value, $"<XRController>{{{side}Hand}}/devicePosition", expectedControlType: "Vector3"));
                htpd.rotationInput = new InputActionProperty(new InputAction(side + " Rotation", InputActionType.Value, $"<XRController>{{{side}Hand}}/deviceRotation", expectedControlType: "Quaternion"));
                var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vis.name = "Hand (placeholder)";
                Object.DestroyImmediate(vis.GetComponent<Collider>());
                vis.transform.SetParent(hand.transform, false);
                vis.transform.localScale = Vector3.one * 0.07f;
                vis.GetComponent<Renderer>().sharedMaterial = _mats["Skin"];
            }
            return root;
        }

        static GameObject BuildHeadUI(Transform head, out SubtitleDisplay subtitles, out ScreenFader fader)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var cam = head.GetComponent<Camera>();

            // Fader: a canvas just in front of the eyes.
            var fadeCanvas = WorldCanvas("Fader Canvas", head, new Vector3(0, 0, 0.1f), new Vector2(3000, 3000), 0.001f, cam);
            fader = fadeCanvas.AddComponent<ScreenFader>();
            fader.tintImage = FullImage("Flashback Tint", fadeCanvas.transform);
            fader.fadeImage = FullImage("Fade", fadeCanvas.transform);

            // Subtitles: a speech bubble low in the view.
            // End cards: big text on black, drawn on top of the fade.
            var cardCanvas = WorldCanvas("Card Canvas", head, new Vector3(0, 0, 1.5f), new Vector2(1400, 700), 0.0012f, cam);
            cardCanvas.GetComponent<Canvas>().sortingOrder = 10;
            var cardGo = new GameObject("Card Text", typeof(RectTransform));
            cardGo.transform.SetParent(cardCanvas.transform, false);
            var crt = (RectTransform)cardGo.transform;
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = crt.offsetMax = Vector2.zero;
            var card = cardGo.AddComponent<Text>();
            card.font = font; card.fontSize = 70; card.fontStyle = FontStyle.Bold; card.alignment = TextAnchor.MiddleCenter;
            card.color = Color.white; card.horizontalOverflow = HorizontalWrapMode.Wrap; card.verticalOverflow = VerticalWrapMode.Overflow;
            card.raycastTarget = false; card.enabled = false;
            fader.cardText = card;

            // Subtitles stay readable over the black screen (voices in the dark).
            var subCanvas = WorldCanvas("Subtitle Canvas", head, new Vector3(0, -0.22f, 0.8f), new Vector2(1000, 220), 0.0007f, cam);
            subCanvas.GetComponent<Canvas>().sortingOrder = 5;
            subtitles = subCanvas.AddComponent<SubtitleDisplay>();
            var bg = FullImage("Bubble", subCanvas.transform);
            subtitles.background = bg;
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(subCanvas.transform, false);
            var rt = (RectTransform)textGo.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(30, 15); rt.offsetMax = new Vector2(-30, -15);
            var text = textGo.AddComponent<Text>();
            text.font = font; text.fontSize = 52; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 28; text.resizeTextMaxSize = 56;
            subtitles.label = text;
            return subCanvas;
        }

        static GameObject WorldCanvas(string name, Transform parent, Vector3 localPos, Vector2 size, float scale, Camera cam)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace; c.worldCamera = cam;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size; rt.localPosition = localPos; rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one * scale;
            return go;
        }

        static Image FullImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = Color.clear; img.raycastTarget = false;
            return img;
        }

        // =====================================================================
        // Characters
        // =====================================================================

        static StoryActor BuildActor(string name, Speaker who, float height, Color top, Color pants, Color hair, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            var actor = root.AddComponent<StoryActor>();
            actor.who = who;

            // Real character (Minimal Poly) if it's in the project, otherwise a block figure.
            var real = RealAssets.AddCharacter(actor, height);
            if (real != null)
            {
                actor.animator = real;
                var cap = root.AddComponent<CapsuleCollider>();
                cap.height = height; cap.center = new Vector3(0, height / 2, 0); cap.radius = 0.25f;
                return actor;
            }

            var model = Group("Placeholder Model (delete when adding real model)", root.transform);

            float s = height / 1.75f;
            Material M(string key, Color c) { var m = NewMat(name + key, c); return m; }
            var topM = M("Top", top); var pantsM = M("Pants", pants); var hairM = M("Hair", hair);
            var skin = _mats["Skin"]; var shoe = _mats["White"];

            // legs
            Part(PrimitiveType.Cube, "Leg L", model, new Vector3(-0.1f, 0.42f, 0) * s, new Vector3(0.14f, 0.84f, 0.16f) * s, pantsM);
            Part(PrimitiveType.Cube, "Leg R", model, new Vector3(0.1f, 0.42f, 0) * s, new Vector3(0.14f, 0.84f, 0.16f) * s, pantsM);
            Part(PrimitiveType.Cube, "Shoe L", model, new Vector3(-0.1f, 0.04f, 0.04f) * s, new Vector3(0.13f, 0.08f, 0.26f) * s, shoe);
            Part(PrimitiveType.Cube, "Shoe R", model, new Vector3(0.1f, 0.04f, 0.04f) * s, new Vector3(0.13f, 0.08f, 0.26f) * s, shoe);
            // torso + arms
            Part(PrimitiveType.Cube, "Torso", model, new Vector3(0, 1.13f, 0) * s, new Vector3(0.44f, 0.6f, 0.24f) * s, topM);
            Part(PrimitiveType.Cube, "Arm L", model, new Vector3(-0.29f, 1.1f, 0) * s, new Vector3(0.11f, 0.62f, 0.13f) * s, topM);
            Part(PrimitiveType.Cube, "Arm R", model, new Vector3(0.29f, 1.1f, 0) * s, new Vector3(0.11f, 0.62f, 0.13f) * s, topM);
            // head
            Part(PrimitiveType.Sphere, "Head", model, new Vector3(0, 1.58f, 0) * s, new Vector3(0.22f, 0.27f, 0.24f) * s, skin);
            Part(PrimitiveType.Sphere, "Hair", model, new Vector3(0, 1.64f, -0.02f) * s, new Vector3(0.24f, 0.2f, 0.25f) * s, hairM);
            if (who == Speaker.Mommy)
                Part(PrimitiveType.Cube, "Long Hair", model, new Vector3(0, 1.45f, -0.08f) * s, new Vector3(0.24f, 0.35f, 0.08f) * s, hairM);
            // nose, so you can tell which way they face
            Part(PrimitiveType.Cube, "Nose", model, new Vector3(0, 1.57f, 0.12f) * s, new Vector3(0.04f, 0.05f, 0.04f) * s, skin);

            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var col = root.AddComponent<CapsuleCollider>();
            col.height = height; col.center = new Vector3(0, height / 2, 0); col.radius = 0.25f;
            return actor;
        }

        // =====================================================================
        // Apartment
        // =====================================================================

        static void BuildShell(Transform apt)
        {
            var shell = Group("Walls + Floor", apt);
            Box("Floor", shell, new Vector3(5.5f, -0.05f, 5f), new Vector3(11f, 0.1f, 10f), "Floor");
            var ceil = Box("Ceiling", shell, new Vector3(5.5f, H + 0.05f, 5f), new Vector3(11f, 0.1f, 10f), "Ceiling");
            ceil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // outer walls
            Wall("Wall South", shell, new Vector3(0, 0, 0), new Vector3(11, 0, 0), "Wall");
            Wall("Wall West", shell, new Vector3(0, 0, 0), new Vector3(0, 0, 10), "Wall");
            Wall("Wall North (living)", shell, new Vector3(0, 0, 10), new Vector3(5.2f, 0, 10), "Wall");
            Wall("Wall North (bedroom)", shell, new Vector3(5.2f, 0, 10), new Vector3(11, 0, 10), "Teal");
            Wall("Wall East (bedroom)", shell, new Vector3(11, 0, 5.6f), new Vector3(11, 0, 10), "Teal");
            Wall("Wall East (hall, below door)", shell, new Vector3(11, 0, 3.2f), new Vector3(11, 0, 3.6f), "Wall");
            Wall("Wall East (hall, above door)", shell, new Vector3(11, 0, 4.6f), new Vector3(11, 0, 5.6f), "Wall");
            Box("Wall East (door header)", shell, new Vector3(11, (H + 2.1f) / 2, 4.1f), new Vector3(T, H - 2.1f, 1.0f), "Wall");
            Wall("Wall East (parents room)", shell, new Vector3(11, 0, 0), new Vector3(11, 0, 3.2f), "Wall");

            // living | bedroom
            Wall("Wall Living|Bedroom", shell, new Vector3(5.2f, 0, 5.6f), new Vector3(5.2f, 0, 10), "Wall");
            // bedroom south wall with door gap x 5.6..6.5
            Wall("Wall Bedroom South A", shell, new Vector3(5.2f, 0, 5.6f), new Vector3(5.6f, 0, 5.6f), "Teal");
            Wall("Wall Bedroom South B", shell, new Vector3(6.5f, 0, 5.6f), new Vector3(11, 0, 5.6f), "Teal");
            // hallway south wall + parents' room
            Wall("Wall Hall South", shell, new Vector3(5.2f, 0, 3.2f), new Vector3(11, 0, 3.2f), "Wall");
            Wall("Wall Parents|Dining", shell, new Vector3(5.2f, 0, 0), new Vector3(5.2f, 0, 3.2f), "Wall");

            // windows (dark panels)
            Box("Window Living", shell, new Vector3(2.6f, 1.5f, 9.93f), new Vector3(2.4f, 1.1f, 0.04f), "Window");
            Box("Window Bedroom", shell, new Vector3(7.6f, 1.5f, 9.93f), new Vector3(2.0f, 1.0f, 0.04f), "Window");
            Box("Window Kitchen", shell, new Vector3(0.07f, 1.6f, 2.6f), new Vector3(0.04f, 0.9f, 1.4f), "Window");
        }

        static void BuildLivingRoom(Transform g)
        {
            // sofa against north wall
            Sofa("Sofa (north)", g, new Vector3(2.6f, 0, 9.45f), 0, 2.2f);
            // second sofa on east side, facing west
            Sofa("Sofa (east)", g, new Vector3(4.6f, 0, 7.4f), -90, 2.0f);
            // TV console + TV on west wall
            Box("TV Console", g, new Vector3(0.35f, 0.25f, 7.5f), new Vector3(0.5f, 0.5f, 2.4f), "Coral");
            Box("TV", g, new Vector3(0.2f, 1.05f, 7.5f), new Vector3(0.06f, 0.7f, 1.2f), "Black");
            Box("Shelf", g, new Vector3(0.25f, 0.9f, 9.2f), new Vector3(0.4f, 1.8f, 0.9f), "Black");
            // rug + round coffee table
            Box("Rug", g, new Vector3(2.6f, 0.005f, 7.6f), new Vector3(1.8f, 0.01f, 2.6f), "Rug");
            Cyl("Coffee Table", g, new Vector3(2.6f, 0.2f, 7.6f), 0.9f, 0.4f, "DarkGrey");
            Cyl("Floor Lamp", g, new Vector3(4.7f, 0.75f, 9.6f), 0.12f, 1.5f, "Wood");
        }

        static void BuildBedroom(Transform g)
        {
            Box("Bed", g, new Vector3(9.9f, 0.25f, 8.9f), new Vector3(1.4f, 0.5f, 2.0f), "Wood");
            Box("Mattress", g, new Vector3(9.9f, 0.55f, 8.85f), new Vector3(1.3f, 0.18f, 1.9f), "LightBlue");
            Box("Pillow", g, new Vector3(9.9f, 0.7f, 9.6f), new Vector3(0.9f, 0.12f, 0.35f), "White");
            Box("Wardrobe", g, new Vector3(10.6f, 1.0f, 6.4f), new Vector3(0.7f, 2.0f, 1.4f), "Khaki");
            Box("Play Mat", g, new Vector3(8.0f, 0.005f, 7.8f), new Vector3(1.6f, 0.01f, 1.0f), "Coral");
            Cyl("Kids Table", g, new Vector3(6.1f, 0.25f, 9.2f), 0.7f, 0.5f, "Orange");
            Box("Desk", g, new Vector3(5.6f, 0.4f, 8.2f), new Vector3(0.6f, 0.8f, 1.4f), "Khaki");
            for (int i = 0; i < 6; i++)
                Box("Toy Block " + i, g, new Vector3(7.5f + i * 0.2f, 0.06f, 7.8f + (i % 2) * 0.2f), Vector3.one * 0.12f, i % 2 == 0 ? "Orange" : "LightBlue");
        }

        static void BuildDiningKitchen(Transform g)
        {
            // kitchen along the south wall
            Box("Counter", g, new Vector3(2.2f, 0.45f, 0.35f), new Vector3(3.6f, 0.9f, 0.6f), "KitchenBlue");
            Box("Counter Top", g, new Vector3(2.2f, 0.92f, 0.35f), new Vector3(3.6f, 0.04f, 0.62f), "White");
            Box("Upper Cabinets", g, new Vector3(2.2f, 1.9f, 0.2f), new Vector3(3.6f, 0.7f, 0.35f), "KitchenBlue");
            Box("Stove", g, new Vector3(3.5f, 0.45f, 0.36f), new Vector3(0.6f, 0.9f, 0.6f), "DarkGrey");
            Box("Fridge", g, new Vector3(4.55f, 0.9f, 0.4f), new Vector3(0.75f, 1.8f, 0.7f), "Red");

            // dining table + chairs
            Box("Dining Table Top", g, new Vector3(2.6f, 0.73f, 2.6f), new Vector3(1.6f, 0.05f, 0.95f), "White");
            foreach (var x in new[] { 1.9f, 3.3f }) foreach (var z in new[] { 2.2f, 3.0f })
                Box("Table Leg", g, new Vector3(x, 0.36f, z), new Vector3(0.06f, 0.72f, 0.06f), "Wood");
            Chair(g, new Vector3(2.2f, 0, 3.3f), 180); Chair(g, new Vector3(3.0f, 0, 3.3f), 180);
            Chair(g, new Vector3(3.8f, 0, 2.6f), -90);

            // moving boxes (from the moving-day screenshot)
            var boxes = Group("Moving Boxes", g);
            var spots = new (float x, float z, float y, float s, float rot)[]
            {
                (0.8f, 4.2f, 0, 0.55f, 10), (0.8f, 4.2f, 0.55f, 0.45f, 35), (1.6f, 4.8f, 0, 0.5f, -15),
                (1.5f, 3.9f, 0, 0.6f, 20), (2.35f, 4.95f, 0, 0.45f, -5), (4.4f, 1.6f, 0, 0.5f, 40),
                (0.7f, 1.4f, 0, 0.45f, 0), (2.3f, 2.8f, 0.755f, 0.3f, 15), (2.9f, 2.75f, 0.755f, 0.3f, -20),
            };
            foreach (var b in spots)
            {
                var box = Box(b.y > 0.7f ? "Moving Box (on table)" : "Moving Box", boxes, new Vector3(b.x, b.y + b.s * 0.45f, b.z), new Vector3(b.s, b.s * 0.9f, b.s * 0.9f), "Cardboard");
                box.transform.rotation = Quaternion.Euler(0, b.rot, 0);
            }
            var flat = Box("Flat-packed Box", boxes, new Vector3(4.6f, 0.04f, 3.4f), new Vector3(0.9f, 0.08f, 0.7f), "CardboardLight");
            flat.transform.rotation = Quaternion.Euler(0, 25, 0);
            var leaning = Box("Leaning Box", boxes, new Vector3(0.45f, 0.6f, 3.4f), new Vector3(0.3f, 1.2f, 0.3f), "CardboardLight");
            leaning.transform.rotation = Quaternion.Euler(0, 0, -25);
        }

        static void BuildHallway(Transform g)
        {
            // panel 2: boxes and rolled-up carpets lining the hallway
            for (int i = 0; i < 4; i++)
            {
                var s = 0.4f + (i % 3) * 0.08f;
                Box("Hall Box " + i, g, new Vector3(6.8f + i * 0.7f, s * 0.45f, 3.5f), new Vector3(s, s * 0.9f, s * 0.8f), "Cardboard");
            }
            for (int i = 0; i < 3; i++)
            {
                var c = Cyl("Rolled Carpet " + i, g, new Vector3(10.2f + i * 0.18f, 0.8f, 5.35f), 0.16f, 1.6f, i == 1 ? "Rug" : "Coral");
                c.transform.rotation = Quaternion.Euler(0, 0, 12 - i * 6);
            }
            Box("Shoe Rack", g, new Vector3(9.95f, 0.3f, 3.45f), new Vector3(0.7f, 0.6f, 0.35f), "Wood");
            // parents' room door (closed) and bedroom door frame
            Box("Parents Room Door", g, new Vector3(8.5f, 1.0f, 3.25f), new Vector3(0.9f, 2.0f, 0.05f), "Wood");
        }

        static SwingDoor BuildFrontDoor(Transform g)
        {
            var hinge = new GameObject("Front Door (hinge)");
            hinge.transform.SetParent(g);
            hinge.transform.position = new Vector3(11f, 0, 3.6f);
            var panel = Box("Door Panel", hinge.transform, Vector3.zero, new Vector3(0.05f, 2.05f, 0.98f), "Wood");
            panel.transform.localPosition = new Vector3(0, 1.025f, 0.5f);
            var handle = Box("Handle", hinge.transform, Vector3.zero, new Vector3(0.12f, 0.04f, 0.04f), "Metal");
            handle.transform.localPosition = new Vector3(0, 1.0f, 0.88f);
            var door = hinge.AddComponent<SwingDoor>();
            door.openAngle = -95f;
            // HDB-style metal gate outside, left open
            Box("Gate (open)", g, new Vector3(11.5f, 1.0f, 3.25f), new Vector3(0.9f, 2.0f, 0.03f), "Metal");
            return door;
        }

        static ShoeProps BuildShoes(Transform apt)
        {
            var props = Group("Shoes", apt);

            // Panel 1: the box marked "Old shoes" on the dining table, with the baby shoes in it. Grabbable.
            var oldBox = new GameObject("Old Shoes Box (grab me)");
            oldBox.transform.SetParent(props);
            oldBox.transform.position = new Vector3(2.6f, 0.82f, 2.3f);
            LocalBox("Box", oldBox.transform, Vector3.zero, new Vector3(0.4f, 0.12f, 0.3f), "CardboardLight");
            LocalBox("Label 'Old shoes'", oldBox.transform, new Vector3(0, 0.061f, 0), new Vector3(0.2f, 0.002f, 0.12f), "White");
            LocalBox("Baby Shoe L", oldBox.transform, new Vector3(-0.08f, 0.1f, 0), new Vector3(0.09f, 0.08f, 0.16f), "Pink");
            LocalBox("Baby Shoe R", oldBox.transform, new Vector3(0.08f, 0.1f, 0), new Vector3(0.09f, 0.08f, 0.16f), "Pink");
            foreach (var c in oldBox.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var bc = oldBox.AddComponent<BoxCollider>(); bc.size = new Vector3(0.4f, 0.2f, 0.3f); bc.center = new Vector3(0, 0.04f, 0);
            var rb = oldBox.AddComponent<Rigidbody>(); rb.mass = 0.5f;
            var grab = oldBox.AddComponent<XRGrabInteractable>();

            // Panels 6-7: the child's shoes by the front door, and the one that slips off.
            Box("Child Shoe L (door)", props, new Vector3(9.95f, 0.04f, 4.15f), new Vector3(0.1f, 0.08f, 0.18f), "Pink");
            Box("Child Shoe R (door)", props, new Vector3(10.1f, 0.04f, 4.35f), new Vector3(0.1f, 0.08f, 0.18f), "Pink");
            var lost = Box("Lost Shoe (drops in panel 7)", props, new Vector3(11.3f, 0.5f, 4.2f), new Vector3(0.1f, 0.08f, 0.18f), "Pink");
            lost.AddComponent<Rigidbody>().mass = 0.2f;
            lost.SetActive(false);

            // The yellow plush from the video: sits on the table, then is in my hand during the fight.
            var plush = new GameObject("Yellow Plush");
            plush.transform.SetParent(props);
            plush.transform.SetPositionAndRotation(new Vector3(2.05f, 0.84f, 2.35f), Quaternion.Euler(0, 160, 0));
            LocalBox("Body", plush.transform, Vector3.zero, new Vector3(0.13f, 0.14f, 0.1f), "Plush");
            LocalBox("Head", plush.transform, new Vector3(0, 0.11f, 0.01f), new Vector3(0.12f, 0.1f, 0.1f), "Plush");
            LocalBox("Ear L", plush.transform, new Vector3(-0.045f, 0.17f, 0.01f), new Vector3(0.035f, 0.035f, 0.03f), "Plush");
            LocalBox("Ear R", plush.transform, new Vector3(0.045f, 0.17f, 0.01f), new Vector3(0.035f, 0.035f, 0.03f), "Plush");
            LocalBox("Snout", plush.transform, new Vector3(0, 0.1f, 0.06f), new Vector3(0.05f, 0.035f, 0.03f), "CardboardLight");
            LocalBox("Arm L", plush.transform, new Vector3(-0.08f, 0.02f, 0.02f), new Vector3(0.04f, 0.09f, 0.04f), "Plush");
            LocalBox("Arm R", plush.transform, new Vector3(0.08f, 0.02f, 0.02f), new Vector3(0.04f, 0.09f, 0.04f), "Plush");
            foreach (var c in plush.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var pc = plush.AddComponent<BoxCollider>(); pc.center = new Vector3(0, 0.04f, 0); pc.size = new Vector3(0.16f, 0.25f, 0.12f);
            plush.AddComponent<Rigidbody>().mass = 0.2f;

            return new ShoeProps
            {
                oldShoesOnTable = grab, lostShoe = lost,
                shoesBox = oldBox.AddComponent<StoryProp>(), plush = plush.AddComponent<StoryProp>(),
            };
        }

        static SlidingDoors BuildCorridorAndLift(Transform g)
        {
            // common corridor outside the flat, x 11..19, z 3.2..5.0
            Box("Corridor Floor", g, new Vector3(15f, -0.05f, 4.1f), new Vector3(8.2f, 0.1f, 1.8f), "Tiles");
            Box("Corridor Ceiling", g, new Vector3(15f, H + 0.05f, 4.1f), new Vector3(8.2f, 0.1f, 1.8f), "Ceiling");
            Wall("Corridor Wall (flat side)", g, new Vector3(11, 0, 5.0f), new Vector3(19, 0, 5.0f), "CorridorWall");
            // open-air side with a parapet, like an HDB corridor
            Box("Corridor Parapet", g, new Vector3(15f, 0.5f, 3.2f), new Vector3(8.2f, 1.0f, 0.15f), "CorridorWall");
            Box("Corridor Railing", g, new Vector3(15f, 1.05f, 3.2f), new Vector3(8.2f, 0.05f, 0.08f), "Metal");
            // lift lobby wall with door opening (z 3.6..4.6) at x = 19
            Wall("Lift Wall A", g, new Vector3(19, 0, 3.0f), new Vector3(19, 0, 3.6f), "CorridorWall");
            Wall("Lift Wall B", g, new Vector3(19, 0, 4.6f), new Vector3(19, 0, 5.2f), "CorridorWall");
            Box("Lift Header", g, new Vector3(19, 2.4f, 4.1f), new Vector3(T, 0.6f, 1.0f), "CorridorWall");
            Box("Lift Floor Display", g, new Vector3(18.93f, 2.25f, 4.1f), new Vector3(0.02f, 0.12f, 0.3f), "Black");
            Box("Lift Button", g, new Vector3(18.93f, 1.1f, 4.85f), new Vector3(0.02f, 0.12f, 0.08f), "Metal");

            // lift car x 19..21.2, z 3.0..5.2
            var car = Group("Lift Car", g);
            Box("Lift Car Floor", car, new Vector3(20.1f, -0.05f, 4.1f), new Vector3(2.2f, 0.1f, 2.2f), "Metal");
            Box("Lift Car Ceiling", car, new Vector3(20.1f, H + 0.05f, 4.1f), new Vector3(2.2f, 0.1f, 2.2f), "Metal");
            Wall("Lift Car Back", car, new Vector3(21.2f, 0, 3.0f), new Vector3(21.2f, 0, 5.2f), "Metal");
            Wall("Lift Car Side A", car, new Vector3(19, 0, 3.0f), new Vector3(21.2f, 0, 3.0f), "Metal");
            Wall("Lift Car Side B", car, new Vector3(19, 0, 5.2f), new Vector3(21.2f, 0, 5.2f), "Metal");
            Box("Handrail", car, new Vector3(21.1f, 0.9f, 4.1f), new Vector3(0.05f, 0.05f, 1.8f), "White");

            // sliding doors: parent turned so its local X runs along world Z
            var doors = new GameObject("Lift Doors");
            doors.transform.SetParent(g);
            doors.transform.position = new Vector3(19.0f, 0, 4.1f);
            doors.transform.rotation = Quaternion.Euler(0, -90, 0);
            var left = Box("Panel L", doors.transform, Vector3.zero, new Vector3(0.5f, 2.1f, 0.04f), "Metal");
            left.transform.localPosition = new Vector3(-0.25f, 1.05f, 0); left.transform.localRotation = Quaternion.identity;
            var right = Box("Panel R", doors.transform, Vector3.zero, new Vector3(0.5f, 2.1f, 0.04f), "Metal");
            right.transform.localPosition = new Vector3(0.25f, 1.05f, 0); right.transform.localRotation = Quaternion.identity;
            var sd = doors.AddComponent<SlidingDoors>();
            sd.leftPanel = left.transform; sd.rightPanel = right.transform; sd.slideDistance = 0.5f;
            return sd;
        }

        // =====================================================================
        // Furniture helpers
        // =====================================================================

        static void Sofa(string name, Transform g, Vector3 pos, float yaw, float width)
        {
            var root = new GameObject(name).transform;
            root.SetParent(g); root.position = pos; root.rotation = Quaternion.Euler(0, yaw, 0);
            LocalBox("Seat", root, new Vector3(0, 0.22f, 0), new Vector3(width, 0.44f, 0.9f), "Sofa");
            LocalBox("Back", root, new Vector3(0, 0.6f, 0.35f), new Vector3(width, 0.6f, 0.2f), "Sofa");
            LocalBox("Arm L", root, new Vector3(-width / 2 + 0.1f, 0.4f, 0), new Vector3(0.2f, 0.4f, 0.9f), "Sofa");
            LocalBox("Arm R", root, new Vector3(width / 2 - 0.1f, 0.4f, 0), new Vector3(0.2f, 0.4f, 0.9f), "Sofa");
        }

        static void Chair(Transform g, Vector3 pos, float yaw)
        {
            var root = new GameObject("Chair").transform;
            root.SetParent(g); root.position = pos; root.rotation = Quaternion.Euler(0, yaw, 0);
            LocalBox("Seat", root, new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.05f, 0.42f), "Beige");
            LocalBox("Back", root, new Vector3(0, 0.75f, -0.19f), new Vector3(0.42f, 0.55f, 0.04f), "Beige");
            foreach (var x in new[] { -0.18f, 0.18f }) foreach (var z in new[] { -0.18f, 0.18f })
                LocalBox("Leg", root, new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.45f, 0.04f), "Wood");
        }

        static GameObject LocalBox(string name, Transform parent, Vector3 localPos, Vector3 size, string mat)
        {
            var go = Box(name, parent, Vector3.zero, size, mat);
            go.transform.localPosition = localPos; go.transform.localRotation = Quaternion.identity;
            return go;
        }

        /// <summary>A wall slab from a to b along the floor (straight X or Z), full ceiling height.</summary>
        static GameObject Wall(string name, Transform parent, Vector3 a, Vector3 b, string mat)
        {
            Vector3 mid = (a + b) / 2; mid.y = H / 2;
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float len = alongX ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.z - a.z);
            var size = alongX ? new Vector3(len + T, H, T) : new Vector3(T, H, len + T);
            return Box(name, parent, mid, size, mat);
        }

        static GameObject Box(string name, Transform parent, Vector3 worldCenter, Vector3 size, string mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = _mats[mat];
            return go;
        }

        static GameObject Cyl(string name, Transform parent, Vector3 worldCenter, float diameter, float height, string mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = _mats[mat];
            return go;
        }

        static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            if (parent) t.SetParent(parent, false);
            return t;
        }

        static void PointLight(string name, Vector3 pos, float range, Transform parent)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = 1.2f; l.shadows = LightShadows.None;
            l.color = new Color(1f, 0.95f, 0.85f);
            l.transform.SetParent(parent); l.transform.position = pos;
        }

        // =====================================================================
        // Materials (colours picked from the screenshots)
        // =====================================================================

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Color Col(string key) => _palette[key];

        static readonly Dictionary<string, Color> _palette = new Dictionary<string, Color>
        {
            { "Floor", Hex("#F2BE9C") }, { "Ceiling", Hex("#EDEAE4") }, { "Wall", Hex("#8C8580") }, { "Teal", Hex("#5FA89E") },
            { "Window", Hex("#3C4148") }, { "Sofa", Hex("#9A9A9E") }, { "Coral", Hex("#E07F6A") }, { "Black", Hex("#222326") },
            { "Rug", Hex("#F3E38A") }, { "DarkGrey", Hex("#4A4C52") }, { "Wood", Hex("#8A5A3C") }, { "LightBlue", Hex("#86CBEA") },
            { "White", Hex("#F4F4F2") }, { "Khaki", Hex("#A79F86") }, { "Orange", Hex("#E5892F") }, { "KitchenBlue", Hex("#8C9AB3") },
            { "Red", Hex("#B5373E") }, { "Beige", Hex("#D9CFA6") }, { "Cardboard", Hex("#A9805A") }, { "CardboardLight", Hex("#E6C98A") },
            { "Pink", Hex("#E9A6B0") }, { "Metal", Hex("#A7ABB0") }, { "Tiles", Hex("#C9C2B5") }, { "CorridorWall", Hex("#E8E2D0") },
            { "Skin", Hex("#D8A988") }, { "Plush", Hex("#E8B84A") },
            { "DadShirt", Hex("#C9503F") }, { "DadPants", Hex("#2F6F86") }, { "DadHair", Hex("#1E1E22") },
            { "MomCardigan", Hex("#D98A3D") }, { "MomPants", Hex("#6E6340") }, { "MomHair", Hex("#2A2422") },
        };

        static void MakeMaterials()
        {
            _mats = new Dictionary<string, Material>();
            foreach (var kv in _palette) _mats[kv.Key] = NewMat(kv.Key, kv.Value);
        }

        static Material NewMat(string name, Color c)
        {
            string path = $"{MatFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) { existing.color = c; EditorUtility.SetDirty(existing); return existing; }
            var rp = GraphicsSettings.defaultRenderPipeline;
            var shader = rp != null && rp.defaultShader != null ? rp.defaultShader : Shader.Find("Standard");
            var m = new Material(shader) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void AddSceneToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
