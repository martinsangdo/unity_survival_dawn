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
    static void CheckAdRewards(GameManager g)
    {
        var previous = g.save;
        g.save = new Profile { unlocked = 12 };
        System.Action pending = null, stale = null;
        int requests = 0;
        g.ads.SimulateAd = callback => { requests++; pending = callback; };
        foreach (int night in new[] { 5, 6, 6, 7, 12 })
        {
            g.number = night; g.Preview(); g.Begin();
            int before = g.save.embers;
            g.ads.ShowRewarded_DoubleEmbers();
            Require(g.save.embers == before && pending == null, "no reward during play");
            g.perk = 1;
            if (g.night.finale)
            {
                g.remaining = 60; g.Tick(.1f);
                g.Boss.body.Hurt(2000);
            }
            g.remaining = .05f; g.Tick(.1f);
            Require(g.state == GameManager.State.Victory && g.save.embers == before + g.earned, "base reward");
            stale?.Invoke();
            Require(!g.doubled, "stale reward");
            int count = requests;
            Click("Double embers");
            if (night == 6 || night == 12)
            {
                Require(requests == count + 1 && !g.doubled && pending != null, "requires ad");
                if (stale == null)
                {
                    stale = pending; pending = null;
                    Click("Camp hub");
                    stale();
                    Require(g.save.embers == before + g.earned, "skip ad");
                    continue;
                }
                // Dismiss without earning, then retry and deliver the earned event twice.
                pending = null;
                Click("Double embers");
                Require(requests == count + 2 && !g.doubled, "retry");
                pending(); pending(); pending = null;
            }
            else Require(requests == count, "free doubling");
            g.ads.ShowRewarded_DoubleEmbers();
            Require(g.doubled && g.save.embers == before + 2 * g.earned && pending == null, "one bonus");
            Require(JsonUtility.FromJson<Profile>(PlayerPrefs.GetString("relay.test")).embers == g.save.embers, "saved bonus");
        }
        g.ads.SimulateAd = null;
        g.save = previous;
    }

    static void CheckAudio(GameManager g)
    {
        Require(Object.FindObjectsByType<AudioListener>().Length == 1, "one audio listener");
        var tracks = g.audioPlayer.GetComponents<AudioSource>();
        Require(tracks.Length == 8, "reusable audio channels");
        var clips = Resources.LoadAll<AudioClip>("Audio");
        Require(clips.Length == 25, "sound library");
        foreach (var clip in clips)
            Require(clip.samples > 0 && clip.channels == 1, "audio data " + clip.name);
        foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            Require(Resources.Load<AudioClip>("Audio/" + cue), "cue " + cue);
        g.number = 1; g.Preview(); g.Begin();
        Click("Backpack"); Click("Settings");
        var music = GameObject.Find("Music slider").GetComponent<UnityEngine.UI.Slider>();
        var fx = GameObject.Find("Sound effects slider").GetComponent<UnityEngine.UI.Slider>();
        float initialMusic = music.value, initialFx = fx.value;
        try
        {
            fx.value = 73; music.value = 0;
            Require(g.audioPlayer.Music == 0 && Mathf.Approximately(g.audioPlayer.Effects, .73f), "mute only music");
            music.value = 41; fx.value = 0;
            Require(g.audioPlayer.Effects == 0 && Mathf.Approximately(g.audioPlayer.Music, .41f), "mute only effects");
            Click("Back"); Click("Settings");
            Require(Mathf.Approximately(PlayerPrefs.GetFloat("relay.test.audio.music"), .41f) &&
                PlayerPrefs.GetFloat("relay.test.audio.effects", -1) == 0, "save volume controls");
            music.value = 0;
            foreach (var source in tracks) Require(source.volume == 0, "full mute");
        }
        finally
        {
            music.value = initialMusic;
            fx.value = initialFx;
            Click("Close");
        }
        g.Preview();
        Debug.Log("AUDIO CHECKS PASSED");
    }
    static void CheckCampaignMap(GameManager g)
    {
        int unlocked = g.save.unlocked;
        g.number = g.save.unlocked = 2;
        g.Preview();
        Click("Campaign map");
        Require(!GameObject.Find("Travel to night 3").GetComponent<UnityEngine.UI.Button>().interactable, "locked destination");
        Click("Later nights");
        Require(GameObject.Find("Travel to night 10") && g.number == 2 && g.save.unlocked == 2, "browse without unlocking");
        Click("Earlier nights");
        Click("Travel to night 1");
        Require(g.number == 1 && g.save.unlocked == 2 && g.state == GameManager.State.Prep, "select replay");
        Click("Campaign map");
        Click("Back to camp");
        Require(GameObject.Find("Campaign map") && g.number == 1, "leave campaign map");
        g.number = g.save.unlocked = g.data.Count;
        g.Preview();
        Click("Campaign map");
        Require(!GameObject.Find("Later nights"), "last campaign page");
        Click("Travel to night " + g.data.Count);
        var original = g.save;
        g.save = new Profile { unlocked = g.number, gold = 12, embers = 34 };
        g.save.levels[5] = 2;
        string before = JsonUtility.ToJson(g.save);
        PlayerPrefs.SetString("relay.test", before);
        Click("Campaign map");
        Click("Reset progress");
        Require(!GameObject.Find("Back to camp"), "reset blocks map");
        Click("Cancel");
        Require(GameObject.Find("Travel to night " + g.data.Count) && JsonUtility.ToJson(g.save) == before &&
            PlayerPrefs.GetString("relay.test") == before, "cancel preserves page and progress");
        Click("Reset progress");
        Click("Erase progress");
        string fresh = JsonUtility.ToJson(new Profile());
        Require(g.number == 1 && GameObject.Find("Start Night 1 with guide") &&
            JsonUtility.ToJson(g.save) == fresh && PlayerPrefs.GetString("relay.test") == fresh, "reset campaign");
        g.save = original;
        g.number = g.save.unlocked = unlocked;
        PlayerPrefs.SetString("relay.test", JsonUtility.ToJson(g.save));
        g.Preview();
        Debug.Log("CAMPAIGN MAP CHECKS PASSED");
    }
    static void CheckBosses(GameManager g)
    {
        int unlocked = g.save.unlocked, embers = g.save.embers;
        var names = new System.Collections.Generic.HashSet<string>();
        var openings = new System.Collections.Generic.HashSet<string>();
        var sheets = new System.Collections.Generic.HashSet<int>();
        for (int id = 3; id <= g.data.Count; id += 3)
        {
            int bossIndex = BossFight.IndexFor(id);
            Require(sheets.Add(bossIndex) && bossIndex >= 0 && bossIndex < 40 &&
                BossFight.IndexFor(id - 2) == bossIndex && BossFight.IndexFor(id - 1) == bossIndex,
                "one distinct boss per map " + id);
            int size = bossIndex < 10 ? 384 : 192;
            g.number = id; g.Preview(); g.Begin(); g.perk = 1;
            g.remaining = 60.25f; g.Tick(.1f);
            Require(g.Boss == null && g.BossPending, "early boss");
            g.Tick(.2f);
            var boss = g.Boss;
            Require(boss != null && boss.Name == BossFight.Title(id) && names.Add(boss.Name) && g.Count <= 30, "boss debut " + id);
            var art = CharacterArt.Boss(bossIndex);
            var poses = art.side;
            var renderer = boss.body.GetComponent<SpriteRenderer>();
            var atlas = poses[0, 0].texture;
            Require(atlas.name == $"Boss{bossIndex + 1:00}" && atlas.width == size * 4 && atlas.height == size * 4 &&
                atlas.filterMode == FilterMode.Point && atlas.mipmapCount == 1, "boss import " + id);
            var cells = new System.Collections.Generic.HashSet<Rect>();
            foreach (Sprite pose in poses)
                Require(pose.texture == atlas && cells.Add(pose.rect) && pose.rect.width == size, "boss cell " + id);
            Require(cells.Count == 16 && (renderer.sprite == poses[1, 0] ||
                renderer.sprite == art.vertical[0, 0] || renderer.sprite == art.vertical[1, 0]), "boss movement " + id);
            cells.Clear();
            foreach (Sprite pose in art.vertical)
                Require(pose.rect.width == size && pose.rect.height == size &&
                    pose.texture.filterMode == FilterMode.Point && pose.texture.mipmapCount == 1 &&
                    cells.Add(pose.rect) && pose.texture != atlas, "directional import " + id);
            Require(cells.Count == 16, "vertical frames " + id);
            cells.Clear();
            foreach (var line in art.death)
                foreach (var pose in line) Require(pose.texture.filterMode == FilterMode.Point &&
                    pose.texture.mipmapCount == 1 && cells.Add(pose.rect), "defeat import " + id);
            Require(cells.Count == 8, "death frames " + id);
            foreach (var u in g.allies) u.transform.position = Vector2.right * (bossIndex == 1 ? 5 : 1);
            boss.body.Hurt(25);
            float health = boss.body.hp, fuel = g.fuel;
            int count = g.Count;
            boss.Tick(2);
            boss.body.Tick(.01f);
            Require(renderer.sprite == poses[3, 0] || renderer.sprite == art.vertical[2, 0] ||
                renderer.sprite == art.vertical[3, 0], "boss cast pose " + id);
            Require(boss.Casting && openings.Add(boss.Warning) && boss.Warning.Contains(BossFight.Tip(id)), "opening cast " + id);
            for (int j = 0; j < 4; j++)
            {
                boss.Tick(2);
                Require(!boss.Casting && g.Count <= 30, "cast resolved " + id);
                if (j == 0)
                {
                    var pawn = g.allies[0];
                    switch (bossIndex)
                    {
                        case 0: case 8: Require(g.Count == count + 2, "summons"); break;
                        case 1: Require(pawn.hp < pawn.MaxHealth, "outer tide"); break;
                        case 2:
                            boss.body.Hurt(20);
                            Require(Mathf.Approximately(health - boss.body.hp, 5), "shell mitigation"); break;
                        case 3: Require(boss.body.hp > health && pawn.hp < pawn.MaxHealth, "drain"); break;
                        case 4: Require(boss.Sprint > 0, "charge"); break;
                        case 5: Require(pawn.slow > 0, "frost"); break;
                        case 6: Require(boss.body.P == pawn.P, "burrow"); break;
                        case 7: Require(pawn.hp == pawn.MaxHealth - 12, "meteor"); break;
                        case 9: Require(g.fuel < fuel, "eclipse"); break;
                    }
                }
                boss.Tick(4);
                Require(boss.Casting, "cast cycle " + id);
            }
            g.remaining = .05f; g.Tick(.1f);
            g.ads.ShowRewarded_FirstLight();
            Require(g.state == GameManager.State.Defeat && g.save.unlocked == unlocked &&
                g.save.embers == embers, "boss survived dawn " + id);
            boss.body.Hurt(5000);
            var death = System.Array.Find(Object.FindObjectsByType<Effect>(), fx => fx.sequence == art.death);
            Require(death && death.GetComponent<SpriteRenderer>().sprite == art.death[0][0], "boss defeat " + id);
            var recycled = g.enemies.Take();
            EnemyWaveSpawner.Spawn(recycled, g, 0, Vector2.left);
            for (int frame = 1; frame < 8; frame++)
            {
                death.Tick(g, frame == 1 ? .11f : .1f);
                Require(death.GetComponent<SpriteRenderer>().sprite == art.death[frame / 4][frame % 4], "death pose " + id);
            }
            death.Tick(g, .1f);
            Require(!death.gameObject.activeSelf, "death completed " + id);
            recycled.Tick(.01f);
            Require(recycled.GetComponent<SpriteRenderer>().sprite.texture != atlas, "boss skin cleared");
            Require(boss.Defeated && !g.IsBoss(recycled) && !boss.Casting, "boss pool reset");
            // Fresh body near camp to check melee and ranged windups independently of pathfinding.
            g.SpawnBoss(recycled, Vector2.right * .5f);
            var close = recycled.GetComponent<SpriteRenderer>();
            Require(close.sprite == poses[0, 0], "boss idle " + id);
            recycled.Tick(.01f);
            Require(close.sprite == poses[2, 0], "boss attack windup " + id);
            recycled.Tick(bossIndex == 1 ? .34f : .22f);
            Require(close.sprite == poses[2, 2], "boss impact " + id);
            foreach (var u in g.allies) u.transform.position = Vector2.zero;
            for (int dir = 0; dir < 2; dir++)
            {
                var side = dir == 0 ? Vector2.down : Vector2.up;
                g.SpawnBoss(recycled, side * 6);
                recycled.Tick(.01f);
                Require(close.sprite == art.vertical[dir, 0] && !close.flipX, "north/south walk " + id);
                recycled.transform.position = side * .5f;
                recycled.Tick(.01f);
                Require(close.sprite == art.vertical[dir + 2, 0], "vertical windup " + id);
                recycled.Tick(bossIndex == 1 ? .34f : .22f);
                Require(close.sprite == art.vertical[dir + 2, 2], "vertical impact " + id);
                g.Boss.Tick(2);
                recycled.Tick(.01f);
                Require(close.sprite == art.vertical[dir + 2, 0], "vertical cast " + id);
            }
        }
        g.number = 12; g.Preview(); g.Begin(); g.perk = 1;
        while (g.Count < 30) EnemyWaveSpawner.Spawn(g.enemies.Take(), g, 0, Vector2.right * 5);
        g.remaining = 60; g.Tick(.1f);
        Require(g.Boss != null && g.Count == 30, "boss at capacity");
        g.Preview();
        Debug.Log("BOSS CHECKS PASSED");
    }

    static void CheckRoster(GameManager g)
    {
        var profile = g.save;
        g.save = new Profile();
        g.number = 61; g.Preview(); g.Begin();
        Require(g.Count == 5 && g.allies[0].role == "pawn" && g.allies[1].role == "pawn" &&
            g.allies[5].role == "archer" && g.allies[6].role == "knight" && g.allies[7].role == "knight", "starting team");
        g.gold = 200;
        string[] names = { "Guardian", "Healer", "Ranger" };
        int[] nights = { 13, 37, 61 };
        for (int i = 0; i < 3; i++)
        {
            g.save.unlocked = nights[i] - 1;
            g.Hire(i + 3);
            Require(g.Count == 5 + i, "locked recruit");
            g.save.unlocked++;
            Click("Recruit"); Click(names[i]);
            Require(g.Count == 6 + i && g.allies[8 + i].role == names[i].ToLowerInvariant(), "recruit");
        }
        Require(g.gold == 80, "recruit prices");
        var guard = g.allies[8]; var healer = g.allies[9]; var ranger = g.allies[10];
        guard.transform.position = healer.transform.position = ranger.transform.position = Vector3.zero;
        ranger.Hurt(20);
        Require(guard.hp == 230 && ranger.hp == 70, "guard interception");
        healer.Tick(.01f); healer.Tick(.3f);
        Require(ranger.hp == 80, "healer cap");
        EnemyController Enemy(int type, float x)
        {
            var e = g.enemies.Take();
            EnemyWaveSpawner.Spawn(e, g, type, Vector2.right * x);
            return e;
        }
        var armored = Enemy(4, 5);
        var behind = Enemy(0, 6);
        ranger.Tick(.01f); ranger.Tick(.4f);
        void Arrows()
        {
            for (int i = 0; i < 12; i++)
                foreach (var fx in Object.FindObjectsByType<Effect>()) if (fx.gameObject.activeSelf) fx.Tick(g, .1f);
        }
        Arrows();
        Require(Mathf.Approximately(armored.MaxHealth - armored.hp, 11.4f) && behind.hp < behind.MaxHealth, "pierce and armor");
        var shaman = Enemy(6, 4);
        float wounded = behind.hp;
        shaman.Tick(.01f); shaman.Tick(.3f);
        Require(behind.hp > wounded, "shaman");
        foreach (var ally in g.allies) ally.transform.position = Vector3.zero;
        var marksman = Enemy(3, 3);
        marksman.Tick(.01f); marksman.Tick(.4f); Arrows();
        Require(g.allies[0].hp < 45, "enemy shot");
        float fuel = g.fuel;
        var barrel = Enemy(5, .5f);
        barrel.Tick(.01f); barrel.Tick(.55f);
        Require(!barrel.gameObject.activeSelf && g.fuel < fuel, "barrel blast");
        var brute = Enemy(7, .5f);
        float a = healer.hp, b = ranger.hp;
        brute.Tick(.01f); brute.Tick(.3f);
        Require(healer.hp < a && ranger.hp < b, "brute area strike");
        g.Preview(); g.Begin(); g.gold = 400;
        for (int i = 0; i < 6; i++) g.Hire(3);
        Require(g.Count == 10 && g.gold == 200, "defender cap");
        g.save = profile;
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
        var ghost = GameObject.Find("Place beacon").GetComponent<SpriteRenderer>();
        var radius = GameObject.Find("Beacon coverage").GetComponent<SpriteRenderer>();
        var ground = Vector2.up * 1.7f;
        int before = g.wood;
        bool visible = Cursor.visible;
        for (int i = 0; i < 2; i++)
        {
            g.Tap(ground);
            Require(g.mode == 0 && !ghost.enabled && !radius.enabled && Cursor.visible == visible &&
                g.wood == before && g.Active(g.lights.items) == 0, "empty ground stays idle");
        }
        Click("Build");
        Require(g.mode == 1 && g.wood == before && !GameObject.Find("Build panel"), "Build starts preview only");
        g.Tap(ground);
        Require(g.mode == 0 && g.wood == before - g.data.beacon, "explicit beacon placement");
        Click("Build");
        int stockBefore = g.wood;
        bool cursorBefore = Cursor.visible;
        try
        {
            g.hud.PreviewBeacon(Vector2.down * 1.5f, true);
            Require(ghost.enabled && radius.enabled, "build preview before recruit");
            Click("Recruit");
            Require(GameObject.Find("Recruit panel") && g.mode == 0 && !ghost.enabled && !radius.enabled &&
                Cursor.visible == cursorBefore, "recruit restores normal cursor");
            // A late pointer update must not reclaim the cursor after switching tools.
            g.hud.PreviewBeacon(Vector2.right * 1.5f, true);
            Require(!ghost.enabled && !radius.enabled && Cursor.visible == cursorBefore, "recruit rejects beacon preview");
            g.Tap(Vector2.down * 1.5f);
            Require(!GameObject.Find("Recruit panel") && g.wood == stockBefore && !ghost.enabled, "dismiss recruit safely");
        }
        finally { Cursor.visible = cursorBefore; }
        Click("Build");
        g.hud.PreviewBeacon(Vector2.zero, false);
        Require(ghost.enabled && !g.CanPlaceBeacon(Vector2.zero) && radius.color.r > radius.color.g, "blocked preview");
        g.Tap(Vector2.zero);
        Require(g.wood == stockBefore && g.mode == 1, "blocked spot does not charge");
        Click("Build");
        Require(!ghost.enabled && !radius.enabled && g.mode == 0, "cancel placement");
        var point = Vector2.down * 1.5f;
        g.Tap(point);
        Require(!ghost.enabled && !radius.enabled && g.mode == 0 && g.wood == stockBefore, "ground after cancel");
        Click("Build");
        g.hud.PreviewBeacon(point, false);
        Require((Vector2)ghost.transform.position == point && radius.color.g > radius.color.r &&
            Mathf.Approximately(radius.transform.localScale.x, 2 * g.BeaconRadius), "valid cursor");
        g.Tap(point);
        Require(!ghost.enabled && !radius.enabled && g.mode == 0 && g.wood == stockBefore - g.data.beacon, "placed once");
        Require(g.Active(g.lights.items) == 2, "toolbar build");
        var beacon = g.lights.items[0];
        float beaconHealth = beacon.hp;
        g.fuel = 50;
        stock = g.wood;
        Click("Refuel");
        Require(g.fuel > 50 && g.wood == stock - g.data.refuel && beacon.hp == beaconHealth, "refuel targets camp");
        beacon.transform.position = Vector2.right * 9;
        g.Tap(archer.P); g.Tap(Vector2.right * 9);
        for (int j = 0; j < 65; j++) archer.Tick(.1f);
        Require(archer.P.x > 8.9f, "beacon posting outside camp");
        beacon.hp = 0; archer.Tick(.1f);
        Require(g.fire.Contains(archer.post), "archer fallback");
        g.Preview();
        Debug.Log("ACTION CHECKS PASSED");
    }
    static void CheckWorkerOrders(GameManager g)
    {
        g.number = 1; g.Preview(); g.Begin();
        var first = (PawnGatherer)g.allies[0];
        var second = (PawnGatherer)g.allies[1];
        var a = g.ClosestTree(Vector2.up * 3, true);
        first.transform.position = a.transform.position;
        second.transform.position = Vector2.zero;
        g.Tap(a.transform.position);
        g.Tap(a.transform.position);
        Require(first.order == a && !second.order, "one pending order per tree");
        var b = g.ClosestTree(first.P);
        Require(b && b != a, "another lit tree available");
        second.transform.position = first.P + (first.P - (Vector2)b.transform.position).normalized * .25f;
        g.Tap(b.transform.position);
        Require(first.order == a && second.order == b, "idle worker takes second tree");
        first.Tick(.1f);
        second.Tick(.1f);
        float halfChop = 1.51f / (1 + g.Level(1) * g.data.chopBonus);
        first.Tick(halfChop);
        g.Tap(a.transform.position);
        Require(first.tree == a && second.tree == b, "keep separate chops");
        first.Tick(halfChop);
        Require(first.cargo > 0 && !a.enabled, "retap preserves chopping progress");
        int wood = g.wood, cargo = first.cargo;
        for (int i = 0; i < 100 && (first.cargo > 0 || b.enabled || second.cargo > 0); i++)
        {
            if (first.cargo > 0) first.Tick(.2f);
            second.Tick(.2f);
        }
        Require(!b.enabled && g.wood == wood + 2 * cargo, "both workers deliver once");
        Debug.Log("WORKER ORDER CHECKS PASSED");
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
                var rt = new RenderTexture(960, 540, 24);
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
                    var shot = new Texture2D(960, 540, TextureFormat.RGB24, false);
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
                        shot.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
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
                        var frame = new Texture2D(960, 540);
                        frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                        System.IO.File.WriteAllBytes("Logs/" + id + ".png", frame.EncodeToPNG());
                    }
                    if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-bossPreview") >= 0)
                    {
                        g.number = 114; g.Preview(); g.Begin(); g.perk = 1;
                        g.remaining = 60; g.Tick(.1f);
                        g.Boss.body.transform.position = Vector2.right * 3;
                        g.Boss.body.Tick(2);
                        g.Boss.body.Tick(.65f);
                        g.hud.SendMessage("FitActions"); Capture("boss");
                        EditorApplication.Exit(0); return;
                    }
                    if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-rosterPreview") >= 0)
                    {
                        g.hud.SendMessage("FitActions");
                        Click("Recruit"); Capture("lockedRoster"); Click("Recruit");
                        g.save.unlocked = 61; g.gold = 130;
                        Click("Recruit"); Capture("fullRoster");
                        EditorApplication.Exit(0); return;
                    }
                    g.hud.SendMessage("FitActions"); g.Preview(); Capture("hub");
                    g.Begin(); Capture("main"); Click("Recruit"); Capture("recruit");
                    Click("Recruit"); Click("Backpack"); Capture("pack"); Click("Settings"); Click("Labels"); Click("Close"); Capture("icons");
                    Click("Backpack"); Click("Settings"); Click("Labels"); Click("Close");
                    Click("Build"); Capture("build");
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
                var tex = new Texture2D(960, 540);
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                System.IO.File.WriteAllBytes("Logs/landscape.png", tex.EncodeToPNG());
                EditorApplication.Exit(0);
                return;
            }
            foreach (int level in new[] { -6, 0, 1, 5, 7, 11, 13 })
                Require(!AdManager.IsRewardMilestone(level), $"unexpected ad at {level}");
            foreach (int level in new[] { 6, 12, 18, 24 })
                Require(AdManager.IsRewardMilestone(level), $"missing ad milestone at {level}");
            CheckAudio(g);
            CheckCampaignMap(g);
            CheckBosses(g);
            CheckRoster(g);
            CheckActions(g);
            CheckWorkerOrders(g);
            CheckGuidance(g);
            CheckAnimations(g);
            Random.InitState(2026);
            var defaults = ScriptableObject.CreateInstance<NightData>();
            defaults.Generate();
            Require(g.data.Count == defaults.Count, "campaign length");
            var biomes = new System.Collections.Generic.HashSet<string>();
            var titles = new System.Collections.Generic.HashSet<string>();
            var layouts = new System.Collections.Generic.HashSet<string>();
            for (int i = g.data.Count; i > 0; i--)
            {
                g.number = i; g.Preview(); g.Begin();
                var fauna = g.board.ground.transform.parent.Find("Wildlife");
                Require(fauna.childCount == 5, "wildlife pool " + i);
                foreach (Transform animal in fauna)
                    Require(animal.GetComponent<SpriteRenderer>().enabled && g.board.Open(animal.position),
                        "wildlife spawn " + i);
                Require(g.Count == 5 && g.remaining >= 120, "setup");
                CheckTerrain(g);
                Require(titles.Add(g.Plan.title), "duplicate title " + i);
                Require(NightData.MapIndex(i) == (i - 1) / 3 && g.night.finale == (i % 3 == 0), "three-night map " + i);
                if (g.night.finale) Require(biomes.Add(g.night.biome), "duplicate map " + i);
                else Require(g.night.biome == g.data.nights[i].biome, "map changed mid-run " + i);
                var expected = defaults.nights[i - 1];
                Require(g.night.size == expected.size && g.night.river == expected.river &&
                    g.night.cliffs == expected.cliffs && g.night.towers == expected.towers &&
                    g.night.seconds == expected.seconds && g.night.terrain == expected.terrain &&
                    g.night.biome == expected.biome && g.night.finale == expected.finale, "campaign " + i);
                if (g.night.terrain != NightData.Terrain.Original)
                {
                    var mask = new System.Text.StringBuilder();
                    for (int y = -20; y < 20; y++)
                        for (int x = -20; x < 20; x++)
                            mask.Append(g.board.Open(new Vector2(x, y)) ? '.' : '#');
                    Require(layouts.Add(mask.ToString()), "duplicate terrain " + i);
                    Require(mask.ToString().Contains("#"), "empty terrain " + i);
                }
                int edge = g.night.size / 2 - 1;
                var spawner = new EnemyWaveSpawner();
                spawner.Reset();
                for (int cycle = 0; cycle <= g.Plan.waves.Length; cycle++)
                {
                    string wave = g.Plan.waves[cycle % g.Plan.waves.Length];
                    spawner.Tick(g, cycle == 0 ? 6 : g.night.interval);
                    Require(g.Count == 5 + g.night.burst, "burst " + i);
                    for (int k = 0; k < g.night.burst; k++)
                    {
                        var member = g.enemies.items[k];
                        int highest = i >= 85 ? 7 : i >= 73 ? 6 : i >= 49 ? 5 : i >= 25 ? 4 : i >= 13 ? 3 : 0;
                        Require(member.type <= highest, "early enemy " + i);
                        if (cycle == 0 && k == 0) Require(member.type == highest, "debut " + i);
                        Vector2 spawn = member.transform.position;
                        Vector2 direction = NightPlan.Direction(wave[k % wave.Length]);
                        Require(g.board.Open(spawn) && Vector2.Dot(spawn, direction) == edge, "spawn " + i);
                    }
                    g.enemies.Clear();
                }
                for (int j = 0; j < 80; j++) g.Tick(.1f);
                Require(g.Count > 5, "wave");
            }
            Require(biomes.Count == 40 && layouts.Count == 105, "campaign coverage");
            Require(g.wood > 25, "harvest");
            int w = g.wood;
            g.ads.ShowRewarded_RescueCaravan(); g.ads.ShowRewarded_RescueCaravan();
            Require(g.wood == w + 50, "caravan");
            Click("Build"); g.Tap(Vector2.right * 1.5f);
            Require(g.Active(g.lights.items) == 1 && g.wood == w + 32, "beacon");
            g.Hire(0); Require(g.allies[2].gameObject.activeSelf, "pawn");
            g.remaining = 60; g.Tick(.1f); Require(g.choosing, "midnight"); g.Pick(0);
            g.remaining = 20; g.fuel = 0; g.Tick(.1f); Require(g.state == GameManager.State.Defeat, "defeat");
            g.ads.ShowRewarded_FirstLight(); Require(g.Running && g.stun == 3, "revive");
            g.remaining = .05f; g.Tick(.1f); g.ads.ShowRewarded_DoubleEmbers();
            Require(g.save.unlocked == 2 && g.save.embers == 20, "victory");
            g.Preview(); g.Upgrade(0);
            Require(JsonUtility.FromJson<Profile>(PlayerPrefs.GetString("relay.test")).levels[0] == 1, "save");
            CheckAdRewards(g);
            var previous = g.save;
            g.save = JsonUtility.FromJson<Profile>("{\"unlocked\":60,\"gold\":37,\"embers\":42,\"levels\":[1,2,3,4,5,2]}");
            foreach (int boundary in new[] { 60, g.data.Count })
            {
                g.number = boundary; g.Preview(); g.Begin();
                g.perk = 1; g.remaining = 60; g.Tick(.1f);
                g.Boss.body.Hurt(2000);
                Require(g.Running && !g.BossPending, "boss kill still requires dawn");
                g.remaining = .05f; g.Tick(.1f);
                var saved = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString("relay.test"));
                Require(saved.unlocked == Mathf.Min(boundary + 1, g.data.Count) && saved.gold == (boundary == 60 ? 39 : 41) &&
                    saved.levels[4] == 5 && saved.embers == g.save.embers, "save boundary " + boundary);
            }
            g.save = previous;
            for (int id = 1; id <= g.data.Count; id++)
            {
                if (id != 1 && !g.data.nights[id - 1].finale) continue;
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
            foreach (int id in new[] { 108, 120, 99, 27, 57, 87, 117 })
            {
                g.save = new Profile { unlocked = id, gold = 150, levels = new[] { 3, 3, 3, 3, 3, 3 } };
                g.number = id; g.Preview(); g.Begin();
                int ranged = id >= GameManager.UnlockNight[5] ? 5 : 1;
                g.Hire(3);
                g.Hire(id >= GameManager.UnlockNight[4] ? 4 : 2);
                g.Hire(ranged); g.Hire(ranged);
                for (int j = 0; j < 2200 && g.state == GameManager.State.Playing; j++)
                {
                    if (g.choosing) g.Pick(0);
                    if (g.fuel < 75) g.Refuel();
                    if (g.wood < 10) g.ads.ShowRewarded_RescueCaravan();
                    if (g.gold >= g.Price(ranged)) g.Hire(ranged);
                    g.Tick(.1f);
                    Require(g.Count <= 30, "mixed unit limit");
                }
                Debug.Log($"Simulated night {id} mixed team ended in {g.state}");
                Require(g.state == GameManager.State.Victory && g.Boss.Defeated, "mixed finale " + id);
            }
            Debug.Log("RELAY CHECKS PASSED"); EditorApplication.Exit(0);
        }
        catch (System.Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
    }
}
