using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Torchlight;
[InitializeOnLoad]
public static class RelayChecks
{
    static RelayChecks()
    {
        if (SessionState.GetBool("RelayChecks", false)) EditorApplication.update += Check;
    }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.Exception("Batch only");
        EditorSceneManager.OpenScene("Assets/Relay.unity");
        PlayerPrefs.DeleteKey("relay.test");
        SessionState.SetBool("RelayChecks", true);
        EditorApplication.update += Check;
        EditorApplication.EnterPlaymode();
    }
    static void Require(bool result, string test) { if (!result) throw new System.Exception(test); }
    static void CheckTerrain(GameManager g)
    {
        var board = g.board;
        int half = g.night.size / 2;
        var seen = new System.Collections.Generic.HashSet<Vector2Int>();
        var pending = new System.Collections.Generic.Queue<Vector2Int>();
        var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        pending.Enqueue(Vector2Int.zero);
        seen.Add(Vector2Int.zero);
        while (pending.Count > 0)
        {
            var cell = pending.Dequeue();
            foreach (var direction in directions)
            {
                var next = cell + direction;
                if (board.Open(next) && seen.Add(next)) pending.Enqueue(next);
            }
        }
        for (int y = -half; y < g.night.size - half; y++)
            for (int x = -half; x < g.night.size - half; x++)
            {
                var cell = new Vector2Int(x, y);
                if (board.Open(cell)) Require(seen.Contains(cell), $"isolated {cell} on night {g.number}");
            }

        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 p = Vector2.right * (side * (half - 1));
            for (int j = 0; j < 500 && p.magnitude > .1f; j++)
            {
                p = Vector2.MoveTowards(p, board.Step(p, Vector2.zero), .13f);
                Require(board.Open(p), "route crossed blocked terrain");
            }
            Require(p.magnitude < .1f, "routing");
        }
    }

    static void CheckAnimations(GameManager g)
    {
        g.Begin();
        bool Playing(UnitController unit, string name, int row)
        {
            var sprite = unit.GetComponent<SpriteRenderer>().sprite;
            return System.Array.IndexOf(CharacterArt.Get(name)[row], sprite) >= 0;
        }
        var pawn = (PawnGatherer)g.allies[0];
        pawn.Tick(.02f);
        Require(Playing(pawn, "pawn", 1), "walk");
        pawn.transform.position = pawn.tree.transform.position;
        pawn.Tick(.02f);
        Require(Playing(pawn, "pawn", 2), "axe");
        for (int i = 0; i < 31; i++) pawn.Tick(.1f);
        Require(Playing(pawn, "pawn", 5) && pawn.load.enabled, "carry");
        pawn.transform.position = Vector3.zero;
        pawn.Tick(.02f);
        Require(!pawn.load.enabled && Playing(pawn, "pawn", 0), "unload");
        var knight = (CombatUnit)g.allies[6];
        var archer = (CombatUnit)g.allies[5];
        knight.transform.position = Vector3.zero;
        archer.transform.position = Vector3.left;
        foreach (string role in new[] { "goblin", "scout", "sapper" })
        {
            var e = g.enemies.Take();
            e.type = role == "goblin" ? 0 : role == "scout" ? 1 : 2;
            e.Init(g, role, Vector2.right * 3, 100);
            Require(Playing(e, role, 0), "initial idle");
            e.Tick(.01f);
            Require(Playing(e, role, 1), "enemy movement");
            e.transform.position = Vector2.right * .5f;
            e.Tick(.01f);
            Require(!Playing(e, role, 1) && !Playing(e, role, 0), "enemy attack");
            if (role == "goblin")
            {
                knight.Tick(.01f); archer.Tick(.01f);
                Require(Playing(knight, "knight", 2) && Playing(archer, "archer", 4) && e.hp == 100, "windup");
                knight.Tick(.23f); archer.Tick(.35f);
                Require(e.hp == 78, "sword contact");
            }
            if (role == "sapper")
            {
                e.Tick(.45f);
                Require(e.GetComponent<SpriteRenderer>().sprite == CharacterArt.Get("sapper")[2][6], "final sapper pose");
                e.Tick(.06f);
                Require(!e.gameObject.activeSelf, "detonation");
            }
            else e.Hurt(200);
        }
        pawn.Hurt(100);
        bool death = false, blast = false;
        foreach (var effect in Object.FindObjectsByType<Effect>())
        {
            death |= effect.sequence == CharacterArt.Get("death");
            blast |= effect.sequence == CharacterArt.Get("blast");
            if (effect.sequence != null)
            {
                var r = effect.GetComponent<SpriteRenderer>(); var first = r.sprite;
                effect.Tick(g, .15f);
                Require(r.sprite != first, "effect progression");
                effect.Tick(g, 1);
                Require(!effect.gameObject.activeSelf, "effect recycling");
            }
        }
        Require(death && blast, "death and explosion");
        Debug.Log("ANIMATION CHECKS PASSED");
    }
    static void Click(string name)
    {
        var button = System.Array.Find(Object.FindObjectsByType<UnityEngine.UI.Button>(), b => b.name == name);
        Require(button && button.interactable, name);
        button.onClick.Invoke();
    }
    static void CheckActions(GameManager g)
    {
        g.number = 1; g.Preview(); g.Begin();
        g.fuel = 50;
        int stock = g.wood;
        g.Tap(Vector2.zero);
        Require(g.fuel > 50 && g.wood == stock - g.data.refuel, "campfire tap");
        Click("Backpack");
        float time = g.remaining;
        g.Tick(1);
        Require(g.hud.MenuOpen && g.remaining == time, "bag pauses simulation");
        Click("Help"); Click("Back"); Click("Settings"); Click("Alerts"); Click("Alerts"); Click("Back");
        Click("+50 wood");
        Require(g.usedWood && !g.hud.MenuOpen, "caravan");
        Click("Backpack"); Click("Reveal map • 8s"); Require(g.flare == 8, "flare");
        var archer = (CombatUnit)g.allies[5];
        g.Tap(archer.P);
        g.Tap(Vector2.left * 2);
        Require(!g.Selected && archer.post == Vector2.left * 2, "archer command");
        for (int j = 0; j < 24; j++) archer.Tick(.1f);
        Require(Vector2.Distance(archer.P, archer.post) < .06f, "archer reached post");
        g.Tap(archer.P); g.Tap(Vector2.right * 10);
        Require(g.Selected == archer && archer.post == Vector2.left * 2, "dark post rejected during flare");
        g.Tap(archer.P);
        // The inner two units of the map are kept free of trees.
        g.Tap(Vector2.up * 1.7f);
        int before = g.wood;
        Click("Beacon");
        Require(g.wood == before - g.data.beacon, "ground build");
        Click("Build"); Click("Beacon");
        var ghost = GameObject.Find("Place beacon").GetComponent<SpriteRenderer>();
        var radius = GameObject.Find("Beacon coverage").GetComponent<SpriteRenderer>();
        int stockBefore = g.wood;
        g.hud.PreviewBeacon(Vector2.zero, false);
        Require(ghost.enabled && !g.CanPlaceBeacon(Vector2.zero) && radius.color.r > radius.color.g, "blocked preview");
        g.Tap(Vector2.zero);
        Require(g.wood == stockBefore && g.mode == 1, "blocked spot does not charge");
        g.hud.CancelPlacement();
        Require(!ghost.enabled && !radius.enabled && g.mode == 0, "cancel placement");
        Click("Build"); Click("Beacon");
        var point = Vector2.down * 1.5f;
        g.hud.PreviewBeacon(point, false);
        Require((Vector2)ghost.transform.position == point && radius.color.g > radius.color.r &&
            Mathf.Approximately(radius.transform.localScale.x, 2 * g.BeaconRadius), "valid cursor");
        g.Tap(point);
        Require(!ghost.enabled && !radius.enabled && g.mode == 0 && g.wood == stockBefore - g.data.beacon, "placed once");
        Require(g.Active(g.lights.items) == 2, "toolbar build");
        var beacon = g.lights.items[0];
        beacon.transform.position = Vector2.right * 9;
        g.Tap(archer.P); g.Tap(Vector2.right * 9);
        for (int j = 0; j < 65; j++) archer.Tick(.1f);
        Require(archer.P.x > 8.9f, "beacon posting outside camp");
        beacon.hp = 0; archer.Tick(.1f);
        Require(g.fire.Contains(archer.post), "archer fallback");
        g.Preview();
        Debug.Log("ACTION CHECKS PASSED");
    }
    static void CheckGuidance(GameManager g)
    {
        g.number = 1; g.Preview(); g.StartGuide();
        float time = g.remaining;
        g.Tick(1);
        Require(g.remaining == time && g.Guide.Paused, "guide pauses the clock");
        g.Guide.Next();
        var tree = g.Guide.Tree.transform.position;
        Require(g.hud.WorldArea(Camera.main.WorldToScreenPoint(tree)), "tree accepts pointer");
        g.Tap(tree);
        Require(!g.Guide.Paused, "tree assignment");
        for (int i = 0; i < 150 && !g.Guide.Paused; i++) g.Tick(.1f);
        Require(g.Guide.Current == FirstNight.Step.Refuel, "wait for delivery");
        int wood = g.wood;
        g.hud.SendMessage("LateUpdate");
        Click("Refuel");
        Require(g.Guide.Current == FirstNight.Step.Archer && g.wood == wood - g.data.refuel, "guided fuel");
        g.hud.SendMessage("LateUpdate");
        Click("Recruit"); Click("Archer");
        Require(g.Guide.Current == FirstNight.Step.Fight, "guided defender");
        for (int i = 0; i < 330 && g.Guide.Active; i++) g.Tick(.1f);
        Require(!g.Guide.Active, "guide ends");
        g.Preview(); g.StartGuide(); g.Guide.Skip();
        var knight = (CombatUnit)g.allies[6];
        g.Tap(knight.P);
        Require(g.Selected == knight, "knight selected");
        g.Tap(Vector2.right * 2);
        Require(!g.Selected && knight.post == Vector2.right * 2, "individual post");
        var near = g.enemies.Take(); near.Init(g, "goblin", Vector2.left * 2, 30);
        var far = g.enemies.Take(); far.Init(g, "goblin", Vector2.left * 3, 30);
        g.Tap(far.P);
        Require(g.NearestEnemy(Vector2.zero, 4) == far && g.NearestEnemy(Vector2.zero, 2.5f) == near, "priority within range");
        far.Hurt(35);
        var recycled = g.enemies.Take(); recycled.Init(g, "scout", Vector2.left * 3, 35);
        Require(recycled == far && !g.Priority, "pooled enemy loses priority");
        g.Tap(knight.P); knight.Hurt(500);
        Require(!g.Selected, "dead knight deselected");
        g.Preview();
        Debug.Log("GUIDANCE CHECKS PASSED");
    }
    static void Check()
    {
        if (!EditorApplication.isPlaying || Time.frameCount < 4) return;
        SessionState.SetBool("RelayChecks", false); EditorApplication.update -= Check;
        try
        {
            var g = Object.FindAnyObjectByType<GameManager>();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-relayPreview") >= 0)
            {
                g.Begin();
                var camera = Camera.main;
                var rt = new RenderTexture(540, 960, 24);
                camera.targetTexture = rt;
                foreach (var c in Object.FindObjectsByType<Canvas>())
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = camera;
                    c.planeDistance = 1;
                }
                Canvas.ForceUpdateCanvases();
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-relayMotion") >= 0)
                {
                    System.IO.Directory.CreateDirectory("Logs/Motion");
                    var shot = new Texture2D(540, 960, TextureFormat.RGB24, false);
                    for (int f = 0; f < 144; f++)
                    {
                        if (f == 22 || f == 46 || f == 72)
                        {
                            var e = g.enemies.Take();
                            e.type = f == 22 ? 0 : f == 46 ? 1 : 2;
                            e.Init(g, e.type == 0 ? "goblin" : e.type == 1 ? "scout" : "sapper", new Vector2(e.type == 1 ? -3 : 3, e.type == 2 ? -.5f : 1), e.type == 2 ? 130 : 48);
                        }
                        for (int j = 0; j < 4; j++) g.Tick(1f / 72);
                        g.hud.SendMessage("LateUpdate");
                        Canvas.ForceUpdateCanvases();
                        camera.Render();
                        RenderTexture.active = rt;
                        shot.ReadPixels(new Rect(0, 0, 540, 960), 0, 0);
                        System.IO.File.WriteAllBytes($"Logs/Motion/{f:000}.png", shot.EncodeToPNG());
                    }
                    EditorApplication.Exit(0); return;
                }
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-guidePreview") >= 0)
                {
                    void Capture(string id)
                    {
                        g.hud.SendMessage("LateUpdate"); Canvas.ForceUpdateCanvases(); camera.Render();
                        RenderTexture.active = rt;
                        var frame = new Texture2D(540, 960);
                        frame.ReadPixels(new Rect(0, 0, 540, 960), 0, 0);
                        System.IO.File.WriteAllBytes("Logs/" + id + ".png", frame.EncodeToPNG());
                    }
                    g.hud.SendMessage("FitActions"); g.Preview(); Capture("hub");
                    g.Begin(); Capture("main"); Click("Recruit"); Capture("recruit");
                    Click("Recruit"); Click("Backpack"); Capture("pack"); Click("Settings"); Click("Labels"); Click("Close"); Capture("icons");
                    Click("Backpack"); Click("Settings"); Click("Labels"); Click("Close");
                    g.Tap(Vector2.up * 1.7f); Capture("build");
                    g.hud.CloseTray(); Click("Build"); Click("Beacon");
                    g.hud.PreviewBeacon(Vector2.right * 1.6f, false); Capture("cursor");
                    g.hud.PreviewBeacon(Vector2.zero, false); Capture("blocked"); g.hud.CancelPlacement();
                    g.Preview(); g.StartGuide(); g.Guide.Next(); Capture("tree");
                    g.Tap(g.Guide.Tree.transform.position);
                    for (int j = 0; j < 150 && !g.Guide.Paused; j++) g.Tick(.1f);
                    Capture("refuel"); Click("Refuel"); Capture("hire"); Click("Recruit"); Capture("pick"); Click("Archer"); g.Guide.Skip(); g.fuel = 23;
                    var enemy = g.enemies.Take(); enemy.Init(g, "goblin", Vector2.right * 2, 50); enemy.Hurt(20);
                    g.Tap(enemy.P); g.Tap(g.allies[6].P); Capture("orders");
                }
                camera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(540, 960);
                tex.ReadPixels(new Rect(0, 0, 540, 960), 0, 0);
                System.IO.File.WriteAllBytes("Logs/portrait.png", tex.EncodeToPNG());
                EditorApplication.Exit(0);
                return;
            }
            CheckActions(g);
            CheckGuidance(g);
            CheckAnimations(g);
            Random.InitState(2026);
            for (int i = 60; i > 0; i--)
            {
                g.number = i; g.Preview(); g.Begin();
                Require(g.Count == 5 && g.remaining >= 120, "setup");
                if (g.night.river || g.night.cliffs) CheckTerrain(g);
                for (int j = 0; j < 80; j++) g.Tick(.1f);
                Require(g.Count > 5, "wave");
            }
            Require(g.wood > 25, "harvest");
            int w = g.wood;
            g.ads.ShowRewarded_RescueCaravan(); g.ads.ShowRewarded_RescueCaravan();
            Require(g.wood == w + 50, "caravan");
            g.mode = 1; g.Tap(Vector2.right * 1.5f);
            Require(g.Active(g.lights.items) == 1 && g.wood == w + 32, "beacon");
            g.Hire(0); Require(g.allies[2].gameObject.activeSelf, "pawn");
            g.remaining = 60; g.Tick(.1f); Require(g.choosing, "midnight"); g.Pick(0);
            g.remaining = 20; g.fuel = 0; g.Tick(.1f); Require(g.state == GameManager.State.Defeat, "defeat");
            g.ads.ShowRewarded_FirstLight(); Require(g.Running && g.stun == 3, "revive");
            g.remaining = .05f; g.Tick(.1f); g.ads.ShowRewarded_DoubleEmbers();
            Require(g.save.unlocked == 2 && g.save.embers == 20, "victory");
            g.Preview(); g.Upgrade(0);
            Require(JsonUtility.FromJson<Profile>(PlayerPrefs.GetString("relay.test")).levels[0] == 1, "save");
            foreach (int id in new[] { 1, 12, 24, 36, 48, 60 })
            {
                g.number = id; g.Preview(); g.Begin();
                for (int j = 0; j < 2200 && g.state == GameManager.State.Playing; j++)
                {
                    if (g.choosing) g.Pick(0);
                    if (g.fuel < 75) g.Refuel();
                    if (g.wood < 10) g.ads.ShowRewarded_RescueCaravan();
                    if (g.gold >= 20) g.Hire(1);
                    g.Tick(.1f);
                    Require(g.Count <= 30, "unit limit");
                }
                Debug.Log($"Simulated night {id} ended in {g.state}");
                Require(g.state == GameManager.State.Victory || (id != 1 && g.state == GameManager.State.Defeat), "full run");
            }
            Debug.Log("RELAY CHECKS PASSED"); EditorApplication.Exit(0);
        }
        catch (System.Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
    }
}
