using UnityEngine;
namespace Torchlight
{
    public class GameManager : MonoBehaviour
    {
        public NightData data;
        public NightData.Night night;
        public NightPlan Plan => NightPlan.For(number);
        public enum State { Prep, Playing, Victory, Defeat }
        public State state;
        public bool choosing;
        public bool Running => state == State.Playing && !choosing;
        public Profile save;
        public int Level(int i) => save.levels[i];
        public int number, wood, gold, perk, mode, earned;
        public float remaining, fuel, flare, stun;
        public float MaxFuel => 100 + Level(0) * data.hearthCapacity;
        public LightPulse fire;
        [System.NonSerialized] public Board board;
        public Hud hud;
        public FirstNight Guide { get; private set; }
        public CombatUnit Selected { get; private set; }
        public EnemyController Priority { get; private set; }
        public void ClearSelection() { Selected = null; mode = 0; }
        public BossFight Boss { get; private set; }
        public bool BossPending => night.finale && (Boss == null || !Boss.Defeated);
        public bool IsBoss(UnitController unit) => Boss != null && !Boss.Defeated && Boss.body == unit;
        public void SpawnBoss(EnemyController body, Vector2 pos)
        {
            Boss = new BossFight(this, body, pos);
            audioPlayer.Play(Cue.BossArrival);
        }
        public void Removed(UnitController unit)
        {
            if (IsBoss(unit)) Boss.Kill();
            if (unit == Selected) ClearSelection();
            if (unit == Priority) Priority = null;
        }
        public void StartGuide()
        {
            Begin();
            if (number == 1) Guide.Start();
            hud.Refresh();
        }
        public AdManager ads;
        public CameraPanController pan;
        [System.NonSerialized] public SimpleObjectPool<EnemyController> enemies;
        [System.NonSerialized] public SimpleObjectPool<TorchBeacon> lights;
        public UnitController[] allies = new UnitController[13];
        SimpleObjectPool<Effect> effects;
        SpriteRenderer[] trees = new SpriteRenderer[150], sites = new SpriteRenderer[4];
        SpriteRenderer dark;
        readonly EnemyWaveSpawner waves = new();
        public bool usedFlare, usedWood, revived, doubled;
        public int[] cards = new int[3];
        float towerClock, sparks;

