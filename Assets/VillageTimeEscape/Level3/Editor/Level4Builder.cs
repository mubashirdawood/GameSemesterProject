// ─────────────────────────────────────────────────────────────────────────────
//  LEVEL 4  The Lightkeeper's Trial  (WoodenHouse_1 (2), west, by the red-roofed house)
//     a. The Lightkeeper's key (from the Level 3 safe) opens the house.
//     b. It's dark: the fuse box is empty. A note on it: "spare fuse in the crate behind the bakery".
//     c. Bakery crate → FUSE → fuse box → power.
//     d. Riddle: "From the first light to the darkest hour, wake the flames as the day goes by."
//        Four lamps labelled DUSK, DAWN, MIDNIGHT, NOON (scrambled). Correct: DAWN, NOON, DUSK, MIDNIGHT.
//        A wrong lamp puts all of them out.
//     e. Solved → CHAPTER 1 COMPLETE: a beam of light rises over the great gate, the gate opens,
//        walking through loads the Chapter 2 scene (created once, never overwritten).
// ─────────────────────────────────────────────────────────────────────────────
using System;
using System.IO;
using System.Linq;
using HeyHeyThere.EscapePuzzleKitFree;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace VillageTimeEscapeTools
{
using Door = HeyHeyThere.EscapePuzzleKitFree.Door;

public static partial class Level3Builder
{
    const string L4Folder = "Assets/VillageTimeEscape/Level4";
    const string CandlePrefab = "Assets/FantasyEnvironments/Environments/Town/Prefabs/Furniture_candlestick1.prefab";

    struct L4Refs { public Transform door, inside, bakeryCrate, fuseBox; }

    static L4Refs BuildLevel4(Transform root, Items items, StoryBeat chapterDone)
    {
        var refs = new L4Refs();
        var house = Find("WoodenHouse_1 (2)");
        var refHouse = Find("WoodenHouse_1");
        var refDoor = Find("door_wood");
        var bakery = Find("Baker_house");
        if (house == null || refHouse == null || refDoor == null)
        {
            Debug.LogWarning("[VTE] Level 4 skipped: WoodenHouse_1 (2), WoodenHouse_1 or door_wood missing.");
            return refs;
        }
        EnsureFolder(L4Folder);
        var flameMat = UnlitMaterial("VTE_Flame", new Color(1f, 0.62f, 0.2f));

        // Door pose: same place in the house as door_wood sits in WoodenHouse_1 (same model).
        var refYaw = refHouse.transform.eulerAngles.y;
        var yaw = house.transform.eulerAngles.y;
        var rs = refHouse.transform.lossyScale; var hs = house.transform.lossyScale;
        var local = Quaternion.Inverse(Quaternion.Euler(0, refYaw, 0)) * (refDoor.transform.position - refHouse.transform.position);
        local = new Vector3(local.x / rs.x, local.y / rs.y, local.z / rs.z);
        var doorPos = house.transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.Scale(local, hs);
        var doorYaw = yaw + Mathf.DeltaAngle(refYaw, refDoor.transform.eulerAngles.y);
        var ds = refDoor.transform.lossyScale;
        var floorY = doorPos.y;

        // Hide the old ajar leaf "d" and put a real locked door in the doorway.
        var oldLeaf = house.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "d");
        if (oldLeaf != null)
        {
            foreach (var d in oldLeaf.GetComponents<Door>()) Undo.DestroyObjectImmediate(d);
            Undo.RecordObject(oldLeaf.gameObject, "hide old leaf");
            oldLeaf.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldLeaf.gameObject);
        }
        var banner = Banner(root, "VTE_Banner_L4", "LEVEL 4", "The Lightkeeper's Trial");
        var l4Start = Beat(root, "VTE_L4_Beat_Start", StoryBeat.When.Fired, "",
            "Find out why the Lightkeeper's lamps went dark.");
        l4Start.setsFlag = F_L4Door;
        Listen(l4Start.onFired, banner.Show);

        var doorGO = Prop(root, "door_wood", "VTE_L4_LightkeeperDoor", doorPos, doorYaw);
        doorGO.transform.localScale = new Vector3(ds.x / rs.x * hs.x, ds.y / rs.y * hs.y, ds.z / rs.z * hs.z);
        var door = doorGO.GetComponentInChildren<Door>();
        door.lockState = Door.Lock.Locked;
        door.key = items.lantern;
        door.label = "Lightkeeper's door";
        door.lockedText = "Locked. A little lantern is carved above the keyhole.";
        door.lockedObjective = "";
        door.unlockSound = Sound("unlock.wav");
        door.lockedSound = Sound("door_locked.wav");
        Listen(door.onUnlocked, l4Start.Fire);
        refs.door = doorGO.transform;

        // House frame helpers: lx across the house, dz = metres in from the door.
        Vector3 P(float lx, float dz) => AtFloor(House(house.transform, lx, local.z * hs.z + dz), floorY);
        var inward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        var inside = new GameObject("VTE_L4_Inside").transform;
        inside.SetParent(root);
        inside.position = P(0f, 3.5f);
        refs.inside = inside;

        var enter = Beat(root, "VTE_L4_Beat_Enter", StoryBeat.When.OnEnter,
            "So dark... Four lamps, a fuse box, and something written on the far wall.", "");
        enter.needsFlag = F_L4Door;
        enter.transform.SetPositionAndRotation(P(0f, 1.6f) + Vector3.up * 1.2f, Quaternion.Euler(0, yaw, 0));
        var eb = enter.gameObject.AddComponent<BoxCollider>(); eb.isTrigger = true; eb.size = new Vector3(3f, 2.5f, 1.4f);

        // b/c. Fuse box (empty) and the bakery crate with the fuse.
        var fuseClue = Beat(root, "VTE_L4_Beat_FuseClue", StoryBeat.When.Fired, "",
            "Find the spare fuse in the crate behind the bakery.");
        fuseClue.setsFlag = F_FuseClue;
        var gotFuse = Beat(root, "VTE_L4_Beat_Fuse", StoryBeat.When.Fired, "A spare fuse! Back to the Lightkeeper's house.",
            "Put the fuse in the Lightkeeper's fuse box.");
        gotFuse.setsFlag = F_Fuse;
        var powerOn = Beat(root, "VTE_L4_Beat_Power", StoryBeat.When.Fired,
            "*hum* Power! Now the lamps can be lit... but in which order?",
            "Light the four lamps in the right order. Read the riddle on the wall.");

        var fuseBoxGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fuseBoxGO.name = "VTE_L4_FuseBox";
        fuseBoxGO.transform.SetParent(root);
        fuseBoxGO.transform.SetPositionAndRotation(P(2.3f, 1.6f) + Vector3.up * 1.3f, Quaternion.Euler(0, yaw - 90f, 0));
        fuseBoxGO.transform.localScale = new Vector3(0.55f, 0.8f, 0.25f);
        fuseBoxGO.GetComponent<Renderer>().sharedMaterial = LitMaterial("VTE_FuseBox", new Color(0.25f, 0.27f, 0.3f));
        Label(fuseBoxGO.transform, "FUSE BOX", new Vector3(0, 0.62f, -0.52f), 0.012f, new Color(1f, 0.85f, 0.3f), true);
        var fuseBox = fuseBoxGO.AddComponent<FuseBox>();
        fuseBox.item = items.fuse;
        fuseBox.label = "Fuse box";
        fuseBox.flag = F_Power;
        fuseBox.missingText = "The fuse box is empty. A note is pinned to it: \"Spare fuse is in the old crate behind the bakery. - L.\"";
        fuseBox.onSound = Sound("unlock.wav");
        fuseBox.refusedSound = Sound("error.wav");
        UnityEventTools.AddVoidPersistentListener(fuseBox.onRefused, fuseClue.Fire);
        Listen(fuseBox.onSwitchedOn, powerOn.Fire);
        refs.fuseBox = fuseBoxGO.transform;

        // Room light that comes on with the power.
        var roomLight = new GameObject("VTE_L4_RoomLight").AddComponent<Light>();
        roomLight.transform.SetParent(root);
        roomLight.transform.position = P(0f, 3.5f) + Vector3.up * 2.6f;
        roomLight.type = LightType.Point; roomLight.range = 9f; roomLight.intensity = 1.6f; roomLight.color = new Color(1f, 0.85f, 0.6f);
        roomLight.gameObject.SetActive(false);
        UnityEventTools.AddBoolPersistentListener(fuseBox.onSwitchedOn,
            (UnityAction<bool>)Delegate.CreateDelegate(typeof(UnityAction<bool>), roomLight.gameObject, "SetActive"), true);

        if (bakery != null)
        {
            var bb = Bounds(bakery);
            var awayFromVillage = bb.center - new Vector3(800f, bb.center.y, 480f); awayFromVillage.y = 0; awayFromVillage.Normalize();
            var cp = bb.center + awayFromVillage * (Mathf.Max(bb.extents.x, bb.extents.z) + 1.2f);
            cp = Ground(cp);
            var crate = Prop(root, "chest_wood", "VTE_L4_BakeryCrate", cp, Quaternion.LookRotation(-awayFromVillage).eulerAngles.y + 180f);
            var st = crate.GetComponentInChildren<Stash>();
            st.item = items.fuse; st.beat = gotFuse; st.label = "Old crate";
            refs.bakeryCrate = crate.transform;
        }

        // d. The four lamps (scrambled positions) and the riddle.
        var puzzleGO = new GameObject("VTE_L4_LampPuzzle");
        puzzleGO.transform.SetParent(root);
        puzzleGO.transform.position = inside.position;
        var puzzle = puzzleGO.AddComponent<LanternPuzzle>();
        puzzle.order = new[] { "DAWN", "NOON", "DUSK", "MIDNIGHT" };
        puzzle.powerFlag = F_Power;
        puzzle.solvedFlag = "vte_l4_done";
        puzzle.noPowerText = "The lamp won't light. There's no power in the house.";
        puzzle.lightSound = Sound("cursor_01.wav");
        puzzle.wrongSound = Sound("error.wav");
        puzzle.solvedSound = Sound("unlock.wav");
        Listen(puzzle.onSolved, chapterDone.Fire);

        var lamps = new (string id, float lx, float dz)[] { ("DUSK", -2.1f, 2.4f), ("DAWN", 2.1f, 3.8f), ("MIDNIGHT", -2.1f, 5.2f), ("NOON", 1.3f, 6.1f) };
        foreach (var (id, lx, dz) in lamps)
            Lantern(puzzleGO.transform, id, P(lx, dz), flameMat);

        var riddleT = Carving(root, "VTE_L4_Riddle", "From the first light\nto the darkest hour,", "wake the flames as the day goes by.",
            P(0f, 6.9f) + Vector3.up * 2.3f, Quaternion.LookRotation(inward),
            "\"From the first light to the darkest hour, wake the flames as the day goes by.\"", null);
        riddleT.GetComponent<TextMesh>().characterSize = 0.018f;
        riddleT.GetComponent<TextMesh>().color = new Color(1f, 0.8f, 0.45f);
        return refs;
    }

    static void Lantern(Transform parent, string id, Vector3 floorPos, Material flameMat)
    {
        var go = new GameObject("VTE_L4_Lamp_" + id);
        go.transform.SetParent(parent);
        go.transform.position = floorPos;
        float top = 1.3f;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CandlePrefab);
        if (prefab != null)
        {
            var c = (GameObject)PrefabUtility.InstantiatePrefab(prefab, go.transform);
            PrefabUtility.UnpackPrefabInstance(c, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            c.transform.localPosition = Vector3.zero;
            var b = Bounds(c);
            var s = b.size.y > 0.01f ? 1.3f / b.size.y : 1f;
            c.transform.localScale = Vector3.one * s;
            b = Bounds(c);
            c.transform.position += Vector3.up * (floorPos.y - b.min.y);
            top = Bounds(c).max.y - floorPos.y;
            foreach (var col in c.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
        }
        else
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.transform.SetParent(go.transform, false);
            post.transform.localScale = new Vector3(0.12f, 0.65f, 0.12f);
            post.transform.localPosition = Vector3.up * 0.65f;
            Object.DestroyImmediate(post.GetComponent<Collider>());
        }
        var box = go.AddComponent<BoxCollider>();
        box.center = Vector3.up * (top * 0.5f); box.size = new Vector3(0.5f, top, 0.5f);

        var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "Flame";
        flame.transform.SetParent(go.transform, false);
        flame.transform.localPosition = Vector3.up * (top + 0.08f);
        flame.transform.localScale = new Vector3(0.12f, 0.2f, 0.12f);
        Object.DestroyImmediate(flame.GetComponent<Collider>());
        flame.GetComponent<Renderer>().sharedMaterial = flameMat;
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(go.transform, false);
        light.transform.localPosition = Vector3.up * (top + 0.15f);
        light.type = LightType.Point; light.range = 4.5f; light.intensity = 2.2f; light.color = new Color(1f, 0.7f, 0.35f);

        var lamp = go.AddComponent<PuzzleLantern>();
        lamp.id = id; lamp.label = id + " lamp"; lamp.flame = flame; lamp.flameLight = light;
        Label(go.transform, id, Vector3.up * (top + 0.45f), 0.02f, new Color(0.95f, 0.9f, 0.8f), false).AddComponent<FaceCamera>();
    }

    static GameObject Label(Transform parent, string text, Vector3 localPos, float size, Color color, bool keepParentScale)
    {
        var t = new GameObject("Label").AddComponent<TextMesh>();
        t.transform.SetParent(parent, false);
        t.transform.localPosition = localPos;
        if (!keepParentScale)
        {
            var ls = parent.lossyScale;
            t.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
        }
        t.text = text; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
        t.fontSize = 100; t.characterSize = size; t.fontStyle = FontStyle.Bold; t.color = color;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) { t.font = font; t.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        return t.gameObject;
    }

    // ── Beacon over the great gate ────────────────────────────────────────
    static VillageBeacon BuildBeacon(Transform root, Vector3 ground)
    {
        EnsureFolder(L4Folder);
        var go = new GameObject("VTE_GateBeacon");
        go.transform.SetParent(root);
        go.transform.position = ground;
        var visuals = new GameObject("Visuals");
        visuals.transform.SetParent(go.transform, false);
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "Beam";
        beam.transform.SetParent(visuals.transform, false);
        beam.transform.localPosition = Vector3.up * 35f;
        beam.transform.localScale = new Vector3(0.6f, 35f, 0.6f);
        Object.DestroyImmediate(beam.GetComponent<Collider>());
        var r = beam.GetComponent<Renderer>();
        r.sharedMaterial = UnlitMaterial("VTE_Beam", new Color(1f, 0.85f, 0.35f));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var l1 = new GameObject("GlowLow").AddComponent<Light>();
        l1.transform.SetParent(visuals.transform, false); l1.transform.localPosition = Vector3.up * 3f;
        l1.type = LightType.Point; l1.range = 18f; l1.intensity = 5f; l1.color = new Color(1f, 0.8f, 0.4f);
        var l2 = new GameObject("GlowHigh").AddComponent<Light>();
        l2.transform.SetParent(visuals.transform, false); l2.transform.localPosition = Vector3.up * 12f;
        l2.type = LightType.Point; l2.range = 30f; l2.intensity = 4f; l2.color = new Color(1f, 0.85f, 0.45f);
        var b = go.AddComponent<VillageBeacon>();
        b.visuals = visuals; b.beam = beam.transform; b.lights = new[] { l1, l2 };
        return b;
    }

    // ── Chapter 2 scene (created once) ────────────────────────────────────
    static bool EnsureChapter2Scene(Scene village)
    {
        var made = false;
        if (!File.Exists(Chapter2Path))
        {
            made = true;
            var player = Find("Player"); var cam = Find("Main Camera");
            var ui = Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include)?.gameObject;
            var volume = Find("Global Volume");
            var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            GameObject Copy(GameObject src)
            {
                if (src == null) return null;
                var c = Object.Instantiate(src);
                c.name = src.name;
                SceneManager.MoveGameObjectToScene(c, newScene);
                return c;
            }
            var p = Copy(player); var c2 = Copy(cam); Copy(ui); Copy(volume);
            if (p != null)
            {
                p.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -60f), Quaternion.identity);
                var ctrl = p.GetComponent<SmoothPlayerController>();
                if (ctrl != null && c2 != null) ctrl.cameraTransform = c2.transform;
                var bridge = p.GetComponentInChildren<ThirdPersonInteractBridge>(true);
                if (bridge != null) { bridge.player = p.transform; bridge.viewCamera = c2 != null ? c2.transform : null; }
                foreach (var i in p.GetComponentsInChildren<Interactor>(true)) i.body = p.transform;
            }
            if (c2 != null)
            {
                c2.transform.SetPositionAndRotation(new Vector3(0f, 2.5f, -65f), Quaternion.Euler(12f, 0f, 0f));
                var orbit = c2.GetComponent<VTEOrbitCamera>();
                if (orbit != null && p != null) orbit.target = p.transform;
            }

            SceneManager.SetActiveScene(newScene);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(0.78f, 0.86f, 1f); sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(32f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = new Color(0.82f, 0.87f, 0.93f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Snow_Ground";
            ground.transform.localScale = new Vector3(40f, 1f, 40f);
            var snowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VillageTimeEscape/Textures/Snow015_1K-JPG_Color.jpg");
            var snow = LitMaterial("VTE_Snow", Color.white);
            if (snowTex != null) { snow.SetTexture("_BaseMap", snowTex); snow.mainTexture = snowTex; snow.SetTextureScale("_BaseMap", new Vector2(60f, 60f)); EditorUtility.SetDirty(snow); }
            ground.GetComponent<Renderer>().sharedMaterial = snow;

            var env = new GameObject("Environment").transform;
            ground.transform.SetParent(env);
            var mountain = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Snow Mountain/Prefab/mountain_Snow_000.prefab");
            var rocks = Enumerable.Range(1, 4).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Hill Rock Mountain Terrain/Prefab/rock_set_0{i}.prefab")).Where(g => g != null).ToArray();
            var tree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hill Rock Mountain Terrain/Prefab/tree_02.prefab");
            if (mountain != null)
                foreach (var (pos, ry) in new[] { (new Vector3(0, 0, 150), 0f), (new Vector3(150, 0, 30), 90f), (new Vector3(-150, 0, 30), 200f), (new Vector3(-90, 0, 140), 40f), (new Vector3(100, 0, 140), 300f) })
                { var m = (GameObject)PrefabUtility.InstantiatePrefab(mountain, newScene); m.transform.SetParent(env); m.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, ry, 0)); }
            var rnd = new System.Random(7);
            for (var i = 0; i < 14 && rocks.Length > 0; i++)
            {
                var side = i % 2 == 0 ? -1 : 1;
                var pos = new Vector3(side * (9f + (float)rnd.NextDouble() * 14f), 0, -40f + i * 9f);
                var r = (GameObject)PrefabUtility.InstantiatePrefab(rocks[i % rocks.Length], newScene);
                r.transform.SetParent(env); r.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0));
            }
            for (var i = 0; i < 20 && tree != null; i++)
            {
                var side = i % 2 == 0 ? -1 : 1;
                var pos = new Vector3(side * (16f + (float)rnd.NextDouble() * 25f), 0, -50f + i * 7f);
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tree, newScene);
                t.transform.SetParent(env); t.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0));
            }

            var flow = new GameObject("VTE_Chapter2_Flow");
            var banner = flow.AddComponent<LevelBanner>();
            banner.title = "CHAPTER 2"; banner.subtitle = "The Frozen Pass";
            var start = flow.AddComponent<StoryBeat>();
            start.when = StoryBeat.When.OnStart; start.once = true;
            start.subtitle = "So cold... The village is behind me. The pass leads up into the mountains.";
            start.objective = "Explore the Frozen Pass.";
            Listen(start.onFired, banner.Show);
            flow.AddComponent<QuestGuide>();
            new GameObject("VTE_Chapter2_Levels");   // put the next levels under here

            EditorSceneManager.SaveScene(newScene, Chapter2Path);
            SceneManager.SetActiveScene(village);
            EditorSceneManager.CloseScene(newScene, true);
        }

        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == village.path)) list.Insert(0, new EditorBuildSettingsScene(village.path, true));
        if (!list.Any(s => s.path == Chapter2Path)) list.Add(new EditorBuildSettingsScene(Chapter2Path, true));
        EditorBuildSettings.scenes = list.ToArray();
        return made;
    }

    // ── small helpers ─────────────────────────────────────────────────────
    static Vector3 Ground(Vector3 p)
    {
        var hits = Physics.RaycastAll(new Vector3(p.x, p.y + 30f, p.z), Vector3.down, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return hits.Length > 0 ? new Vector3(p.x, hits.OrderBy(h => h.distance).First().point.y, p.z) : p;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material UnlitMaterial(string name, Color color) => MakeMat(name, "Universal Render Pipeline/Unlit", color);
    static Material LitMaterial(string name, Color color) => MakeMat(name, "Universal Render Pipeline/Lit", color);

    static Material MakeMat(string name, string shader, Color color)
    {
        EnsureFolder(L4Folder);
        var path = $"{L4Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find(shader) ?? Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }
}
}
