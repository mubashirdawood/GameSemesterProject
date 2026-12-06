using HeyHeyThere.EscapePuzzleKitFree;
using UnityEditor;
using UnityEngine;

// Play-mode shortcuts for testing the levels quickly (menu "VTE Test" in the editor).
public static class VTETestMenu
{
    [MenuItem("VTE Test/Use Steel Door Keypad", true)]
    [MenuItem("VTE Test/Teleport To Wooden House Clue", true)]
    [MenuItem("VTE Test/Teleport To Steel Door", true)]
    [MenuItem("VTE Test/Give Brass Key", true)]
    [MenuItem("VTE Test/L3 Teleport Keeper Chest", true)]
    [MenuItem("VTE Test/L3 Teleport Clockmaker Door", true)]
    [MenuItem("VTE Test/L3 Teleport Clockmaker Inside", true)]
    [MenuItem("VTE Test/L3 Teleport Watchtower", true)]
    [MenuItem("VTE Test/L3 Teleport Gate", true)]
    [MenuItem("VTE Test/L3 Give All Level 3 Keys", true)]
    static bool Playing() => Application.isPlaying;

    [MenuItem("VTE Test/Use Steel Door Keypad")]
    static void UseKeypad()
    {
        var pad = GameObject.Find("keypad_prison")?.GetComponentInParent<Keypad>();
        if (pad == null || Interactor.Current == null) return;
        Collider hitPart = null;
        foreach (var c in pad.GetComponentsInChildren<Collider>())
            if (c.enabled) { hitPart = c; break; }
        pad.Interact(Interactor.Current, hitPart);
    }

    [MenuItem("VTE Test/Give Brass Key")]
    static void GiveKey() => Run.Add("key_brass");

    [MenuItem("VTE Test/Teleport To Wooden House Clue")]
    static void ToClue() => ToFront("VTE_L2_CodeCarving", 2.2f);

    [MenuItem("VTE Test/Teleport To Steel Door")]
    static void ToDoor()
    {
        var door = GameObject.Find("door_steel");
        if (door == null) return;
        var house = GameObject.Find("WoodenHouse_2");
        var fwd = door.transform.forward; fwd.y = 0f; fwd.Normalize();
        var outside = house != null && Vector3.Dot(house.transform.position - door.transform.position, fwd) > 0f ? -fwd : fwd;
        Teleport(door.transform.position + outside * 1.6f, -outside);
    }

    [MenuItem("VTE Test/L3 Teleport Keeper Chest")]
    static void ToKeeperChest() => ToFront("VTE_L3_KeeperChest", 1.8f);

    [MenuItem("VTE Test/L3 Teleport Clockmaker Door")]
    static void ToClockDoor()
    {
        var door = GameObject.Find("VTE_L3_ClockmakerDoor");
        var inside = GameObject.Find("VTE_L3_ClockmakerInside");
        if (door == null || inside == null) return;
        var outward = door.transform.position - inside.transform.position; outward.y = 0; outward.Normalize();
        Teleport(door.transform.position + outward * 1.8f, -outward);
    }

    [MenuItem("VTE Test/L3 Teleport Clockmaker Inside")]
    static void ToClockInside()
    {
        var inside = GameObject.Find("VTE_L3_ClockmakerInside");
        var door = GameObject.Find("VTE_L3_ClockmakerDoor");
        if (inside == null || door == null) return;
        var dir = inside.transform.position - door.transform.position; dir.y = 0; dir.Normalize();
        Teleport(inside.transform.position - dir * 1.0f, dir);
    }

    [MenuItem("VTE Test/L3 Teleport Watchtower")]
    static void ToTower() => ToFront("VTE_L3_TowerCarving", 3f);

    [MenuItem("VTE Test/L3 Teleport Gate")]
    static void ToGate()
    {
        var g = GameObject.Find("VTE_L3_EscapeZone");
        if (g == null) return;
        // Stand on the village side (south of the gate), facing it.
        var f = g.transform.forward; f.y = 0; f.Normalize();
        if (f.z < 0) f = -f;
        Teleport(g.transform.position - f * 4f, f);
    }

    [MenuItem("VTE Test/L3 Run Through Puzzle (log)", true)]
    static bool Playing2() => Application.isPlaying;

    // Uses every Level 3 piece in order through the kit's own Interact, logging what happens.
    [MenuItem("VTE Test/L3 Run Through Puzzle (log)")]
    static void RunThrough()
    {
        var who = Interactor.Current;
        var log = new System.Text.StringBuilder();
        void Use(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) { log.AppendLine($"MISSING {name}"); return; }
            var i = go.GetComponentInChildren<Interactable>();
            foreach (var c in go.GetComponentsInChildren<Interactable>())
                if (c.CanFocus) { i = c; break; }
            log.AppendLine($"use {name} -> {(i != null ? i.GetType().Name + " '" + i.label + "' canFocus=" + i.CanFocus : "no interactable")}");
            if (i != null) i.Interact(who);
        }
        void State(string step) => log.AppendLine($"  [{step}] items: iron={Run.Has("iron_key")} small={Run.Has("small_key")} page={Run.Has("torn_page")} gate={Run.Has("gate_key")} | flags: {string.Join(",", Run.Flags)}");

