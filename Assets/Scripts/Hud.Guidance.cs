using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using Step = Torchlight.FirstNight.Step;
namespace Torchlight
{
    public partial class Hud
    {
        Text guideStart, skip, next;
        SpriteRenderer ghost, coverage, destination;
        bool hidCursor;
        float destinationUntil;
        Image fuelBar;
        Camera world;

        readonly Image[] bars = new Image[38];
        readonly Text[] gains = new Text[12];
        readonly Vector2[] origins = new Vector2[12];
        readonly float[] ages = new float[12];
        readonly string[] woodGains = new string[64];
        int cursor;
        string notice;
        float expires;
        SpriteRenderer castRing, bossRing;
        Text bossLabel;
        Image bossHealth, crest;
        readonly Sprite[] crests = new Sprite[40];
        SpriteRenderer focus, reach, range, marker;
        static readonly Color Red = new Color32(255, 92, 72, 255), Mint = new Color32(92, 246, 184, 255);
        public void Notify(string message) { notice = message; expires = Time.time + 2.6f; }
        public void Gain(Vector2 pos, int amount, bool gold)
        {
            int i = cursor++ % gains.Length;
            origins[i] = pos + Vector2.right * (i % 2 == 0 ? .55f : -.55f); ages[i] = 1.25f;
            resourceIcons[i].sprite = icons[gold ? Coin : Log];
            gains[i].text = woodGains[Mathf.Clamp(amount, 0, 63)];
            gains[i].color = gold ? Gold : Mint;
        }
        public void MarkDestination(Vector2 pos)
        {
            destination.transform.position = pos; destinationUntil = Time.time + 1.2f;
        }
        Image Pointer(Color color)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    int dx = Mathf.Abs(x - 16);
                    bool inside = y < 15 ? dx <= 6 : dx <= 31 - y;
                    tex.SetPixel(x, y, inside ? (dx >= (y < 15 ? 5 : 29 - y) || y < 2 ? Ink : color) : Color.clear);
                }
            tex.filterMode = FilterMode.Point; tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), Vector2.one * .5f);
            return Picture(root, sprite, 0, 0, .08f, .048f);
        }
        void InitGuidance()
        {
            world = Camera.main;
            for (int i = 0; i < 64; i++) woodGains[i] = "+" + i;
            for (int i = 0; i < bars.Length; i++)
            {
                var bg = Box("Health", root, 0, 0, .05f, .012f);
                var image = bg.gameObject.AddComponent<Image>(); image.color = Ink; image.raycastTarget = false;
                bars[i] = Box("HP", bg, .02f, .16f, .96f, .68f).gameObject.AddComponent<Image>();
                bars[i].raycastTarget = false; bg.gameObject.SetActive(false);
            }
            for (int i = 0; i < gains.Length; i++)
            {
                gains[i] = Label("", 0, 0, .085f, .058f, 26);
                gains[i].gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
                var parent = (RectTransform)gains[i].transform.parent;
                var backing = parent.gameObject.AddComponent<Image>();
                backing.color = new Color32(16, 28, 41, 210); backing.raycastTarget = false;
                resourceIcons[i] = Picture(parent, icons[Log], 0, 0, .4f, 1);
                gains[i].rectTransform.anchorMin = new Vector2(.36f, .05f);
                Show(gains[i], false);
            }
            var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                    tex.SetPixel(x, y, new Color(1, 1, 1, d > 123 && d < 127 ? 1 : d < 124 ? .07f : 0));
                }
            tex.Apply(false, true);
            var ring = Sprite.Create(tex, new Rect(0, 0, 256, 256), Vector2.one * .5f, 256, 0, SpriteMeshType.FullRect);
            SpriteRenderer MakeRing(string name, Color color)
            {
                var r = new GameObject(name).AddComponent<SpriteRenderer>();
                r.sprite = ring; r.sortingLayerName = "UI"; r.color = color; r.enabled = false; return r;
            }
            castRing = MakeRing("Boss attack", Red);
            bossRing = MakeRing("Boss", Gold);
            bossLabel = Label("", .21f, .713f, .58f, .063f, 23, null, true);
            bossLabel.rectTransform.anchorMin = new Vector2(.14f, .14f);
            var banner = (RectTransform)bossLabel.transform.parent;
            var backdrop = banner.gameObject.AddComponent<Image>();
            backdrop.color = Ink; backdrop.raycastTarget = false;
            for (int i = 0; i < 10; i++) crests[i] = Art.Get("crest" + i);
            // The route can show several bosses without loading their animation sheets.
            var portraits = Resources.Load<Texture2D>("Bosses/Portraits");
            for (int i = 0; i < 30; i++)
                crests[10 + i] = Sprite.Create(portraits, new Rect(i % 6 * 64, (4 - i / 6) * 64, 64, 64),
                    Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect);
            crest = Picture(banner, crests[0], .01f, .06f, .125f, .97f);
            crest.color = Gold;
            bossHealth = Box("Boss HP", banner, 0, 0, 1, .1f).gameObject.AddComponent<Image>();
            bossHealth.color = Red; bossHealth.raycastTarget = false;
            focus = MakeRing("Priority", Red); reach = MakeRing("Melee", Gold);
            range = MakeRing("Defense range", Mint); marker = MakeRing("Guide", Color.white);
            // Four red sight marks distinguish priority from a defender's range ring.
            var sight = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float dx = Mathf.Abs(x - 31.5f), dy = Mathf.Abs(y - 31.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool visible = dist >= 23 && dist < 26 || Mathf.Min(dx, dy) < 2 && dist > 16;
                    sight.SetPixel(x, y, visible ? Color.white : Color.clear);
                }
            sight.Apply(false, true);
            focus.sprite = Sprite.Create(sight, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);
            ghost = MakeRing("Place beacon", new Color(1, 1, 1, .85f));
            ghost.sprite = Art.Get("beacon");
            ghost.sortingOrder = 2;
            coverage = MakeRing("Beacon coverage", Mint);
            destination = MakeRing("Destination", Mint);
            threat = Pointer(Red); hand = Pointer(Gold);
            hint = Label("", .18f, .782f, .64f, .085f, 26, null, true);
            var hintBackground = hint.transform.parent.gameObject.AddComponent<Image>(); hintBackground.color = Ink; hintBackground.raycastTarget = false;
            skip = Label("Skip", .025f, .782f, .14f, .085f, 23, () => { CloseTray(); g.Guide.Skip(); });
            next = Label("Got it", .835f, .782f, .14f, .085f, 24, g.Guide.Next, true);
            InitActions();
        }
        public void PreviewBeacon(Vector2 point, bool replaceMouse)
        {
            if (g.mode != 1 || tray.gameObject.activeSelf)
            {
                HideBeacon();
                return;
            }
            bool valid = g.CanPlaceBeacon(point);
            ghost.transform.position = point;
            ghost.sprite = Art.Torches[(int)(Time.time * 9) % Art.Torches.Length];
            ghost.color = valid ? Color.white : new Color(1, .22f, .22f, .88f);
            ghost.enabled = true;
            coverage.color = valid ? Mint : Red;
            Ring(coverage, ghost.transform, g.BeaconRadius);
            if (replaceMouse && Cursor.visible)
            {
                Cursor.visible = false;
                hidCursor = true;
            }
            else if (!replaceMouse) RestoreMouse();
        }
        void RestoreMouse()
        {
            if (!hidCursor) return;
            Cursor.visible = true;
            hidCursor = false;
        }
        public void HideBeacon()
        {
            if (ghost) ghost.enabled = false;
            if (coverage) coverage.enabled = false;
            RestoreMouse();
        }
        public void CancelPlacement()
        {
            g.mode = 0;
            HideBeacon();
            Notify("");
        }
        void OnDisable() => HideBeacon();
        void OnApplicationFocus(bool focused)
        {
            if (!focused) RestoreMouse();
        }
        void ResetGuidance()
        {
            castRing.enabled = bossRing.enabled = false;
            Show(bossLabel, false);
            marker.enabled = focus.enabled = range.enabled = reach.enabled = destination.enabled = false;
            destinationUntil = 0; modal.gameObject.SetActive(false); CloseTray(); HideBeacon();
            if (g.state != GameManager.State.Prep) return;
            notice = null;
            for (int i = 0; i < ages.Length; i++) { ages[i] = 0; Show(gains[i], false); }
        }
        void Place(RectTransform r, Vector2 pos)
        {
            Vector2 screen = Vector2.Scale(world.WorldToViewportPoint(pos), new Vector2(Screen.width, Screen.height));
            Vector2 uv = (screen - safe.min) / safe.size;
            Vector2 half = (r.anchorMax - r.anchorMin) * .5f;
            bool visible = uv.y > .14f && uv.y < .85f && uv.x > 0 && uv.x < 1;
            r.gameObject.SetActive(visible);
            if (!visible) return;
            uv.x = Mathf.Clamp(uv.x, half.x, 1 - half.x);
            r.anchorMin = uv - half; r.anchorMax = uv + half;
        }
        void Health(UnitController unit, int index)
        {
            var fill = bars[index]; var bg = (RectTransform)fill.transform.parent;
            if (!unit.gameObject.activeSelf || unit.hp >= unit.MaxHealth) { bg.gameObject.SetActive(false); return; }
            Place(bg, unit.P + Vector2.up * (.83f * unit.transform.localScale.x));
            fill.color = unit is EnemyController ? Red : Mint;
            fill.rectTransform.anchorMax = new Vector2(.02f + .96f * Mathf.Clamp01(unit.hp / unit.MaxHealth), .84f);
        }
        static void Ring(SpriteRenderer r, Transform t, float radius)
        {
            r.enabled = t != null;
            if (!t) return;
            r.transform.position = t.position; r.transform.localScale = Vector3.one * 2 * radius;
        }
        void UpdateGuidance()
        {
            var boss = g.Boss;
            bool alive = boss != null && !boss.Defeated;
            Show(bossLabel, alive);
            Ring(bossRing, alive ? boss.body.transform : null, .94f);
            castRing.enabled = alive && boss.Casting && boss.Radius > 0;
            if (alive)
            {
                bossLabel.text = boss.Name;
                int bossId = BossFight.IndexFor(g.number);
                crest.sprite = crests[bossId];
                crest.color = bossId < 10 ? Gold : Color.white;
                bossHealth.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(boss.body.hp / boss.body.MaxHealth), .1f);
                castRing.transform.position = boss.Center;
                castRing.transform.localScale = Vector3.one * 2 * boss.Radius;
                castRing.color = Color.Lerp(Red, Gold, Mathf.PingPong(Time.time * 3, 1));
            }
            var guide = g.Guide;
            var step = guide.Current;
            Show(next, step == Step.Goal); Show(skip, guide.Active);
            float fuel = Mathf.Clamp01(g.fuel / g.MaxFuel);
            fuelBar.rectTransform.anchorMax = new Vector2(fuel, 1);
            fuelBar.color = fuel <= .3f ? Red : fuel <= .6f ? Gold : Mint;
            var unit = g.Selected;
            Ring(marker, step == Step.Tree && guide.Tree ? guide.Tree.transform : unit ? unit.transform : null, step == Step.Tree ? .8f : .54f);
            Ring(range, unit ? unit.transform : null, unit ? unit.Range : 0);
            Ring(reach, unit && !unit.bow && unit.role != "healer" ? unit.transform : null, CombatUnit.Reach);
            Ring(focus, g.Priority ? g.Priority.transform : null, .63f);
            int index = 0;
            foreach (var u in g.allies) Health(u, index++);
            EnemyController danger = null;
            float nearest = float.MaxValue;
            foreach (var e in g.enemies.items)
            {
                Health(e, index++);
                if (!e.gameObject.activeSelf || e.P.sqrMagnitude >= nearest) continue;
                danger = e; nearest = e.P.sqrMagnitude;
            }
            for (int i = 0; i < ages.Length; i++)
            {
                if (ages[i] <= 0) continue;
                ages[i] -= Time.deltaTime;
                if (ages[i] <= 0) Show(gains[i], false);
                else Place((RectTransform)gains[i].transform.parent, origins[i] + Vector2.up * (1.98f - ages[i]));
            }
            float wave = (Mathf.Sin(Time.unscaledTime * 6) + 1) * .5f;
            marker.color = Color.Lerp(Color.white, Mint, wave);
            marker.transform.localScale *= 1 + .08f * wave;
            destination.enabled = Time.time < destinationUntil;
            destination.transform.localScale = Vector3.one * (.55f + wave * .35f);
            fireIcon.color = fuel <= .3f ? Color.Lerp(Color.red, Color.white, wave) : Color.white;
            fireIcon.transform.localScale = Vector3.one * (fuel <= .3f ? 1 + .18f * wave : 1);
            UpdateButtons();
            threat.enabled = alerts && danger && !MenuOpen;
            if (threat.enabled)
            {
                // Keep the arrow at the edge of the playable viewport, pointing from the camera.
                Vector2 dir = danger.P - (Vector2)world.transform.position;
                if (dir.sqrMagnitude < .001f) dir = Vector2.up;
                Vector2 uv = Vector2.one * .5f + new Vector2(dir.x / safe.width, dir.y / safe.height)
                    / Mathf.Max(Mathf.Abs(dir.x) / (.44f * safe.width), Mathf.Abs(dir.y) / (.32f * safe.height));
                if (uv.x >= dock.anchorMin.x - .03f)
                    uv.y = Mathf.Max((tray.gameObject.activeSelf ? tray : dock).anchorMax.y + .04f, uv.y);
                Point(threat, uv, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
            }
            hand.enabled = step == Step.Tree || step == Step.Refuel || step == Step.Archer;
            if (hand.enabled)
            {
                RectTransform target = step == Step.Refuel ? (RectTransform)main[1].transform :
                    recruits.gameObject.activeInHierarchy ? (RectTransform)hires[1].transform : (RectTransform)main[2].transform;
                var bounds = panels[0];
                Vector2 uv = (Vector2)bounds.InverseTransformPoint(target.TransformPoint(new Vector3(0, target.rect.height * .5f))) / bounds.rect.size + Vector2.one * .5f;
                if (step == Step.Tree && guide.Tree)
                {
                    Vector2 screen = Vector2.Scale(world.WorldToViewportPoint(guide.Tree.transform.position), new Vector2(Screen.width, Screen.height));
                    uv = (screen - safe.min) / safe.size - Vector2.up * .085f;
                }
                uv.y += step == Step.Tree ? -.012f * wave : .023f + .012f * wave;
                Point(hand, uv, step == Step.Tree ? 0 : 180);
            }
            hint.text = guide.Active ? guide.Tip() : alive && boss.Casting ? boss.Warning :
                Time.time < expires ? notice : g.BossPending && !alive ? "Boss arrives at 01:00" : "";
            Show(hint, !string.IsNullOrEmpty(hint.text));
        }
        static void Point(Image image, Vector2 uv, float angle)
        {
            var r = image.rectTransform;
            r.anchorMin = uv - new Vector2(.04f, .024f);
            r.anchorMax = uv + new Vector2(.04f, .024f);
            r.localEulerAngles = Vector3.forward * angle;
        }
    }
}
