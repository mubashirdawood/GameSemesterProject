// Assets/VillageTimeEscape/Editor/VillageSceneGenerator.cs
// Unity 6 editor automation script.
// Menu: Tools > Village Time Escape > Generate Main Scene
//
// HOW TO USE
// ----------
// 1. Open Unity and wait for compilation.
// 2. Click Tools > Village Time Escape > Generate Main Scene.
// 3. Accept the "Save current scene?" dialog if it appears.
// 4. Press Play to test.
//
// WHAT IT BUILDS
// --------------
//  • Flat grass ground plane with a Box Collider
//  • Directional Light + simple Procedural Skybox
//  • OldHouse prefab from VillagePack placed at the scene origin
//  • Player (FirstPersonWalker + CharacterController) spawned in front of the house
//  • Camera child at eye height carrying Interactor + AudioListener
//  • Hud + ExamineView on the camera
//  • A wooden door (door_wood prefab) locked with the brass key
//  • A brass key pickup (key_brass prefab) placed on a crate near a cabinet
//  • The kit's cabinet_drawers prefab for atmosphere
//  • An instructional note directing the player to find the key
//
// SAFE TO RUN MULTIPLE TIMES
// --------------------------
//  Objects are tagged / named uniquely; the generator skips creation if they
//  already exist in the scene. The original Demo scene is never touched.

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VillageTimeEscape.Editor
{
    public static class VillageSceneGenerator
    {
        // ── Asset GUIDs (verified by inspection) ────────────────────────────────────
        const string GUID_KEY_BRASS_PREFAB      = "2b3aed3234271c5e802786cdef40e5aa";
        const string GUID_KEY_BRASS_ITEM        = "12a822585f28cbd4eb23028a825a5d11";
        const string GUID_DOOR_WOOD_PREFAB      = "1c253e0b58ccf1a3905a76492f2a5ed2";
        const string GUID_CABINET_DRAWERS       = "b2ff4e9dc79463cd1bfafc91b8824f4b";
        const string GUID_OLD_HOUSE_PREFAB      = "2082f115d38a4a94fabde959cb0bfd45";

        const string SCENE_PATH = "Assets/VillageTimeEscape/Scenes/VillageTimeEscape_Main.unity";

        // ── Menu entry ───────────────────────────────────────────────────────────────
        [MenuItem("Tools/Village Time Escape/Generate Main Scene")]
        public static void GenerateScene()
        {
            // ── 1. Guard: never overwrite the Demo scenes ────────────────────────────
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (activeScene.path.Contains("EscapePuzzleKitFree"))
            {
                EditorUtility.DisplayDialog("Village Time Escape",
                    "The active scene is the EscapePuzzleKit Demo scene.\n" +
                    "Switch to a different scene first, then run this tool again.", "OK");
                return;
            }

            // ── 2. Create or open the target scene ───────────────────────────────────
            EnsureFolders();

            bool sceneExists = File.Exists(Path.Combine(Application.dataPath, "../" + SCENE_PATH));
            UnityEngine.SceneManagement.Scene scene;

            if (sceneExists)
            {
                if (!EditorUtility.DisplayDialog("Village Time Escape",
                    $"Scene already exists at:\n{SCENE_PATH}\n\nOpen it and update only missing objects?",
                    "Yes – update", "Cancel"))
                    return;

                scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            // ── 3. Build the scene contents (idempotent) ─────────────────────────────
            BuildLighting();
            BuildGround();
            BuildHouse();
            BuildPlayer();
            BuildPuzzle();

            // ── 4. Save ──────────────────────────────────────────────────────────────
            EditorSceneManager.SaveScene(scene, SCENE_PATH);
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Village Time Escape",
                $"Scene saved to:\n{SCENE_PATH}\n\n" +
                "Press Play to test.\n\n" +
                "TESTING CHECKLIST\n" +
                "─────────────────\n" +
                "□ WASD moves the player\n" +
                "□ Mouse rotates the camera\n" +
                "□ Look at the brass key → prompt shows [E] TAKE\n" +
                "□ Press E → key disappears, inventory updated (Tab to check)\n" +
                "□ Look at locked door → prompt shows [E] UNLOCK or locked msg\n" +
                "□ Press E without key → 'It's locked.' message\n" +
                "□ After picking up key, press E on door → door opens\n" +
                "□ Player can walk through the open doorway", "OK");
        }

        // ── Helpers ──────────────────────────────────────────────────────────────────

        static void EnsureFolders()
        {
            string[] folders = {
                "Assets/VillageTimeEscape",
                "Assets/VillageTimeEscape/Scenes",
                "Assets/VillageTimeEscape/Editor",
                "Assets/VillageTimeEscape/Scripts",
                "Assets/VillageTimeEscape/Prefabs",
                "Assets/VillageTimeEscape/Materials",
                "Assets/VillageTimeEscape/UI",
                "Assets/VillageTimeEscape/Audio"
            };
            foreach (var f in folders)
                if (!AssetDatabase.IsValidFolder(f))
                    AssetDatabase.CreateFolder(
                        Path.GetDirectoryName(f).Replace('\\', '/'),
                        Path.GetFileName(f));
        }

        static bool SceneHas(string name) =>
            GameObject.Find(name) != null;

        // ── Lighting ─────────────────────────────────────────────────────────────────
        static void BuildLighting()
        {
            if (!SceneHas("VTE_Sun"))
            {
                var sun = new GameObject("VTE_Sun");
                var light = sun.AddComponent<Light>();
                light.type  = LightType.Directional;
                light.color = new Color(1f, 0.95f, 0.84f);
                light.intensity = 1.2f;
                light.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.35f, 0.40f, 0.50f);
                RenderSettings.fogColor = new Color(0.55f, 0.60f, 0.65f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 30f;
                RenderSettings.fogEndDistance   = 80f;
            }
        }

        // ── Ground ───────────────────────────────────────────────────────────────────
        static void BuildGround()
        {
            if (!SceneHas("VTE_Ground"))
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "VTE_Ground";
                ground.transform.localScale = new Vector3(10f, 1f, 10f);  // 100 × 100 m
                ground.transform.position   = Vector3.zero;

                // URP-compatible green-ish material
                var mat = new Material(GetDefaultURPLit());
                mat.color = new Color(0.28f, 0.38f, 0.22f);
                mat.name  = "Ground_VTE";
                ground.GetComponent<MeshRenderer>().sharedMaterial = mat;
                AssetDatabase.CreateAsset(mat, "Assets/VillageTimeEscape/Materials/Ground_VTE.mat");
            }
        }

        // ── House ────────────────────────────────────────────────────────────────────
        static void BuildHouse()
        {
            if (!SceneHas("VTE_House"))
            {
                var housePrefab = LoadPrefab(GUID_OLD_HOUSE_PREFAB, "OldHousePrefab");
                if (housePrefab == null)
                {
                    Debug.LogWarning("[VTE] OldHousePrefab not found – placing a placeholder cube instead.");
                    var ph = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    ph.name = "VTE_House";
                    ph.transform.position   = new Vector3(0f, 2f, 8f);
                    ph.transform.localScale = new Vector3(8f, 5f, 10f);
                    return;
                }

                var house = (GameObject)PrefabUtility.InstantiatePrefab(housePrefab);
                house.name = "VTE_House";
                // Place house so its entrance faces –Z (toward player spawn at z = -7)
                house.transform.position = new Vector3(0f, 0f, 8f);
                house.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        // ── Player ───────────────────────────────────────────────────────────────────
        static void BuildPlayer()
        {
            if (!SceneHas("VTE_Player"))
            {
                // Root: CharacterController + FirstPersonWalker
                var playerGO = new GameObject("VTE_Player");
                playerGO.transform.position = new Vector3(0f, 1f, -7f);   // in front of house

                var cc = playerGO.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.center = new Vector3(0f, 0.9f, 0f);
                cc.radius = 0.3f;
                cc.stepOffset = 0.4f;
                cc.skinWidth  = 0.04f;

                // Use the kit's FirstPersonWalker (lives in EscapePuzzleKitFree assembly)
                var walker = playerGO.AddComponent<HeyHeyThere.EscapePuzzleKitFree.FirstPersonWalker>();

                // Camera child at eye height
                var camGO = new GameObject("VTE_Camera");
                camGO.transform.SetParent(playerGO.transform, false);
                camGO.transform.localPosition = new Vector3(0f, 1.65f, 0f);

                var cam = camGO.AddComponent<Camera>();
                cam.fieldOfView = 75f;
                cam.nearClipPlane = 0.08f;

                camGO.AddComponent<AudioListener>();

                // Interactor on the camera
                var interactor = camGO.AddComponent<HeyHeyThere.EscapePuzzleKitFree.Interactor>();
                interactor.reach    = 2.5f;
                interactor.readKeys = true;

                // Hud requires ExamineView on same GO
                camGO.AddComponent<HeyHeyThere.EscapePuzzleKitFree.ExamineView>();
                var hud = camGO.AddComponent<HeyHeyThere.EscapePuzzleKitFree.Hud>();

                // Wire the key_brass item into the Hud catalogue so saves can find it
                var keyBrassItem = LoadAsset<HeyHeyThere.EscapePuzzleKitFree.Item>(
                                        GUID_KEY_BRASS_ITEM, "key_brass");
                if (keyBrassItem != null)
                    hud.catalogue = new[] { keyBrassItem };

                // Wire the view transform into the walker
                walker.view = camGO.transform;
            }
        }

        // ── Puzzle objects ───────────────────────────────────────────────────────────
        static void BuildPuzzle()
        {
            BuildLockedDoor();
            BuildKeyPickup();
            BuildCabinet();
        }

        static void BuildLockedDoor()
        {
            if (!SceneHas("VTE_LockedDoor"))
            {
                var doorPrefab = LoadPrefab(GUID_DOOR_WOOD_PREFAB, "door_wood");
                GameObject doorGO;

                if (doorPrefab != null)
                {
                    doorGO = (GameObject)PrefabUtility.InstantiatePrefab(doorPrefab);
                }
                else
                {
                    Debug.LogWarning("[VTE] door_wood prefab not found – using a placeholder.");
                    doorGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    doorGO.transform.localScale = new Vector3(1f, 2.2f, 0.1f);
                }

                doorGO.name = "VTE_LockedDoor";
                // Place it in the doorway of the house facing the player (house at z=8, entrance at z≈4)
                doorGO.transform.position = new Vector3(0f, 0f, 2.8f);
                doorGO.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

                // Configure the Door component
                var door = doorGO.GetComponentInChildren<HeyHeyThere.EscapePuzzleKitFree.Door>();
                if (door == null)
                    door = doorGO.AddComponent<HeyHeyThere.EscapePuzzleKitFree.Door>();

                door.lockState   = HeyHeyThere.EscapePuzzleKitFree.Door.Lock.Locked;
                door.lockedText  = "It's locked. I need a key.";
                door.label       = "House Door";
                door.focusIcon   = HeyHeyThere.EscapePuzzleKitFree.Interactable.Icon.Door;
                door.lockedObjective = "Find the brass key to unlock the house door.";

                // Set key reference
                var keyBrassItem = LoadAsset<HeyHeyThere.EscapePuzzleKitFree.Item>(
                                        GUID_KEY_BRASS_ITEM, "key_brass");
                if (keyBrassItem != null)
                    door.key = keyBrassItem;
                else
                    Debug.LogWarning("[VTE] key_brass Item asset not found. Assign it manually to VTE_LockedDoor > Door > key.");

                // Load sound references from the kit
                var lockedClip  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EscapePuzzleKitFree/Sounds/door_locked.wav");
                var unlockClip  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EscapePuzzleKitFree/Sounds/unlock.wav");
                var openClip    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EscapePuzzleKitFree/Sounds/door_open_01.wav");
                var closeClip   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EscapePuzzleKitFree/Sounds/door_close_01.wav");

                if (lockedClip)  door.lockedSound  = lockedClip;
                if (unlockClip)  door.unlockSound  = unlockClip;
                if (openClip)    door.openSound     = openClip;
                if (closeClip)   door.closeSound    = closeClip;
            }
        }

        static void BuildKeyPickup()
        {
            if (!SceneHas("VTE_BrassKeyPickup"))
            {
                var keyPrefab = LoadPrefab(GUID_KEY_BRASS_PREFAB, "key_brass");
                GameObject keyGO;

                if (keyPrefab != null)
                {
                    keyGO = (GameObject)PrefabUtility.InstantiatePrefab(keyPrefab);
                }
                else
                {
                    Debug.LogWarning("[VTE] key_brass prefab not found – using a placeholder sphere.");
                    keyGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    keyGO.transform.localScale = Vector3.one * 0.15f;

                    // Manually add Pickup component as fallback
                    var pu = keyGO.AddComponent<HeyHeyThere.EscapePuzzleKitFree.Pickup>();
                    var keyBrassItem = LoadAsset<HeyHeyThere.EscapePuzzleKitFree.Item>(GUID_KEY_BRASS_ITEM, "key_brass");
                    if (keyBrassItem != null) pu.item = keyBrassItem;
                }

                keyGO.name = "VTE_BrassKeyPickup";
                // Place key on a flat surface well away from the door, easily visible
                keyGO.transform.position = new Vector3(-3f, 0.85f, -3f);
                keyGO.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

                // IMPORTANT: The kit needs a Collider on the pickup's parent (confirmed working in Demo)
                // Ensure a Box Collider exists at this level
                if (keyGO.GetComponent<Collider>() == null)
                {
                    var col = keyGO.AddComponent<BoxCollider>();
                    col.size   = new Vector3(0.3f, 0.15f, 0.3f);
                    col.center = new Vector3(0f, 0.05f, 0f);
                }

                // Make sure Pickup has item wired
                var pickup = keyGO.GetComponentInChildren<HeyHeyThere.EscapePuzzleKitFree.Pickup>();
                if (pickup != null)
                {
                    var keyBrassItem = LoadAsset<HeyHeyThere.EscapePuzzleKitFree.Item>(GUID_KEY_BRASS_ITEM, "key_brass");
                    if (keyBrassItem != null && pickup.item == null)
                        pickup.item = keyBrassItem;

                    var pickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EscapePuzzleKitFree/Sounds/item_pickup.wav");
                    if (pickupClip && pickup.takeSound == null)
                        pickup.takeSound = pickupClip;
                }

                // Add a simple crate/pedestal so the key sits on something visible
                var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.name = "VTE_KeyCrate";
                crate.transform.position   = new Vector3(-3f, 0.4f, -3f);
                crate.transform.localScale  = new Vector3(0.6f, 0.8f, 0.6f);
                var crateMat = new Material(GetDefaultURPLit());
                crateMat.color = new Color(0.55f, 0.38f, 0.22f);
                crate.GetComponent<MeshRenderer>().sharedMaterial = crateMat;

                // Note near the key directing the player
                BuildClueNote(new Vector3(-2f, 1.1f, -3f));
            }
        }

        static void BuildClueNote(Vector3 position)
        {
            if (!SceneHas("VTE_ClueNote"))
            {
                var notePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/EscapePuzzleKitFree/Prefabs/note.prefab");

                GameObject noteGO;
                if (notePrefab != null)
                {
                    noteGO = (GameObject)PrefabUtility.InstantiatePrefab(notePrefab);
                }
                else
                {
                    noteGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    noteGO.transform.localScale = new Vector3(0.2f, 0.3f, 0.1f);
                }

                noteGO.name = "VTE_ClueNote";
                noteGO.transform.position = position;
                noteGO.transform.rotation = Quaternion.Euler(0f, 30f, 0f);

                // Wire text into the note's Pickup/Interactable if present
                var pickup = noteGO.GetComponentInChildren<HeyHeyThere.EscapePuzzleKitFree.Pickup>();
                if (pickup != null)
                {
                    pickup.examine = true;
                    pickup.label   = "Torn Note";
                }
            }
        }

        static void BuildCabinet()
        {
            if (!SceneHas("VTE_Cabinet"))
            {
                var cabinetPrefab = LoadPrefab(GUID_CABINET_DRAWERS, "cabinet_drawers");
                if (cabinetPrefab == null)
                {
                    Debug.LogWarning("[VTE] cabinet_drawers prefab not found – skipping.");
                    return;
                }

                var cabinet = (GameObject)PrefabUtility.InstantiatePrefab(cabinetPrefab);
                cabinet.name = "VTE_Cabinet";
                cabinet.transform.position = new Vector3(4f, 0f, -4f);
                cabinet.transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            }
        }

        // ── Asset loading helpers ─────────────────────────────────────────────────────
        static GameObject LoadPrefab(string guid, string humanName)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning($"[VTE] Prefab '{humanName}' (GUID {guid}) not found in AssetDatabase.");
                return null;
            }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                Debug.LogWarning($"[VTE] Could not load prefab at path: {path}");
            return go;
        }

        static T LoadAsset<T>(string guid, string humanName) where T : UnityEngine.Object
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning($"[VTE] Asset '{humanName}' (GUID {guid}) not found.");
                return null;
            }
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                Debug.LogWarning($"[VTE] Could not load {typeof(T).Name} at: {path}");
            return asset;
        }

        static Shader GetDefaultURPLit()
        {
            // Try URP Lit, fall back to Standard
            var s = Shader.Find("Universal Render Pipeline/Lit");
            return s != null ? s : Shader.Find("Standard");
        }
    }
}
