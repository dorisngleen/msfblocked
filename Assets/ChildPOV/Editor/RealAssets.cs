using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ChildPOV.EditorTools
{
    /// <summary>
    /// Puts the real asset-store furniture (Furniture Mega Pack) and characters (Minimal Poly) into the greybox.
    /// Used by Child POV > Build Greybox Scene. Anything that isn't in the project is simply left as a grey block.
    /// </summary>
    public static class RealAssets
    {
        public const string LayoutPath = "Assets/ChildPOV/FurnitureLayout.asset";
        const string FMP = "Assets/Furniture Mega Pack/Prefabs/";
        const string MP = "Assets/MinimalPolyFree/";
        const string ControllerPath = "Assets/ChildPOV/Animation/Parent.controller";

        // ------------------------------------------------------------------ furniture

        /// <summary>Places every slot of the layout. Returns the world bounds of each placed piece by label.</summary>
        public static Dictionary<string, Bounds> Dress(Transform environment)
        {
            var placed = new Dictionary<string, Bounds>();
            var layout = LoadOrCreateLayout();
            if (layout == null) return placed;

            var root = new GameObject("Furniture (Furniture Mega Pack)").transform;
            root.SetParent(environment, false);

            foreach (var slot in layout.slots)
            {
                if (slot.prefab == null) continue;

                // pivot (position + facing)  >  fit (scale)  >  model (turned so its front faces the pivot's +Z)
                var pivot = new GameObject(slot.label).transform;
                pivot.SetParent(root, false);
                var fit = new GameObject("fit").transform;
                fit.SetParent(pivot, false);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(slot.prefab);
                model.transform.SetParent(fit, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0, layout.packFrontTurn + slot.extraTurn, 0);

                if (!TryBounds(model, out var b)) { Object.DestroyImmediate(pivot.gameObject); continue; }

                Vector3 k = new Vector3(slot.size.x / b.size.x, slot.size.y / b.size.y, slot.size.z / b.size.z);
                if (!slot.stretch) { float u = Mathf.Min(k.x, Mathf.Min(k.y, k.z)); k = Vector3.one * u; }
                fit.localScale = k;

                TryBounds(model, out b);
                fit.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                TryBounds(model, out b);

                var col = pivot.gameObject.AddComponent<BoxCollider>();
                col.center = b.center; col.size = b.size;

                pivot.SetPositionAndRotation(slot.position, Quaternion.Euler(0, slot.facing, 0));
                TryBounds(pivot.gameObject, out var world);
                placed[slot.label] = world;

                foreach (var name in slot.replaces) HideAll(environment, name);
            }
            return placed;
        }

        static bool TryBounds(GameObject go, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any && b.size.x > 1e-4f && b.size.y > 1e-4f && b.size.z > 1e-4f;
        }

        static void HideAll(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) t.gameObject.SetActive(false);
        }

        static FurnitureLayout LoadOrCreateLayout()
        {
            var layout = AssetDatabase.LoadAssetAtPath<FurnitureLayout>(LayoutPath);
            if (layout != null) return layout;
            if (!AssetDatabase.IsValidFolder("Assets/Furniture Mega Pack")) return null;

            layout = ScriptableObject.CreateInstance<FurnitureLayout>();
            void S(string label, string prefab, float x, float z, float facing, float w, float h, float d, bool stretch, params string[] replaces)
            {
                layout.slots.Add(new FurnitureLayout.Slot
                {
                    label = label, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FMP + prefab + ".prefab"),
                    position = new Vector3(x, 0, z), facing = facing, size = new Vector3(w, h, d), stretch = stretch, replaces = replaces
                });
            }

            // Living room (facing = the way the front of the piece points)
            S("Living - sofa (north wall)", "Sofas/Sofa31", 2.6f, 9.45f, 180, 2.3f, 0.85f, 0.95f, false, "Sofa (north)");
            S("Living - sofa (east)", "Sofas/Sofa36", 4.65f, 7.4f, -90, 2.0f, 0.85f, 0.9f, false, "Sofa (east)");
            S("Living - coffee table", "Tables/Table36", 2.6f, 7.6f, 0, 0.95f, 0.42f, 0.95f, false, "Coffee Table");
            S("Living - TV console", "Drawers/Drawer30", 0.3f, 7.5f, 90, 2.2f, 0.5f, 0.45f, true, "TV Console");
            S("Living - shelf", "Drawers/Drawer49", 0.3f, 9.3f, 90, 0.8f, 1.8f, 0.4f, true, "Shelf");

            // Child's bedroom
            S("Bedroom - bed", "Beds/Bed01", 9.9f, 8.9f, 180, 1.3f, 1.0f, 2.05f, false, "Bed", "Mattress", "Pillow");
            S("Bedroom - wardrobe", "Closets/Closet14", 10.62f, 6.4f, -90, 1.4f, 2.0f, 0.6f, true, "Wardrobe");
            S("Bedroom - desk", "Tables/Table48", 5.55f, 8.2f, 90, 1.4f, 0.75f, 0.6f, false, "Desk");
            S("Bedroom - kids table", "Tables/Table29", 6.2f, 9.3f, 180, 0.65f, 0.5f, 0.65f, false, "Kids Table");
            S("Bedroom - bedside drawers", "Drawers/Drawer19", 8.95f, 9.7f, 180, 0.45f, 0.55f, 0.4f, true);

            // Dining + kitchen (the storyboard's round table)
            S("Dining table", "Tables/Table23", 2.6f, 2.6f, 0, 1.1f, 0.75f, 1.1f, false, "Dining Table Top", "Table Leg");
            S("Dining chair (north)", "Chairs/Chair04", 2.6f, 3.3f, 180, 0.45f, 0.95f, 0.5f, false, "Chair");
            S("Dining chair (east)", "Chairs/Chair04", 3.3f, 2.6f, -90, 0.45f, 0.95f, 0.5f, false);
            S("Dining chair (west)", "Chairs/Chair04", 1.9f, 2.6f, 90, 0.45f, 0.95f, 0.5f, false);
            S("Kitchen - cabinet 1", "Kitchen/CabinetB05", 0.75f, 0.37f, 0, 0.8f, 0.9f, 0.6f, true, "Counter", "Counter Top");
            S("Kitchen - sink cabinet", "Kitchen/CabinetB_Sink", 1.55f, 0.37f, 0, 0.8f, 0.9f, 0.6f, true);
            S("Kitchen - cabinet 2", "Kitchen/CabinetB05", 2.35f, 0.37f, 0, 0.8f, 0.9f, 0.6f, true);
            S("Kitchen - stove cabinet", "Kitchen/CabinetB05", 3.15f, 0.37f, 0, 0.8f, 0.9f, 0.6f, true, "Stove");
            S("Kitchen - gas stove", "Kitchen/GasStove01", 3.15f, 0.37f, 0, 0.7f, 0.12f, 0.45f, false);
            S("Kitchen - hood", "Kitchen/KitchenExhaust01", 3.15f, 0.25f, 0, 0.8f, 0.7f, 0.45f, false, "Upper Cabinets");
            S("Kitchen - fridge", "Kitchen/Refrigerator02", 4.55f, 0.4f, 0, 0.75f, 1.8f, 0.7f, true, "Fridge");

            // Hallway
            S("Hallway - shoe cabinet", "Drawers/Drawer30", 9.95f, 3.45f, 0, 0.8f, 0.6f, 0.35f, true, "Shoe Rack");

            // Things that sit on something (gas stove on the counter, hood on the wall)
            foreach (var s in layout.slots)
            {
                if (s.label == "Kitchen - gas stove") s.position.y = 0.9f;
                if (s.label == "Kitchen - hood") s.position.y = 1.55f;
            }

            AssetDatabase.CreateAsset(layout, LayoutPath);
            AssetDatabase.SaveAssets();
            return layout;
        }

        // ------------------------------------------------------------------ characters

        /// <summary>
        /// Puts the Minimal Poly man (Daddy) or woman (Mommy) under the actor. Returns null if the pack isn't there.
        /// </summary>
        public static Animator AddCharacter(StoryActor actor, float height)
        {
            string path = actor.who == Speaker.Mommy ? MP + "Prefabs/MP_Female_A1F Woman.prefab" : MP + "Prefabs/MP_Male_A1F Man.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "Model (Minimal Poly)";
            model.transform.SetParent(actor.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            if (TryBounds(model, out var b) && b.size.y > 0.1f)
            {
                float k = height / b.size.y;
                model.transform.localScale *= k;
                TryBounds(model, out b);
                model.transform.position += Vector3.up * (actor.transform.position.y - b.min.y);
            }

            AddFace(model.transform, actor.who == Speaker.Mommy);

            var anim = model.GetComponentInChildren<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ParentController();
            anim.applyRootMotion = false; // StoryActor moves them; the walk plays in place
            return anim;
        }

        /// <summary>
        /// The pack's prefabs come bald and without eyes or mouth: these go under the head_end bone.
        /// Daddy gets two hairstyles: dark (in the memory) and grey (older, in the present day), switched by the story.
        /// </summary>
        static void AddFace(Transform model, bool female)
        {
            Transform headEnd = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == "head_end") { headEnd = t; break; }
            if (headEnd == null) return;
            string folder = female ? "Woman" : "Man";

            GameObject Attach(string assetPath, string name, Material mat)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (asset == null) return null;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                go.name = name;
                go.transform.SetParent(headEnd, false);
                go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                if (mat) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                return go;
            }
            Material M(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

            Attach(MP + "Models/MP_Eyes_Type1.fbx", "Eyes", M(MP + "Materials/" + folder + "/Eye_Type1.mat"));
            Attach(MP + "Models/MP_Mouth_Type1.fbx", "Mouth", M(MP + "Materials/" + folder + "/Mouth_Type1.mat"));
            if (female)
            {
                Attach(MP + "Prefabs/Hair/MP_Hair_Type1_F_SemiLong3.prefab", "Hair", M(MP + "Materials/Woman/Hair.mat"));
            }
            else
            {
                Attach(MP + "Prefabs/Hair/MP_Hair_Type1_CrewCut2.prefab", "Hair (dark, memory)", PlainMat("DadHairDark", new Color(0.12f, 0.11f, 0.11f)));
                var grey = Attach(MP + "Prefabs/Hair/MP_Hair_Type1_CrewCut2.prefab", "Hair (grey, present day)", PlainMat("DadHairGrey", new Color(0.62f, 0.62f, 0.6f)));
                if (grey) grey.SetActive(false);
            }
        }

        static Material PlainMat(string name, Color c)
        {
            string path = "Assets/ChildPOV/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(Shader.Find("Standard")) { color = c };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Stand / Walk driven by the float "Speed", plus the story's triggers ready for more animations.</summary>
        static RuntimeAnimatorController ParentController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;

            System.IO.Directory.CreateDirectory("Assets/ChildPOV/Animation");
            var c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            foreach (var t in new[] { "Shout", "Push", "Stomp", "Grab", "PressButton" })
                c.AddParameter(t, AnimatorControllerParameterType.Trigger);

            var sm = c.layers[0].stateMachine;
            var stand = sm.AddState("Stand");
            stand.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(MP + "Animations/Stand.anim");
            var walk = sm.AddState("Walk");
            walk.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(MP + "Animations/Walk.anim");
            sm.defaultState = stand;

            var toWalk = stand.AddTransition(walk);
            toWalk.hasExitTime = false; toWalk.duration = 0.15f;
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var toStand = walk.AddTransition(stand);
            toStand.hasExitTime = false; toStand.duration = 0.2f;
            toStand.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
