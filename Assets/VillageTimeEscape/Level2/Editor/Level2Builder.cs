// ─────────────────────────────────────────────────────────────────────────────
//  Village Time Escape – Level 2 "The Steel Door"
//  Menu: Tools ▸ Village Time Escape ▸ Build Level 2 (Steel Door Keypad)
//
//  Flow:
//   1. (Level 1) Find the brass key, open the old wooden house (door_wood).
//   2. Inside, the secret code glows above the workbench and a keeper's note
//      on the table holds it too (readable again from the inventory, Tab).
//   3. Go back to the steel-door house, use the keypad, type the code.
//   4. The steel door unlocks; walk inside → "Level complete" end screen.
//
//  Also: wires the Escape Puzzle Kit to the third-person camera (Interactor +
//  Hud + pause bridge) and makes the static doors on two other houses open.
//
//  Safe to run again: everything it creates is named VTE_L2_* and rebuilt.
// ─────────────────────────────────────────────────────────────────────────────
using System.Linq;
using HeyHeyThere.EscapePuzzleKitFree;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillageTimeEscapeTools {
using Door = HeyHeyThere.EscapePuzzleKitFree.Door;

public static class Level2Builder
{
    public const string SecretCode   = "4729";
    const string DoorFlag            = "vte_steel_door_open";
    const string CodeKnownFlag       = "vte_steel_code_known";
    const string ItemFolder          = "Assets/VillageTimeEscape/Level2/Items";
    const string NotePath            = ItemFolder + "/keeper_note.asset";
    const string KitPrefabs          = "Assets/EscapePuzzleKitFree/Prefabs/";
    const string KitSounds           = "Assets/EscapePuzzleKitFree/Sounds/";

    [MenuItem("Tools/Village Time Escape/Build Level 2 (Steel Door Keypad)")]
    public static void Build() => Build(true);

    /// <summary>Builds level 2; returns false if the scene is missing pieces. Level3Builder calls it with dialog off.</summary>
    public static bool Build(bool dialog)
    {
        var scene = SceneManager.GetActiveScene();
        Cleanup();

        var player    = Find("Player");
        var cam       = Find("Main Camera");
        var steelDoor = FindComp<Door>("door_steel");
        var keypad    = FindComp<Keypad>("keypad_prison");
        var woodDoor  = FindComp<Door>("door_wood");
        var woodHouse = Find("WoodenHouse_1");
        var table     = Find("Blacksmith_Table_URP");

        string missing = "";
        if (player == null) missing += "Player\n";
        if (cam == null) missing += "Main Camera\n";
        if (steelDoor == null) missing += "door_steel (with Door)\n";
        if (keypad == null) missing += "keypad_prison (with Keypad)\n";
        if (woodHouse == null) missing += "WoodenHouse_1\n";
        if (missing != "")
        {
            EditorUtility.DisplayDialog("Level 2", "Could not find in the open scene:\n" + missing, "OK");
            return false;
        }

        var root = new GameObject("VTE_L2_Level2").transform;
        var note = CreateNoteItem();

        SetupInteraction(player.transform, cam);
        SetupHud(root, note);

        // ── Story beats ────────────────────────────────────────────────────
        var startBeat = Beat(root, "VTE_L2_Beat_Start", StoryBeat.When.OnStart,
            "", "Find the brass key and get into the old wooden house.");

        var codeFound = Beat(root, "VTE_L2_Beat_CodeFound", StoryBeat.When.Fired,
            $"{Spaced(SecretCode)}... That has to be the code for the steel door!",
            "Go back to the steel-door house and enter the code on its keypad.");
        codeFound.setsFlag = CodeKnownFlag;

        var unlocked = Beat(root, "VTE_L2_Beat_DoorUnlocked", StoryBeat.When.Fired,
            "*click* The steel door unlocks.", "Get inside the house.");

        // Entering the wooden house points the player at the clue.
        var woodBounds = Bounds(woodHouse);
        var enterBeat = Beat(root, "VTE_L2_Beat_EnterWoodHouse", StoryBeat.When.OnEnter,
            "Something is carved above the workbench... and there's a note on the table.",
            "Search the wooden house for the steel door's code.");
        enterBeat.transform.position = new Vector3(woodBounds.center.x, woodBounds.min.y + 1.5f, woodBounds.center.z);
        var enterBox = enterBeat.gameObject.AddComponent<BoxCollider>();
        enterBox.isTrigger = true;
        enterBox.size = new Vector3(woodBounds.size.x * 0.6f, 3f, woodBounds.size.z * 0.5f);

        // ── Clues inside the wooden house ─────────────────────────────────
        Vector3 tableTop = table != null
            ? new Vector3(Bounds(table).center.x, Bounds(table).max.y, Bounds(table).center.z)
            : new Vector3(woodBounds.center.x, woodBounds.min.y + 1.0f, woodBounds.center.z);
        var houseFacing = woodDoor != null ? (tableTop - woodDoor.transform.position) : Vector3.forward;
        houseFacing.y = 0f;
        var faceRot = Quaternion.LookRotation(houseFacing.sqrMagnitude > 0.01f ? houseFacing.normalized : Vector3.forward);

        BuildNotePickup(root, note, tableTop, faceRot, codeFound);
        BuildCodeCarving(root, tableTop, faceRot, codeFound);

        // ── Steel door + keypad ───────────────────────────────────────────
        SetupSteelDoor(steelDoor);
        SetupKeypad(keypad, steelDoor, unlocked);
        BuildExitZone(root, steelDoor);

        // ── Other houses: make their static door meshes open ───────────────
        int doors = 0;
        // (WoodenHouse_1 (2)'s door is Level 4's locked door: Level4Builder handles it.)
        // (WoodenHouse_2 (1)'s door is Level 3's locked door: Level3Builder handles it.)

        EditorSceneManager.MarkSceneDirty(scene);
        if (!dialog)
            return true;
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root.gameObject;

        Debug.Log($"[VTE] Level 2 built. Secret code: {SecretCode}. Extra working doors: {doors}.");
        EditorUtility.DisplayDialog("Level 2 built",
            $"Level 2 \"The Steel Door\" is set up and the scene is saved.\n\n" +
            $"Secret code: {SecretCode}\n" +
            "• Code glows above the workbench in the wooden house\n" +
            "• Keeper's note on the table (Tab to re-read)\n" +
            "• Keypad beside the steel door → door unlocks\n" +
            "• Walk inside → Level complete\n\n" +
            $"Neighbour doors made openable: {doors}", "OK");
        return true;
    }

    // ─────────────────────────────────────────────────────────────────────
    static void SetupInteraction(Transform player, GameObject cam)
    {
        // One Interactor only, on a ray object under the player that the bridge keeps at the
        // player's chest, looking where the camera looks. Remove the others (feet / camera).
        foreach (var extra in player.GetComponents<Interactor>())
            Undo.DestroyObjectImmediate(extra);
        foreach (var extra in cam.GetComponents<ThirdPersonInteractBridge>())
            Undo.DestroyObjectImmediate(extra);
        foreach (var extra in cam.GetComponents<Interactor>())
            Undo.DestroyObjectImmediate(extra);

        var rayT = player.Find("VTE_InteractRay");
        if (rayT == null)
        {
            var go = new GameObject("VTE_InteractRay");
            Undo.RegisterCreatedObjectUndo(go, "Interact ray");
            go.transform.SetParent(player, false);
            go.transform.localPosition = Vector3.up * 1.35f;
            rayT = go.transform;
        }
        var interactor = rayT.GetComponent<Interactor>(); if (interactor == null) interactor = Undo.AddComponent<Interactor>(rayT.gameObject);
        interactor.readKeys = true;
        interactor.body = player;
        interactor.reach = 2.6f;

        var bridge = rayT.GetComponent<ThirdPersonInteractBridge>(); if (bridge == null) bridge = Undo.AddComponent<ThirdPersonInteractBridge>(rayT.gameObject);
        bridge.player = player;
        bridge.viewCamera = cam.transform;
    }

    static void SetupHud(Transform root, Item note)
    {
        var existing = Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include);
        Hud hud;
        if (existing != null)
            hud = existing;
        else
        {
            var go = new GameObject("VTE_L2_GameUI");
            go.AddComponent<ExamineView>();
            hud = go.AddComponent<Hud>();
        }
        var items = AssetDatabase.FindAssets("t:Item")
            .Select(g => AssetDatabase.LoadAssetAtPath<Item>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(i => i != null).ToList();
        if (!items.Contains(note)) items.Add(note);
        hud.catalogue = items.ToArray();
        hud.openSound = Load<AudioClip>("inventory_open.wav");
        hud.closeSound = Load<AudioClip>("inventory_close.wav");
        EditorUtility.SetDirty(hud);
    }

    static Item CreateNoteItem()
    {
        if (!AssetDatabase.IsValidFolder("Assets/VillageTimeEscape/Level2"))
            AssetDatabase.CreateFolder("Assets/VillageTimeEscape", "Level2");
        if (!AssetDatabase.IsValidFolder(ItemFolder))
            AssetDatabase.CreateFolder("Assets/VillageTimeEscape/Level2", "Items");

        var note = AssetDatabase.LoadAssetAtPath<Item>(NotePath);
        if (note == null)
        {
            note = ScriptableObject.CreateInstance<Item>();
            AssetDatabase.CreateAsset(note, NotePath);
        }
        var so = new SerializedObject(note);
        so.FindProperty("id").stringValue = "keeper_note";
        so.ApplyModifiedPropertiesWithoutUndo();

        var template = AssetDatabase.LoadAssetAtPath<Item>("Assets/EscapePuzzleKitFree/Items/door_code.asset");
        note.title = "Keeper's Note";
        note.description = "A crumpled note left on the workbench.";
        note.kind = Item.Kind.Document;
        note.keep = true;
        note.text =
            "If you are reading this, I am gone.\n\n" +
            "My house - the one with the steel door -\n" +
            "opens only to those who know the number:\n\n" +
            $"      {Spaced(SecretCode)}\n\n" +
            "Type it on the keypad beside the door.\n" +
            "- The Old Keeper";
        if (template != null)
        {
            note.icon = template.icon;
            note.model = template.model;
        }
        EditorUtility.SetDirty(note);
        AssetDatabase.SaveAssets();
        return note;
    }

    static void BuildNotePickup(Transform root, Item note, Vector3 tableTop, Quaternion faceRot, StoryBeat beat)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitPrefabs + "note.prefab");
        GameObject go;
        if (prefab != null)
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(root);
            go.transform.localScale = new Vector3(0.21f, 0.005f, 0.3f);
        }
        go.name = "VTE_L2_KeeperNote";
        go.transform.SetPositionAndRotation(tableTop + Vector3.up * 0.01f - faceRot * Vector3.forward * 0.15f, faceRot);
        go.transform.localScale = Vector3.one * 1.6f;

        // The kit's note prop is an Inspectable (it would say its own text); make it a Pickup instead.
        if (PrefabUtility.IsPartOfPrefabInstance(go))
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (var insp in go.GetComponentsInChildren<Inspectable>(true))
            Object.DestroyImmediate(insp);
        var pickup = go.GetComponentInChildren<Pickup>(); if (pickup == null) pickup = go.AddComponent<Pickup>();
        pickup.item = note;
        pickup.examine = true;
        pickup.label = "Keeper's note";
        pickup.beat = beat;
        pickup.takeSound = Load<AudioClip>("item_pickup.wav");
        if (go.GetComponentInChildren<Collider>() == null)
            go.AddComponent<BoxCollider>();

        // A small light so the note is visible in the dark house.
        var lamp = new GameObject("VTE_L2_NoteLight").AddComponent<Light>();
        lamp.transform.SetParent(root);
        lamp.transform.position = tableTop + Vector3.up * 0.8f;
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.85f, 0.6f);
        lamp.range = 3f;
        lamp.intensity = 2f;
    }

    static void BuildCodeCarving(Transform root, Vector3 tableTop, Quaternion faceRot, StoryBeat beat)
    {
        var go = new GameObject("VTE_L2_CodeCarving");
        go.transform.SetParent(root);
        // Above the workbench, a little behind it, facing whoever comes through the door.
        go.transform.SetPositionAndRotation(tableTop + Vector3.up * 0.95f + faceRot * Vector3.forward * 0.35f, faceRot);

        var text = go.AddComponent<TextMesh>();
        text.text = Spaced(SecretCode);
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 120;
        text.characterSize = 0.035f;
        text.fontStyle = FontStyle.Bold;
        text.color = new Color(1f, 0.62f, 0.15f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            text.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // Small caption under the number.
        var cap = new GameObject("Caption").AddComponent<TextMesh>();
        cap.transform.SetParent(go.transform, false);
        cap.transform.localPosition = new Vector3(0f, -0.32f, 0f);
        cap.text = "~ the steel door remembers ~";
        cap.anchor = TextAnchor.MiddleCenter;
        cap.fontSize = 80;
        cap.characterSize = 0.012f;
        cap.color = new Color(0.95f, 0.85f, 0.65f);
        if (font != null)
        {
            cap.font = font;
            cap.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(1.4f, 0.6f, 0.05f);
        var insp = go.AddComponent<Inspectable>();
        insp.label = "Carved numbers";
        insp.focusIcon = Interactable.Icon.Examine;
        insp.text = $"Numbers carved into the wood: {Spaced(SecretCode)}.";
        insp.beat = beat;

        var glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(go.transform, false);
        glow.transform.localPosition = new Vector3(0f, 0f, -0.4f);
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.55f, 0.15f);
        glow.range = 3.5f;
        var pulse = go.AddComponent<GlowPulse>();
        pulse.glow = glow;
    }

    static void SetupSteelDoor(Door door)
    {
        Undo.RecordObject(door, "Level 2 steel door");
        door.lockState = Door.Lock.Locked;
        door.key = null;
        door.unlockSide = Door.Side.Neither;
        door.unlockFlag = DoorFlag;
        door.label = "Steel door";
        door.lockedText = "Locked tight. The keypad beside it wants a 4-digit code.";
        door.lockedObjective = "Find the 4-digit code for the steel door's keypad.";
        door.endsGame = false;
        door.leadsTo = "";
        door.unlockSound = Load<AudioClip>("unlock.wav");
        door.lockedSound = Load<AudioClip>("door_locked.wav");
        if (door.openSound == null) door.openSound = Load<AudioClip>("steel_door_open.wav");
        if (door.closeSound == null) door.closeSound = Load<AudioClip>("steel_door_close.wav");
        PrefabUtility.RecordPrefabInstancePropertyModifications(door);
    }

    static void SetupKeypad(Keypad keypad, Door door, StoryBeat unlockedBeat)
    {
        Undo.RecordObject(keypad, "Level 2 keypad");
        keypad.code = SecretCode;
        keypad.flag = DoorFlag;
        keypad.usePad = true;
        keypad.label = "Door keypad";
        keypad.wrongText = "Wrong code. The keypad buzzes angrily.";

        // Clear any old listeners we added, then wire: keypad solved → door unlocks + story beat.
        for (int i = keypad.onSwitchedOn.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            var target = keypad.onSwitchedOn.GetPersistentTarget(i);
            if (target == null || target == door || target is StoryBeat)
                UnityEventTools.RemovePersistentListener(keypad.onSwitchedOn, i);
        }
        UnityEventTools.AddVoidPersistentListener(keypad.onSwitchedOn, door.Unlock);
        UnityEventTools.AddVoidPersistentListener(keypad.onSwitchedOn, unlockedBeat.Fire);
        PrefabUtility.RecordPrefabInstancePropertyModifications(keypad);

        // In third person the aim easily lands on a single tiny button, and E then presses that
        // digit (4 presses = "Wrong code"). Turn the button colliders off so E always hits the
        // keypad's body and opens the on-screen code pad instead.
        foreach (var c in keypad.GetComponentsInChildren<Collider>(true))
        {
            if (!c.name.Contains("_key_") && !c.name.Contains("_lamp")) continue;
            Undo.RecordObject(c, "Level 2 keypad buttons");
            c.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }

        // The model is tiny and high: make it bigger and put it at hand height so the
        // third-person aim can find it.
        var t = keypad.transform;
        Undo.RecordObject(t, "Level 2 keypad");
        var before = Bounds(keypad.gameObject).center;
        t.localScale = Vector3.one * 2.5f;
        var after = Bounds(keypad.gameObject).center;
        var shift = before - after;                       // keep it where it was in XZ
        var groundY = door.transform.position.y;
        shift.y = (groundY + 1.45f) - after.y;            // centre at ~1.45 m above the door's floor
        t.position += shift;
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    }

    static void BuildExitZone(Transform root, Door door)
    {
        var go = new GameObject("VTE_L2_ExitZone");
        go.transform.SetParent(root);
        var fwd = door.transform.forward; fwd.y = 0f; fwd.Normalize();
        var house = Find("WoodenHouse_2");
        // Inside is the side of the door that the house is on.
        var inward = house != null && Vector3.Dot(Bounds(house).center - door.transform.position, fwd) > 0f ? fwd : -fwd;
        go.transform.position = door.transform.position + inward * 1.4f + Vector3.up * 1.2f;
        go.transform.rotation = Quaternion.LookRotation(inward);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.4f, 2.6f, 1.4f);
        var exit = go.AddComponent<LevelExitZone>();
        exit.needsFlag = DoorFlag;
        exit.message = "You made it into the Keeper's house. Level 2 complete!";
    }

    static bool MakeOpenable(string houseName, string doorName, string label)
    {
        var house = Find(houseName);
        if (house == null) return false;
        var leaf = house.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == doorName);
        if (leaf == null) return false;
        var door = leaf.GetComponent<Door>(); if (door == null) door = Undo.AddComponent<Door>(leaf.gameObject);
        door.lockState = Door.Lock.Open;
        door.label = label;
        door.focusIcon = Interactable.Icon.Door;
        door.motion.mode = HeyHeyThere.EscapePuzzleKitFree.Motion.Mode.Turn;
        door.motion.part = leaf;
        door.motion.axis = Vector3.up;
        door.motion.angle = 100f;
        door.motion.seconds = 0.9f;
        door.openSound = Load<AudioClip>("door_open_01.wav");
        door.closeSound = Load<AudioClip>("door_close_01.wav");
        if (leaf.GetComponent<Collider>() == null)
            leaf.gameObject.AddComponent<BoxCollider>();
        EditorUtility.SetDirty(door);
        return true;
    }

    // ── helpers ──────────────────────────────────────────────────────────
    static StoryBeat Beat(Transform root, string name, StoryBeat.When when, string subtitle, string objective)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root);
        var b = go.AddComponent<StoryBeat>();
        b.when = when;
        b.once = true;
        b.subtitle = subtitle;
        b.objective = objective;
        return b;
    }

    static void Cleanup()
    {
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name.StartsWith("VTE_L2_"))
                Undo.DestroyObjectImmediate(go);
    }

    static string Spaced(string s) => string.Join(" ", s.ToCharArray());

    static T Load<T>(string file) where T : Object => AssetDatabase.LoadAssetAtPath<T>(KitSounds + file);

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