        Run.SetFlag("vte_l2_done");
        Use("VTE_L3_KeeperChest"); State("keeper chest");
        Use("VTE_L3_ClockmakerDoor"); Use("VTE_L3_ClockmakerDoor"); State("clock door");
        foreach (var s in GameObject.Find("VTE_L3_Drawers").GetComponentsInChildren<Stash>()) { s.Interact(who); log.AppendLine($"  drawer item={(s.item ? s.item.Id : "-")}"); }
        State("drawers");
        Use("VTE_L3_LockedChest"); State("chest before padlock");
        Use("VTE_L3_Padlock"); State("padlock");
        Use("VTE_L3_LockedChest"); State("chest after padlock");
        Use("VTE_L3_TowerCarving"); State("tower");
        var safe = GameObject.Find("VTE_L3_Safe").GetComponentInChildren<Keypad>();
        log.AppendLine($"  safe wrong code ok={safe.Enter("1111")}"); log.AppendLine($"  safe right code ok={safe.Enter("8153")}");
        Use("VTE_L3_Safe"); State("safe");
        Use("VTE_L3_GateLock"); State("gate");
        log.AppendLine($"  gate lock active={GameObject.Find("VTE_L3_GateLock") != null}");
        System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Logs", "l3_test.txt"), log.ToString());
        Debug.Log("[VTE Test]\n" + log);
    }

    [MenuItem("VTE Test/L4 Run Through Puzzle (log)", true)]
    [MenuItem("VTE Test/L4 Teleport Lightkeeper Inside", true)]
    static bool Playing3() => Application.isPlaying;

    [MenuItem("VTE Test/L4 Teleport Lightkeeper Inside")]
    static void ToL4()
    {
        var inside = GameObject.Find("VTE_L4_Inside");
        var door = GameObject.Find("VTE_L4_LightkeeperDoor");
        if (inside == null || door == null) return;
        var dir = inside.transform.position - door.transform.position; dir.y = 0; dir.Normalize();
        Teleport(door.transform.position + dir * 1.6f, dir);
    }

    [MenuItem("VTE Test/L4 Run Through Puzzle (log)")]
    static void RunL4()
    {
        var who = Interactor.Current;
        var log = new System.Text.StringBuilder();
        void Use(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) { log.AppendLine($"MISSING {name}"); return; }
            Interactable i = null;
            foreach (var c in go.GetComponentsInChildren<Interactable>())
                if (c.CanFocus) { i = c; break; }
            log.AppendLine($"use {name} -> {(i != null ? i.GetType().Name + " '" + i.label + "' verb=" + i.Verb : "nothing usable")}");
            if (i != null) i.Interact(who);
        }
        void State(string s) => log.AppendLine($"  [{s}] fuse={Run.Has("fuse")} key={Run.Has("lantern_key")} | flags: {string.Join(",", Run.Flags)}");

        Run.Add("lantern_key"); Run.SetFlag("vte_gate_key");
        Use("VTE_L4_LightkeeperDoor"); Use("VTE_L4_LightkeeperDoor"); State("door");
        Use("VTE_L4_Lamp_DAWN"); State("lamp without power");
        Use("VTE_L4_FuseBox"); State("fuse box empty");
        Use("VTE_L4_BakeryCrate"); State("bakery crate");
        Use("VTE_L4_FuseBox"); State("fuse box fitted");
        Use("VTE_L4_Lamp_DUSK"); State("wrong first lamp (DUSK)");
        System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Logs", "l4_test.txt"), log.ToString());
        // The wrong lamp resets after 0.6 s; light the right order a moment later.
        var t0 = EditorApplication.timeSinceStartup;
        void Later()
        {
            if (EditorApplication.timeSinceStartup - t0 < 1.2) { EditorApplication.delayCall += Later; return; }
            foreach (var id in new[] { "DAWN", "NOON", "DUSK", "MIDNIGHT" }) Use("VTE_L4_Lamp_" + id);
            State("after correct order");
            log.AppendLine($"  gate lock active={GameObject.Find("VTE_L3_GateLock") != null} beacon beam={GameObject.Find("Beam") != null}");
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Logs", "l4_test.txt"), log.ToString());
            Debug.Log("[VTE Test L4]\n" + log);
        }
        EditorApplication.delayCall += Later;
    }

    [MenuItem("VTE Test/Open Scene: Village (Chapter 1)")]
    static void OpenVillage() => OpenScene("Assets/VillageTimeEscape/Scenes/SampleScene.unity");

    [MenuItem("VTE Test/Open Scene: Frozen Pass (Chapter 2)")]
    static void OpenChapter2() => OpenScene("Assets/VillageTimeEscape/Scenes/Chapter2_FrozenPass.unity");

    static void OpenScene(string path)
    {
        if (Application.isPlaying) return;
        if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
    }

    [MenuItem("VTE Test/L3 Give All Level 3 Keys")]
    static void GiveL3()
    {
        foreach (var id in new[] { "iron_key", "small_key", "gate_key" }) Run.Add(id);
    }

    // In front of an object facing it (its readable side is -forward for text, so step back along -forward).
    static void ToFront(string name, float dist)
    {
        var t = GameObject.Find(name);
        if (t == null) return;
        var f = t.transform.forward; f.y = 0; f.Normalize();
        Teleport(t.transform.position - f * dist, f);
    }

    static void Teleport(Vector3 pos, Vector3 face)
    {
        var player = GameObject.Find("Player");
        if (player == null) return;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        if (Physics.Raycast(new Vector3(pos.x, pos.y + 2.5f, pos.z), Vector3.down, out var hit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            pos.y = hit.point.y + 0.05f;
        player.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(face));
        if (cc != null) cc.enabled = true;
        if (Camera.main != null)
            Camera.main.SendMessage("SnapBehind", 12f, SendMessageOptions.DontRequireReceiver);
    }
}
