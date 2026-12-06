// ─────────────────────────────────────────────────────────────────────────────
//  Village Time Escape – full game build (Levels 1 → 2 → 3, connected)
//  Menu: Tools ▸ Village Time Escape ▸ Build Full Game (Levels 1-3)
//
//  LEVEL 1  The Forgotten Key      brass key → wooden house door
//  LEVEL 2  The Steel Door         code above the workbench → keypad → Keeper's house
//  LEVEL 3  The Clockmaker's Secret (harder, multi-step, across the village)
//     a. Keeper's house: search the chest → IRON KEY
//     b. Clockmaker's house (WoodenHouse_2 (1), west): iron key opens its door
//     c. Inside: search the drawers → SMALL KEY → opens the PADLOCK on the chest
//     d. Chest → TORN PAGE: "safe code 8 1 _ _, the rest is on the old watchtower"
//     e. Watchtower (north): "_ _ 5 3"  → player combines → 8153
//     f. Safe on the workbench → LIGHTKEEPER'S KEY  (Level 4, see Level4Builder.cs)
//  After Level 4 the great gate opens under a beam of light → Chapter 2 scene.
//
//  Also: smooth orbit camera (mouse look + WASD), quest guide marker, level banners.
//  Safe to run again: everything is rebuilt.
// ─────────────────────────────────────────────────────────────────────────────
using System;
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
    public const string SafeCode = "8153";
    const string Root = "VTE_L3_Level3";
    const string FlowRoot = "VTE_GameFlow";
    const string ItemFolder = "Assets/VillageTimeEscape/Level3/Items";
    const string KitPrefabs = "Assets/EscapePuzzleKitFree/Prefabs/";
    const string KitSounds = "Assets/EscapePuzzleKitFree/Sounds/";

    // Flags: each step of the game sets one; the quest guide follows them.
    const string F_KeyBrass = "vte_key_brass", F_WoodOpen = "vte_wood_open", F_CodeKnown = "vte_steel_code_known",
                 F_SteelOpen = "vte_steel_door_open", F_L2Done = "vte_l2_done", F_IronKey = "vte_iron_key",
                 F_ClockOpen = "vte_clock_open", F_SmallKey = "vte_small_key", F_Page = "vte_page",
                 F_Tower = "vte_tower_code", F_SafeOpen = "vte_safe_open", F_GateKey = "vte_gate_key",
                 F_GateOpen = "vte_gate_open", F_End = "vte_escaped",
                 F_L4Door = "vte_l4_door_open", F_FuseClue = "vte_fuse_clue", F_Fuse = "vte_fuse", F_Power = "vte_power_on";
    public const string Chapter2Name = "Chapter2_FrozenPass";
    public const string Chapter2Path = "Assets/VillageTimeEscape/Scenes/" + Chapter2Name + ".unity";

    [MenuItem("Tools/Village Time Escape/Build Full Game (Levels 1-3)")]
    public static void BuildAll()
    {
        if (!Level2Builder.Build(false))
            return;

        var scene = SceneManager.GetActiveScene();
        foreach (var name in new[] { Root, FlowRoot })
        {
            var old = Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        var player = Find("Player");
        var cam = Find("Main Camera");
        var keeperHouse = Find("WoodenHouse_2");
        var clockHouse = Find("WoodenHouse_2 (1)");
        var steelDoor = FindComp<Door>("door_steel");
        var woodDoor = FindComp<Door>("door_wood");
        var keyBrass = FindComp<Pickup>("key_brass");
        var tower = Find("Wall_tower2");
        var gate = Find("TownGate");
        var missing = new[] { ("Player", (Object)player), ("Main Camera", cam), ("WoodenHouse_2", keeperHouse),
            ("WoodenHouse_2 (1)", clockHouse), ("door_steel", steelDoor), ("door_wood", woodDoor), ("key_brass", keyBrass),
            ("Wall_tower2", tower), ("TownGate", gate) }.Where(p => p.Item2 == null).Select(p => p.Item1).ToArray();
        if (missing.Length > 0)
        {
            EditorUtility.DisplayDialog("Full game", "Could not find in the scene:\n" + string.Join("\n", missing), "OK");
            return;
        }

        SetupCamera(cam, player.transform);

        var flow = new GameObject(FlowRoot).transform;
        var root = new GameObject(Root).transform;
        var items = CreateItems();

        // ── Banners ──────────────────────────────────────────────────────
        var b1 = Banner(flow, "VTE_Banner_L1", "LEVEL 1", "The Forgotten Key");
        var b2 = Banner(flow, "VTE_Banner_L2", "LEVEL 2", "The Steel Door");
        var b3 = Banner(flow, "VTE_Banner_L3", "LEVEL 3", "The Clockmaker's Secret");
        var bEnd = Banner(flow, "VTE_Banner_End", "CHAPTER 1 COMPLETE", "All four trials are done. Follow the light to the great gate!");

        // ── Level 1 (existing) hooked into the flow ─────────────────────
        var l1Start = Beat(flow, "VTE_Beat_L1_Start", StoryBeat.When.OnStart, "Where... am I? This village feels frozen in time.",
            "Find the brass key and get into the old wooden house.");
        Listen(l1Start.onFired, b1.Show);
        var l2Old = Find("VTE_L2_Level2");
        var oldStart = l2Old != null ? l2Old.transform.Find("VTE_L2_Beat_Start") : null;
        if (oldStart != null) Undo.DestroyObjectImmediate(oldStart.gameObject);   // replaced by l1Start

        var gotBrass = Beat(flow, "VTE_Beat_L1_Key", StoryBeat.When.Fired, "A brass key! It should open the old wooden house.",
            "Open the wooden house (north) with the brass key.");
        gotBrass.setsFlag = F_KeyBrass;
        Undo.RecordObject(keyBrass, "brass key beat");
        keyBrass.beat = gotBrass;
        PrefabUtility.RecordPrefabInstancePropertyModifications(keyBrass);

        // ── Level 2 start = wooden door unlocked ─────────────────────────
        var l2Start = Beat(flow, "VTE_Beat_L2_Start", StoryBeat.When.Fired, "Level 1 complete! The door creaks open...",
            "Search the wooden house for the steel door's code.");
        l2Start.setsFlag = F_WoodOpen;
        Listen(l2Start.onFired, b2.Show);
        Undo.RecordObject(woodDoor, "wood door");
        ClearListeners(woodDoor.onUnlocked, typeof(StoryBeat));
        Listen(woodDoor.onUnlocked, l2Start.Fire);
        PrefabUtility.RecordPrefabInstancePropertyModifications(woodDoor);

        // ── Level 3 start = walking into the Keeper's house ─────────────
        var l3Start = Beat(flow, "VTE_Beat_L3_Start", StoryBeat.When.Fired, "",
            "Search the Keeper's house. Something here must lead on.");
        l3Start.setsFlag = F_L2Done;
        Listen(l3Start.onFired, b3.Show);
        var exit2 = Find("VTE_L2_Level2")?.transform.Find("VTE_L2_ExitZone")?.GetComponent<LevelExitZone>();
        if (exit2 != null)
        {
            exit2.endsGame = false;
            exit2.next = l3Start;
            exit2.message = "Level 2 complete!";
            exit2.delay = 1.2f;
        }

        // ── Level 3 pieces ───────────────────────────────────────────────
        var keeperYaw = keeperHouse.transform.eulerAngles.y;
        var clockYaw = clockHouse.transform.eulerAngles.y;
        // Door offset in the house's own frame, measured from the Keeper's house and its steel door.
        var doorLocal = Quaternion.Inverse(Quaternion.Euler(0, keeperYaw, 0)) * (steelDoor.transform.position - keeperHouse.transform.position);
        var doorYawRel = Mathf.DeltaAngle(keeperYaw, steelDoor.transform.eulerAngles.y);
        var keeperFloor = steelDoor.transform.position.y;
        var clockFloor = clockHouse.transform.position.y + doorLocal.y;

        // a. Keeper's chest → iron key
        var gotIron = Beat(root, "VTE_L3_Beat_IronKey", StoryBeat.When.Fired,
            "An iron key with a little clock engraved on it... The Clockmaker's house, on the west side of the village!",
            "Take the iron key to the Clockmaker's house (west).");
        gotIron.setsFlag = F_IronKey;
        var keeperChest = Prop(root, "chest_wood", "VTE_L3_KeeperChest",
            AtFloor(House(keeperHouse.transform, 0f, doorLocal.z + 3.2f), keeperFloor), keeperYaw + 180f);
        var kStash = keeperChest.GetComponentInChildren<Stash>();
        kStash.item = items.iron; kStash.beat = gotIron; kStash.label = "Keeper's chest";
        Lamp(root, "VTE_L3_KeeperLamp", keeperChest.transform.position + Vector3.up * 2.2f, 7f, 2.2f);

        // b. Clockmaker's house door (replaces the ajar built-in leaf)
        var oldLeaf = clockHouse.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "WoodenHouse_door (1)");
        if (oldLeaf != null)
        {
            foreach (var d in oldLeaf.GetComponents<Door>()) Undo.DestroyObjectImmediate(d);
            Undo.RecordObject(oldLeaf.gameObject, "hide old leaf");
            oldLeaf.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldLeaf.gameObject);
        }
        var clockDoorGO = Prop(root, "door_wood", "VTE_L3_ClockmakerDoor",
            clockHouse.transform.position + Quaternion.Euler(0, clockYaw, 0) * doorLocal, clockYaw + doorYawRel);
        clockDoorGO.transform.localScale = steelDoor.transform.lossyScale;
        var clockDoor = clockDoorGO.GetComponentInChildren<Door>();
        clockDoor.lockState = Door.Lock.Locked;
        clockDoor.key = items.iron;
        clockDoor.label = "Clockmaker's door";
        clockDoor.lockedText = "Locked. A little clock is engraved around the keyhole.";
        clockDoor.lockedObjective = "";
        clockDoor.unlockSound = Sound("unlock.wav");
        clockDoor.lockedSound = Sound("door_locked.wav");
        var clockOpen = Beat(root, "VTE_L3_Beat_ClockOpen", StoryBeat.When.Fired, "",
            "Find a way into the Clockmaker's safe.");
        clockOpen.setsFlag = F_ClockOpen;
        Listen(clockDoor.onUnlocked, clockOpen.Fire);

        var inside = Beat(root, "VTE_L3_Beat_InsideClock", StoryBeat.When.OnEnter,
            "Drawers, a padlocked chest, a safe... The Clockmaker hid everything. Search it all.", "");
        inside.needsFlag = F_ClockOpen;
        inside.transform.position = AtFloor(House(clockHouse.transform, 0f, doorLocal.z + 2.2f), clockFloor) + Vector3.up * 1.2f;
        var ib = inside.gameObject.AddComponent<BoxCollider>(); ib.isTrigger = true; ib.size = new Vector3(3f, 2.5f, 1.5f);
        inside.transform.rotation = Quaternion.Euler(0, clockYaw, 0);
        var clockCenter = new GameObject("VTE_L3_ClockmakerInside").transform;
        clockCenter.SetParent(root);
        clockCenter.position = AtFloor(House(clockHouse.transform, 0f, doorLocal.z + 4f), clockFloor);
        Lamp(root, "VTE_L3_ClockLamp1", clockCenter.position + Vector3.up * 2.4f, 8f, 2.5f);

        // c. Drawers: the middle one hides the small key; the others are decoys.
        var gotSmall = Beat(root, "VTE_L3_Beat_SmallKey", StoryBeat.When.Fired, "A tiny key... it must fit that padlock.",
            "Open the padlocked chest.");
        gotSmall.setsFlag = F_SmallKey;
        var drawers = Prop(root, "cabinet_drawers", "VTE_L3_Drawers",
            AtFloor(House(clockHouse.transform, -2.1f, doorLocal.z + 4.6f), clockFloor), clockYaw + 90f);
        var dStashes = drawers.GetComponentsInChildren<Stash>();
        for (var i = 0; i < dStashes.Length; i++)
        {
            dStashes[i].label = "Drawer";
            if (i == 1) { dStashes[i].item = items.small; dStashes[i].beat = gotSmall; }
        }

        // d. Padlocked chest → torn page
        var gotPage = Beat(root, "VTE_L3_Beat_Page", StoryBeat.When.Fired,
            "Half of the safe code... the rest is carved on the old watchtower.",
            "Find the rest of the safe code at the old watchtower (north).");
        gotPage.setsFlag = F_Page;
        var chest = Prop(root, "chest_wood", "VTE_L3_LockedChest",
            AtFloor(House(clockHouse.transform, 1.9f, doorLocal.z + 6.2f), clockFloor), clockYaw + 180f);
        var cStash = chest.GetComponentInChildren<Stash>();
        cStash.item = items.page; cStash.beat = gotPage; cStash.label = "Padlocked chest";
        cStash.enabled = false;
        var cb = Bounds(chest);
        var facing = Quaternion.Euler(0, clockYaw + 180f, 0) * Vector3.forward;
        var padGO = Prop(root, "padlock", "VTE_L3_Padlock", cb.center + facing * (cb.extents.z + 0.06f) + Vector3.up * cb.extents.y * 0.35f, clockYaw + 180f);
        padGO.transform.localScale = Vector3.one * 1.8f;
        var pad = padGO.GetComponentInChildren<Padlock>();
        pad.item = items.small;
        pad.label = "Padlock";
        pad.missingText = "A sturdy padlock. I need a small key for it.";
        // Aiming anywhere at the locked chest tries the padlock (the padlock itself is small).
        var relay = cStash.gameObject.AddComponent<InteractRelay>();
        relay.target = pad;
        relay.label = "Padlocked chest";
        UnityEventTools.AddBoolPersistentListener(pad.onSwitchedOn,
            (UnityAction<bool>)Delegate.CreateDelegate(typeof(UnityAction<bool>), cStash, "set_enabled"), true);

        // e. Watchtower clue: the last two digits.
        var gotTower = Beat(root, "VTE_L3_Beat_Tower", StoryBeat.When.Fired,
            "_ _ 5 3 ... Put together with the torn page, that's the whole safe code!",
            "Go back to the Clockmaker's house and open the safe.");
        gotTower.setsFlag = F_Tower;
        var tb = Bounds(tower);
        var towerClue = Carving(root, "VTE_L3_TowerCarving", "_  _  " + SafeCode[2] + "  " + SafeCode[3], "~ the Clockmaker ~",
            new Vector3(tb.center.x, 2.3f, tb.min.z - 0.08f), Quaternion.identity,
            $"Numbers scratched into the stone: _ _ {SafeCode[2]} {SafeCode[3]}", gotTower);

        // f. Safe on a workbench → the Lightkeeper's key (leads to Level 4)
        var gotLanternKey = Beat(root, "VTE_L3_Beat_LanternKey", StoryBeat.When.Fired,
            "A key with a lantern engraved on it... The Lightkeeper's house, by the red-roofed house in the west!",
            "Level 3 complete! Take the lantern key to the Lightkeeper's house (west).");
        gotLanternKey.setsFlag = F_GateKey;
        var bench = Prop(root, "workbench", "VTE_L3_Workbench",
            AtFloor(House(clockHouse.transform, -1.6f, doorLocal.z + 7.0f), clockFloor), clockYaw + 180f);
        var benchTop = Bounds(bench).max.y;
        var safeGO = Prop(root, "safe_wall", "VTE_L3_Safe", bench.transform.position, clockYaw + 180f);
        var sb0 = Bounds(safeGO);
        safeGO.transform.position += Vector3.up * (benchTop - sb0.min.y + 0.01f);
        var safePad = safeGO.GetComponentInChildren<Keypad>();
        safePad.code = SafeCode;
        safePad.flag = F_SafeOpen;
        safePad.label = "Clockmaker's safe";
        safePad.wrongText = "Wrong code. The safe stays shut.";
        foreach (var c in safeGO.GetComponentsInChildren<Collider>(true))
            if (c.name.Contains("_key_") || c.name.Contains("_lamp")) c.enabled = false;
        var sStash = safeGO.GetComponentInChildren<Stash>();
        sStash.item = items.lantern; sStash.beat = gotLanternKey; sStash.label = "Safe";
        Lamp(root, "VTE_L3_ClockLamp2", bench.transform.position + Vector3.up * 2.2f, 6f, 2f);

        // g. The great village gate: sealed until all four trials are done (Level 4 opens it).
        var gateOpen = Beat(root, "VTE_Beat_ChapterDone", StoryBeat.When.Fired,
            "Somewhere in the north, the great gate groans open... A light rises over it!",
            "All trials complete! Go to the great village entrance (follow the light).");
        gateOpen.setsFlag = F_GateOpen;
        foreach (var bc in gate.GetComponents<Collider>())       // the gate's own auto-open trigger
        { Undo.RecordObject(bc, "gate trigger"); bc.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(bc); }
        var gb = Bounds(gate);
        var gateYaw = gate.transform.Find("Wall_gateL") != null ? gate.transform.Find("Wall_gateL").eulerAngles.y : 0f;
        var lockGO = new GameObject("VTE_L3_GateLock");
        lockGO.transform.SetParent(root);
        lockGO.transform.SetPositionAndRotation(new Vector3(gb.center.x, 2.2f, gb.center.z), Quaternion.Euler(0, gateYaw, 0));
        var lb = lockGO.AddComponent<BoxCollider>(); lb.size = new Vector3(6.2f, 4.4f, 1.2f);
        var gateDoor = lockGO.AddComponent<Door>();
        gateDoor.lockState = Door.Lock.Locked;
        gateDoor.label = "Great village gate";
        gateDoor.focusIcon = Interactable.Icon.Door;
        gateDoor.lockedText = "The great gate is sealed by old magic. Complete all four trials of the village first.";
        gateDoor.lockedSound = Sound("door_locked.wav");
        var opener = lockGO.AddComponent<GateOpener>();
        opener.gateAnimator = gate.GetComponent<Animator>();
        opener.lockObject = lockGO;
        Listen(gateOpen.onFired, opener.Open);
        Listen(gateOpen.onFired, bEnd.Show);
        var beacon = BuildBeacon(root, new Vector3(gb.center.x, gb.min.y, gb.center.z));
        Listen(gateOpen.onFired, beacon.Activate);

        // Walking through the open gate loads Chapter 2.
        var endZone = new GameObject("VTE_L3_EscapeZone");
        endZone.transform.SetParent(root);
        endZone.transform.SetPositionAndRotation(new Vector3(gb.center.x, 1.5f, gb.center.z), Quaternion.Euler(0, gateYaw, 0));
        var ez = endZone.AddComponent<BoxCollider>(); ez.isTrigger = true; ez.size = new Vector3(5f, 3f, 3.5f);
        var sceneGate = endZone.AddComponent<SceneGate>();
        sceneGate.needsFlag = F_GateOpen;
        sceneGate.sceneName = Chapter2Name;
        sceneGate.message = "Beyond the gate, a cold wind blows from the mountains...";
        sceneGate.fadeSeconds = 2.5f;

        // ── Level 4 (Lightkeeper's house) ────────────────────────────────
        var l4 = BuildLevel4(root, items, gateOpen);

        // ── Quest guide: where to go next ────────────────────────────────
        var guide = flow.gameObject.AddComponent<QuestGuide>();
        var l2 = Find("VTE_L2_Level2").transform;
        guide.steps = new[]
        {
            Step("Brass key", keyBrass.transform, F_KeyBrass, 0.8f),
            Step("Wooden house", woodDoor.transform, F_WoodOpen, 2.6f),
            Step("Search the house", l2.Find("VTE_L2_CodeCarving"), F_CodeKnown, 0.6f),
            Step("Steel door keypad", Find("keypad_prison").transform, F_SteelOpen, 1.4f),
            Step("Keeper's house", l2.Find("VTE_L2_ExitZone"), F_L2Done, 0.5f),
            Step("Keeper's chest", keeperChest.transform, F_IronKey, 1.2f),
            Step("Clockmaker's house", clockDoorGO.transform, F_ClockOpen, 2.8f),
            Step("Search the Clockmaker's house", clockCenter, F_Page, 1.6f),
            Step("Old watchtower", towerClue.transform, F_Tower, 0.8f),
            Step("Clockmaker's safe", safeGO.transform, F_GateKey, 1.0f),
            Step("Lightkeeper's house", l4.door, F_L4Door, 2.8f),
            Step("Search the Lightkeeper's house", l4.inside, F_FuseClue, 1.6f),
            Step("Bakery", l4.bakeryCrate, F_Fuse, 1.0f),
            Step("Lightkeeper's fuse box", l4.fuseBox, F_Power, 1.0f),
            Step("The four lamps", l4.inside, F_GateOpen, 1.6f),
            Step("Great village entrance", endZone.transform, F_End, 3f),
        };

        // ── HUD catalogue gets the new items ─────────────────────────────
        var hud = Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include);
        if (hud != null)
        {
            hud.catalogue = hud.catalogue.Concat(new[] { items.iron, items.small, items.page, items.lantern, items.fuse })
                .Where(i => i != null).Distinct().ToArray();
            EditorUtility.SetDirty(hud);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var made = EnsureChapter2Scene(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log($"[VTE] Full game built. Level 2 code {Level2Builder.SecretCode}, Level 3 safe code {SafeCode}, Level 4 lamps DAWN-NOON-DUSK-MIDNIGHT.");
        EditorUtility.DisplayDialog("Full game built",
            "Levels 1 → 2 → 3 → 4 are connected and the scene is saved.\n\n" +
            $"Level 2 code: {Level2Builder.SecretCode}\nLevel 3 safe code: {SafeCode}\nLevel 4 lamp order: DAWN, NOON, DUSK, MIDNIGHT\n\n" +
            "After Level 4 a light rises over the great gate; walking through loads\n" +
            $"{Chapter2Path}" + (made ? " (created now)" : " (already existed, left as is)") + ".\n\n" +
            "Mouse = look around, WASD = move, Shift = run, Space = jump,\nE = use, Tab = inventory, G = hide guide marker.", "OK");
    }

    // ── camera ────────────────────────────────────────────────────────────
    static void SetupCamera(GameObject cam, Transform player)
    {
        foreach (var b in cam.GetComponents<Behaviour>())
            if (b.GetType().Name == "CinemachineBrain") { Undo.RecordObject(b, "cam"); b.enabled = false; }
        var vcam = Find("PlayerFollowCamera");
        if (vcam != null) { Undo.RecordObject(vcam, "cam"); vcam.SetActive(false); }
        var orbit = cam.GetComponent<VTEOrbitCamera>();
        if (orbit == null) orbit = Undo.AddComponent<VTEOrbitCamera>(cam);
        orbit.target = player;
        var ctrl = player.GetComponent<SmoothPlayerController>();
        if (ctrl != null)
        {
            Undo.RecordObject(ctrl, "controller");
            ctrl.cameraTransform = cam.transform;
            ctrl.acceleration = 14f;
            ctrl.deceleration = 18f;
            ctrl.rotationSmoothTime = 0.08f;
        }
    }

    // ── items ─────────────────────────────────────────────────────────────
    struct Items { public Item iron, small, page, lantern, fuse; }

    static Items CreateItems()
    {
        if (!AssetDatabase.IsValidFolder("Assets/VillageTimeEscape/Level3"))
            AssetDatabase.CreateFolder("Assets/VillageTimeEscape", "Level3");
        if (!AssetDatabase.IsValidFolder(ItemFolder))
            AssetDatabase.CreateFolder("Assets/VillageTimeEscape/Level3", "Items");
        var brass = AssetDatabase.LoadAssetAtPath<Item>("Assets/EscapePuzzleKitFree/Items/key_brass.asset");
        var note = AssetDatabase.LoadAssetAtPath<Item>("Assets/EscapePuzzleKitFree/Items/door_code.asset");
        return new Items
        {
            iron = MakeItem("iron_key", "Iron Key", "A heavy iron key. A little clock is engraved on its bow.", Item.Kind.Key, "", brass),
            small = MakeItem("small_key", "Small Key", "A tiny key, the kind that fits a padlock.", Item.Kind.Key, "", brass),
            page = MakeItem("torn_page", "Torn Page", "A page torn from the Clockmaker's diary.", Item.Kind.Document,
                "...and so I locked the gate key in my safe.\n\n" +
                $"The code begins:   {SafeCode[0]}  {SafeCode[1]}  _  _\n\n" +
                "The last two numbers I carved on the old\nwatchtower, north of the village, where\nno one ever looks.\n\n- The Clockmaker", note),
            lantern = MakeItem("lantern_key", "Lightkeeper's Key", "A key with a little lantern engraved on it.", Item.Kind.Key, "", brass),
            fuse = MakeItem("fuse", "Fuse", "A spare ceramic fuse. Something in the village needs it.", Item.Kind.Other, "", brass),
        };
    }

    static Item MakeItem(string id, string title, string desc, Item.Kind kind, string text, Item look)
    {
        var path = $"{ItemFolder}/{id}.asset";
        var it = AssetDatabase.LoadAssetAtPath<Item>(path);
        if (it == null) { it = ScriptableObject.CreateInstance<Item>(); AssetDatabase.CreateAsset(it, path); }
        var so = new SerializedObject(it);
        so.FindProperty("id").stringValue = id;
        so.ApplyModifiedPropertiesWithoutUndo();
        it.title = title; it.description = desc; it.kind = kind; it.text = text; it.keep = kind == Item.Kind.Document;
        if (look != null) { it.icon = look.icon; it.model = look.model; }
        EditorUtility.SetDirty(it);
        AssetDatabase.SaveAssets();
        return it;
    }

    // ── helpers ───────────────────────────────────────────────────────────
    static QuestGuide.Step Step(string label, Transform t, string flag, float h) =>
        new QuestGuide.Step { label = label, target = t, doneFlag = flag, height = h };

    static LevelBanner Banner(Transform parent, string name, string title, string sub)
    {
        var go = new GameObject(name); go.transform.SetParent(parent);
        var b = go.AddComponent<LevelBanner>(); b.title = title; b.subtitle = sub;
        return b;
    }

    static StoryBeat Beat(Transform parent, string name, StoryBeat.When when, string subtitle, string objective)
    {
        var go = new GameObject(name); go.transform.SetParent(parent);
        var b = go.AddComponent<StoryBeat>();
        b.when = when; b.once = true; b.subtitle = subtitle; b.objective = objective;
        return b;
    }

    static void Listen(UnityEvent e, UnityAction a) => UnityEventTools.AddVoidPersistentListener(e, a);

    static void ClearListeners(UnityEvent e, Type targetType)
    {
        for (var i = e.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            var t = e.GetPersistentTarget(i);
            if (t == null || targetType.IsInstanceOfType(t))
                UnityEventTools.RemovePersistentListener(e, i);
        }
    }

    static GameObject Prop(Transform parent, string prefab, string name, Vector3 pos, float yaw)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(KitPrefabs + prefab + ".prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        return go;
    }

    static GameObject Carving(Transform parent, string name, string text, string caption, Vector3 pos, Quaternion rot, string say, StoryBeat beat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.SetPositionAndRotation(pos, rot);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var tm = go.AddComponent<TextMesh>();
        tm.text = text; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.fontSize = 120; tm.characterSize = 0.03f; tm.fontStyle = FontStyle.Bold; tm.color = new Color(0.55f, 0.85f, 1f);
        if (font != null) { tm.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        var cap = new GameObject("Caption").AddComponent<TextMesh>();
        cap.transform.SetParent(go.transform, false);
        cap.transform.localPosition = new Vector3(0, -0.3f, 0);
        cap.text = caption; cap.anchor = TextAnchor.MiddleCenter; cap.fontSize = 80; cap.characterSize = 0.012f;
        cap.color = new Color(0.85f, 0.95f, 1f);
        if (font != null) { cap.font = font; cap.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(1.4f, 0.7f, 0.1f);
        var insp = go.AddComponent<Inspectable>();
        insp.label = "Carved numbers"; insp.focusIcon = Interactable.Icon.Examine; insp.text = say; insp.beat = beat;
        var glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(go.transform, false);
        glow.transform.localPosition = new Vector3(0, 0, -0.5f);
        glow.type = LightType.Point; glow.color = new Color(0.45f, 0.75f, 1f); glow.range = 4f;
        go.AddComponent<GlowPulse>().glow = glow;
        return go;
    }

    static void Lamp(Transform parent, string name, Vector3 pos, float range, float intensity)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(parent);
        l.transform.position = pos;
        l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.55f); l.range = range; l.intensity = intensity;
    }

    static Vector3 House(Transform house, float lx, float lz) =>
        house.position + Quaternion.Euler(0, house.eulerAngles.y, 0) * new Vector3(lx, 0f, lz);

    /// <summary>Drops a point onto the floor found below (between refY-1 and refY+1.2).</summary>
    static Vector3 AtFloor(Vector3 p, float refY)
    {
        var origin = new Vector3(p.x, refY + 1.2f, p.z);
        var hits = Physics.RaycastAll(origin, Vector3.down, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Where(h => h.collider.GetComponentInParent<CharacterController>() == null)
            .OrderBy(h => h.distance).ToArray();
        return new Vector3(p.x, hits.Length > 0 ? hits[0].point.y : refY, p.z);
    }

    static AudioClip Sound(string f) => AssetDatabase.LoadAssetAtPath<AudioClip>(KitSounds + f);

    static GameObject Find(string name) =>
        SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);

    static T FindComp<T>(string name) where T : Component
    {
        var go = Find(name);
        return go != null ? go.GetComponentInChildren<T>(true) : null;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
}