        static string Key => Application.isBatchMode ? "relay.test" : "relay.v1";
        readonly Sprite[] digits = new Sprite[100];
        public int Count => Active(allies) + Active(enemies.items);
        public int Active(Component[] list)
        {
            int count = 0;
            foreach (var u in list) if (u.gameObject.activeSelf) count++;
            return count;
        }
        SpriteRenderer Make(string icon, Transform parent = null)
        {
            var r = new GameObject(icon).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent, false); r.sprite = Art.Get(icon); r.sortingLayerName = "Structures";
            return r;
        }
        public GameAudio audioPlayer;
        void Awake()
        {
            audioPlayer = gameObject.AddComponent<GameAudio>();
            audioPlayer.Init(this);
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.AutoRotation;
            save = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key, "")) ?? new Profile();
            number = Mathf.Clamp(save.unlocked, 1, data.Count);
            Art.Build(); board = new Board();
            wildlife = new Wildlife(board.ground.transform.parent);
            for (int i = 0; i < 100; i++) digits[i] = Art.Get(i.ToString());
            pan = Camera.main.gameObject.AddComponent<CameraPanController>(); pan.game = this;
            fire = Make("fire").gameObject.AddComponent<LightPulse>();
            fire.name = "MainCampfire"; fire.Init(Art.Get("circle"));
            dark = Make("white"); dark.name = "DarknessOverlay"; dark.sortingLayerName = "Darkness";
            dark.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            dark.color = new Color(0, 0, 0, 235f / 255); dark.transform.localScale = Vector3.one * 46;
            var forest = new GameObject("TreeContainer").transform;
            for (int i = 0; i < trees.Length; i++) trees[i] = Make("tree", forest);
            for (int i = 0; i < 4; i++) sites[i] = Make("mine");
            var workers = new SimpleObjectPool<PawnGatherer>(5, "UnitContainer");
            var soldiers = new SimpleObjectPool<CombatUnit>(8, "Defenders");
            workers.items.CopyTo(allies, 0); soldiers.items.CopyTo(allies, 5);
            foreach (var p in workers.items)
            {
                p.load = Make("log", p.transform); p.load.sortingLayerName = "VFX";
            }
            enemies = new(25, "EnemyContainer"); lights = new(24, "BeaconContainer"); effects = new(128, "VFX");
            foreach (var b in lights.items)
            {
                b.Init(Art.Get("circle"));
                var r = b.GetComponent<SpriteRenderer>(); r.sprite = Art.Get("beacon"); r.sortingLayerName = "Structures";
            }
            ads = gameObject.AddComponent<AdManager>();
            ads.flare.AddListener(() => { if (Running && !usedFlare) { usedFlare = true; flare = 8; } });
            ads.caravan.AddListener(() => { if (Running && !usedWood) { usedWood = true; wood += 50; } });
            ads.revive.AddListener(() =>
            {
                if (state != State.Defeat || remaining <= 0 || remaining >= 30 || revived) return;
                revived = true; fuel = MaxFuel * .45f; stun = 3; state = State.Playing; hud.Refresh();
            });
            Guide = new FirstNight(this); hud = gameObject.AddComponent<Hud>(); hud.Init(this); Preview();
        }
        void Persist() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(save)); PlayerPrefs.Save(); }
        public void ResetProgress()
        {
            if (state != State.Prep) return;
            save = new Profile();
            number = save.unlocked;
            Persist();
            Preview();
        }
        public void Upgrade(int i)
        {
            int cost = data.upgradeCost * (Level(i) + 1);
            if (state != State.Prep || save.embers < cost || Level(i) >= 5) return;
            save.embers -= cost; save.levels[i]++; Persist(); hud.Refresh();
            audioPlayer.Play(Cue.Upgrade);
        }
        public void Preview()
        {
            Guide.Skip(); ClearSelection(); Priority = null;
            Boss = null;
            state = State.Prep; night = data.nights[number - 1]; pan.transform.position = new Vector3(0, 0, -10);
            pan.SnapToCampfire(); board.Generate(night, Plan); lights.Clear(); enemies.Clear(); effects.Clear();
            foreach (var u in allies) u.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                sites[i].enabled = night.cliffs || night.towers;
                sites[i].sprite = Art.Get(night.towers ? "tower" : "mine");
                sites[i].transform.position = new Vector2(i < 2 ? -3 : 3, i % 2 == 0 ? -5 : 5);
            }
            int radius = night.size / 2 - 1;
            Vector2 grove = Vector2.zero;
            for (int i = 0; i < trees.Length; i++)
            {
                var r = trees[i]; r.enabled = i < night.trees;
                if (!r.enabled) continue;
                // Keep starter trees close. Group the rest in groves with scattered outliers.
                if (i >= 12 && (i - 12) % 9 == 0)
                    grove = Plan.groves[((i - 12) / 9) % Plan.groves.Length];
                int attempts = 0;
                Vector2 p;
                do
                {
                    if (i >= 12 && (i - 12) % 9 < 7 && attempts++ < 24)
                    {
                        p = grove + new Vector2(Random.Range(-4, 5), Random.Range(-4, 5));
                        continue;
                    }
                    int edge = i < 12 ? 4 : radius;
                    p = number == 1 && i == 0 ? Vector2.up * 3 : new Vector2(Random.Range(-edge, edge + 1), Random.Range(-edge, edge + 1));
                } while (p.magnitude < 2.4f || !board.Open(p) || Occupied(p, i));
                r.transform.position = p;
            }
            wildlife.Scatter(radius, p => board.Meadow(p) && !Occupied(p, trees.Length));
            fuel = MaxFuel; Pulse(); dark.enabled = true; hud.Refresh();
        }
        bool Occupied(Vector2 p, int limit)
        {
            for (int i = 0; i < limit; i++) if (trees[i].enabled && Vector2.Distance(trees[i].transform.position, p) < .9f) return true;
            foreach (var s in sites) if (s.enabled && Vector2.Distance(s.transform.position, p) < .9f) return true;
            foreach (var b in lights.items) if (b.gameObject.activeSelf && Vector2.Distance(b.transform.position, p) < 1) return true;
            return false;
        }
        internal int Attempt { get; private set; }

        internal void DoubleEmbers(int attempt)
        {
            if (attempt != Attempt || state != State.Victory || doubled) return;
            doubled = true;
            save.embers += earned;
            Persist();
            hud.Refresh();
        }

        public void Begin()
        {
            Attempt++;
            Guide.Skip(); ClearSelection(); Priority = null;
            state = State.Playing; choosing = usedFlare = usedWood = revived = doubled = false;
            remaining = night.seconds; perk = -1; mode = 0; flare = stun = sparks = 0; towerClock = 5;
            wood = 25 + Level(5) * data.supplies; gold = save.gold + 20 + Level(5) * data.supplies;
            Hire(0, true); Hire(0, true); Hire(1, true); Hire(2, true); Hire(2, true);
            waves.Reset(); hud.Refresh();
        }
        public static readonly string[] Roles = { "pawn", "archer", "knight", "guardian", "healer", "ranger" };
        public static readonly int[] UnlockNight = { 1, 1, 1, 13, 37, 61 };
        public int Price(int kind) => kind switch
        {
            0 => data.pawn, 1 => data.archer, 2 => data.knight, 3 => 40, 4 => 35, 5 => 45,
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
        };
        public void Hire(int kind, bool free = false)
        {
            if (kind < 0 || kind >= Roles.Length || save.unlocked < UnlockNight[kind]) return;
            int price = Price(kind);
            if (!Running) return;
            if (!free && Guide.Active && !(Guide.Current == FirstNight.Step.Archer && kind == 1)) return;
            if (Count >= 30) { hud.Notify("Unit limit reached."); return; }
            if (!free && (kind == 0 ? wood : gold) < price) { hud.Notify(kind == 0 ? "Need wood. Tap a tree to send a pawn." : "Need gold. Defeat enemies to earn more."); return; }
            for (int i = kind == 0 ? 0 : 5; i < (kind == 0 ? 5 : 13); i++)
            {
                var u = allies[i]; if (u.gameObject.activeSelf) continue;
                if (!free) { if (kind == 0) wood -= price; else gold -= price; }
                u.gameObject.SetActive(true);
                Vector2 p = Quaternion.Euler(0, 0, 137 * i) * Vector3.right;
                int health = kind switch { 0 => 45, 1 => 70, 2 => 140 + Level(4) * data.plateHealth,
                    3 => 240, 4 => 65, _ => 80 };
                u.Init(this, Roles[kind], p, health);
                if (!free) audioPlayer.Play(Cue.Recruit);
                if (u is PawnGatherer worker)
                {
                    worker.cargo = 0; worker.tree = worker.order = null; worker.load.enabled = false;
                }
                else
                {
                    if (!free && kind == 1) Guide.Recruited();
                    var c = (CombatUnit)u; c.Assign(p * (c.bow ? 1.3f : 2), false);
                }
                return;
            }
            hud.Notify(kind == 0 ? "All five pawn slots are full." : "All eight defender slots are full.");
        }
        public bool Lit(Vector2 p)
        {
            return flare > 0 || PermanentLight(p);
        }
        public bool PermanentLight(Vector2 p)
        {
            if (fire.Contains(p)) return true;
            foreach (var b in lights.items) if (b.gameObject.activeSelf && b.hp > 0 && b.Contains(p)) return true;
            return false;
        }
        public SpriteRenderer ClosestTree(Vector2 p, bool manual = false)
        {
            float best = manual ? .85f : 100;
            SpriteRenderer result = null;
            foreach (var r in trees)
            {
                if (!r.enabled) continue;
                float d = Vector2.Distance(p, r.transform.position);
                if (!manual)
                {
                    bool claimed = false;
                    for (int i = 0; i < 5; i++)
                    {
                        var pawn = (PawnGatherer)allies[i];
                        if (pawn.gameObject.activeSelf && (pawn.tree == r || pawn.order == r)) { claimed = true; break; }
                    }
                    if (claimed) continue;
                }
                if (d < best && (manual || Lit(r.transform.position))) { best = d; result = r; }
            }
            return result;
        }
        public EnemyController NearestEnemy(Vector2 p, float range)
        {
            if (Priority && Priority.gameObject.activeSelf && Vector2.Distance(p, Priority.P) < range) return Priority;
            EnemyController best = null;
            foreach (var e in enemies.items) if (e.gameObject.activeSelf)
                {
                    float d = Vector2.Distance(p, e.P);
                    if (d < range) { range = d; best = e; }
                }
            return best;
        }
        public float BeaconRadius => (3.5f + Level(2) * data.oilRadius) * night.visibility;
        public bool CanPlaceBeacon(Vector2 p) =>
            wood >= data.beacon && board.Open(p) && p.sqrMagnitude >= 1 &&
            !Occupied(p, trees.Length) && Active(lights.items) < lights.items.Length;

        public void Tap(Vector2 p)
        {
            if (!Running || hud.MenuOpen) return;
            if (Guide.Current == FirstNight.Step.Refuel && p.magnitude < .66f) { Refuel(); return; }
            if (Guide.Active && Guide.Current != FirstNight.Step.Tree) return;
            if (hud.CloseTray()) return;
            if (!board.Open(p)) { hud.Notify("Choose open ground."); return; }
            if (!Guide.Active && mode == 0)
            {
                // Hit testing uses the nearest sprite, independent of the combat priority.
                UnitController hit = null;
                float distanceToTap = .58f;
                foreach (var e in enemies.items) if (e.gameObject.activeSelf && Vector2.Distance(e.P, p) < distanceToTap)
                    {
                        hit = e; distanceToTap = Vector2.Distance(e.P, p);
                    }
                foreach (var ally in allies) if (ally is CombatUnit && ally.gameObject.activeSelf && Vector2.Distance(ally.P, p) < distanceToTap)
                    {
                        hit = ally; distanceToTap = Vector2.Distance(ally.P, p);
                    }
                if (hit is EnemyController foe)
                {
                    Priority = Priority == foe ? null : foe;
                    if (Priority) audioPlayer.Play(Cue.Order);
                    ClearSelection();
                    hud.Notify(Priority ? "Target marked. Defenders focus it when in range." : "Target cleared.");
                    return;
                }
                if (hit is CombatUnit defender)
                {
                    Selected = Selected == defender ? null : defender;
                    hud.Notify("");
                    return;
                }
                if (Selected)
                {
                    if (Selected.bow && !PermanentLight(p)) { hud.Notify("Choose a lit spot for ranged defenders"); return; }
                    audioPlayer.Play(Cue.Order);
                    Selected.Assign(p); hud.Notify(""); hud.MarkDestination(p); ClearSelection(); return;
                }
                if (p.magnitude < .66f) { Refuel(); return; }
            }
            if (mode == 1)
            {
                if (!CanPlaceBeacon(p))
                {
                    hud.Notify(wood < data.beacon ? "Not enough wood" :
                        Active(lights.items) == lights.items.Length ? "Beacon limit reached" : "Choose a clear spot away from the fire.");
                    return;
                }
                var b = lights.Take(); if (!b) { hud.Notify("Beacon limit reached"); return; }
                wood -= data.beacon; b.transform.position = p; b.hp = 60 + Level(2) * data.oilHealth;
                b.Set(BeaconRadius); hud.CancelPlacement();
                audioPlayer.Play(Cue.Build);
                return;
            }
            if (night.cliffs && Lit(p)) foreach (var s in sites)
                    if (s.enabled && Vector2.Distance(s.transform.position, p) < .8f) { s.enabled = false; gold += 30; hud.Gain(p, 30, true); return; }
            var t = ClosestTree(p, true);
            if (!t) return;
            PawnGatherer best = null;
            int bestPriority = int.MaxValue;
            float distance = float.PositiveInfinity;
            foreach (var u in allies)
            {
                if (!(u is PawnGatherer pawn) || !pawn.gameObject.activeSelf) continue;
                // A repeated tap acknowledges the existing job without restarting the chop.
                if (pawn.tree == t || pawn.order == t)
                {
                    Spark(t.transform.position);
                    Guide.Ordered();
                    return;
                }
                bool busy = (pawn.tree && pawn.tree.enabled) || (pawn.order && pawn.order.enabled);
                int priority = pawn.cargo > 0 ? 2 : busy ? 1 : 0;
                float d = Vector2.SqrMagnitude(pawn.P - (Vector2)t.transform.position);
                if (priority > bestPriority || (priority == bestPriority && d >= distance)) continue;
                best = pawn;
                bestPriority = priority;
                distance = d;
            }
            if (!best) { hud.Notify("Hire a pawn to gather wood"); return; }
            best.tree = null;
            best.order = t;
            audioPlayer.Play(Cue.Order);
            Spark(t.transform.position);
            Guide.Ordered();
        }
        public void Refuel()
        {
            if (!Running || Guide.Active && Guide.Current != FirstNight.Step.Refuel) return;
            if (wood < data.refuel) { hud.Notify("Need wood. Tap a tree or claim +50 wood."); return; }
            if (fuel >= MaxFuel) { hud.Notify("Campfire fuel is full."); return; }
            Guide.Fueled();
            audioPlayer.Play(Cue.Refuel);
            hud.Notify($"Campfire refueled • {data.refuel} wood used");
            hud.MarkDestination(fire.transform.position);
            wood -= data.refuel; fuel = Mathf.Min(MaxFuel, fuel + MaxFuel * data.refill / 100);
        }
        void Pulse() => fire.Set((5.4f + Level(0) * data.hearthRadius) * Mathf.Clamp01(fuel / MaxFuel));
        public void Pick(int i)
        {
            if (!choosing) return;
            perk = cards[i]; choosing = false;
            if (perk == 0) fuel = Mathf.Min(MaxFuel, fuel + .35f * MaxFuel);
            if (perk == 4) wood += 45;
            hud.Refresh();
        }
        Wildlife wildlife;
        void Update()
        {
            if (state == State.Prep && !hud.MenuOpen) wildlife.Tick(Time.deltaTime);
            if (Running) Tick(Time.deltaTime);
        }
        public void Tick(float dt)
        {
            if (!Running || Guide.Paused || hud.MenuOpen) return;
            wildlife.Tick(dt);
            remaining = Mathf.Max(0, remaining - dt); flare -= dt; stun -= dt;
            if (remaining <= 0 && BossPending)
            {
                Guide.Skip(); state = State.Defeat;
                ads.ShowInterstitial_GameOver(); hud.Refresh(); return;
            }
            fuel -= data.burn * night.wind * (1 - Level(0) * data.hearthSavings) * dt;
            dark.enabled = flare <= 0; Pulse();
            if ((sparks -= dt) <= 0) { Spark(Vector2.up * .3f); sparks = .18f; }
            waves.Tick(this, dt);
            foreach (var b in lights.items) if (b.gameObject.activeSelf) b.Tick(dt);
            foreach (var u in allies) if (u.gameObject.activeSelf) u.Tick(dt);
            foreach (var e in enemies.items) if (e.gameObject.activeSelf) e.Tick(dt);
            foreach (var e in effects.items) if (e.gameObject.activeSelf) e.Tick(this, dt);
            if (night.towers && (towerClock -= dt) <= 0 && stun <= 0)
            {
                towerClock = 3;
                foreach (var s in sites) foreach (var u in allies)
                        if (u.gameObject.activeSelf && Vector2.Distance(s.transform.position, u.P) < 3) { u.Hurt(8); break; }
            }
            Guide.Observe();
            if (remaining <= 0 || fuel <= 0)
            {
                Guide.Skip();
                state = remaining <= 0 ? State.Victory : State.Defeat;
                if (state == State.Victory)
                {
                    earned = night.finale ? 25 : 10; save.embers += earned;
                    save.unlocked = Mathf.Max(save.unlocked, Mathf.Min(data.Count, number + 1));
                    save.gold = Mathf.Max(0, gold - 20 - Level(5) * data.supplies); Persist();
                }
                ads.ShowInterstitial_GameOver(); hud.Refresh(); return;
            }
            if (perk < 0 && remaining <= night.seconds * .5f)
            {
                choosing = true;
                do { for (int i = 0; i < 3; i++) cards[i] = Random.Range(0, 5); }
                while (cards[0] == cards[1] || cards[1] == cards[2] || cards[0] == cards[2]);
                hud.Refresh();
            }
        }
        Effect Fx(Vector2 p, Sprite sprite, float duration, Color color)
        {
            var e = effects.Take(); if (!e) return null;
            e.transform.SetPositionAndRotation(p, Quaternion.identity); e.transform.localScale = Vector3.one;
            var r = e.GetComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingLayerName = "VFX"; r.color = color;
            e.time = duration; e.target = null; e.sequence = null; return e;
        }
        public void Finish(Vector2 pos, bool explosion, float scale, Sprite[][] defeat = null)
        {
            var sequence = defeat ?? CharacterArt.Get(explosion ? "blast" : "death");
            float fps = defeat == null ? 14 : 10;
            var e = Fx(pos, sequence[0][0], sequence.Length * sequence[0].Length / fps, Color.white);
            if (!e) return;
            e.sequence = sequence; e.sequenceFps = fps;
            e.transform.localScale = Vector3.one * scale;
        }
        public void Number(Vector2 p, float damage) => Fx(p + Vector2.up * .4f, digits[Mathf.Clamp((int)damage, 0, 99)], .55f, Color.white);
        public void Heal(UnitController unit, float amount)
        {
            float restored = Mathf.Min(amount, unit.MaxHealth - unit.hp);
            unit.hp += restored;
            Fx(unit.P + Vector2.up * .4f, digits[Mathf.CeilToInt(restored)], .55f, Color.green);
        }
        public void Spark(Vector2 p)
        {
            var e = Fx(p + Random.insideUnitCircle * .16f, Art.Get("white"), .6f, new Color(1, .65f, .18f));
            if (e) e.transform.localScale = Vector3.one * .075f;
        }
        public void Shoot(Vector2 p, UnitController enemy, float damage, float pierceRange = 0)
        {
            audioPlayer.Play(Cue.Arrow);
            var e = Fx(p, Art.Get("arrow"), 2, enemy is EnemyController && perk == 2 ? Color.red : Color.white);
            if (e) { e.target = enemy; e.life = enemy.life; e.damage = damage; e.origin = p; e.pierceRange = pierceRange; }
            else enemy.Hurt(damage);
        }
    }
}
