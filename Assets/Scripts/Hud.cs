using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
namespace Torchlight
{
    public partial class Hud : MonoBehaviour
    {
        GameManager g;
        Font font;
        RectTransform root;
        readonly RectTransform[] panels = new RectTransform[3];
        readonly string[] percent = new string[101];
        readonly Text[] stats = new Text[6];
        readonly string[] numbers = new string[10000], times = new string[211];
        Text title, balance, hint, result, bonus, revive;
        readonly Text[] upgrades = new Text[6], choices = new Text[3];
        readonly string[] names = { "Hearth", "Axes", "Beacon oil", "Quiver", "Knight plate", "Supplies" };
        readonly string[] perks = { "+35% fuel", "Double chop speed", "Fire arrows", "Half attack damage", "+45 wood" };
        static readonly Color Ink = new Color32(16, 28, 41, 246), Gold = new Color32(255, 201, 100, 255), Teal = new Color32(35, 99, 97, 255);
        RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = new Vector2(x, y); r.anchorMax = new Vector2(x + w, y + h);
            r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }
        Text Label(string value, float x, float y, float w, float h, int size, UnityAction action = null, bool accent = false)
        {
            var r = Box(value, root, x, y, w, h);
            if (action != null)
            {
                var bg = r.gameObject.AddComponent<Image>(); bg.sprite = icons[3]; bg.type = Image.Type.Sliced;
                bg.color = accent ? new Color(1, .95f, .76f) : Color.white;
                var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(action);
            }
            var t = Box("Label", r, .02f, .05f, .96f, .9f).gameObject.AddComponent<Text>();
            t.font = font; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 8; t.resizeTextMaxSize = size; t.fontSize = size;
            t.color = accent ? Color.white : Gold; t.raycastTarget = false; if (action != null) t.color = Ink; t.text = value; return t;
        }
        public void Init(GameManager game)
        {
            g = game; font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            new GameObject("Input", typeof(EventSystem), typeof(StandaloneInputModule));
            string[] labels = { "Canvas_HUD", "Canvas_Upgrades", "Canvas_GameOver" };
            for (int i = 0; i < 3; i++)
            {
                var canvas = new GameObject(labels[i], typeof(Canvas)).GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scale = canvas.gameObject.AddComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution = new Vector2(720, 1280); scale.matchWidthOrHeight = .5f;
                canvas.gameObject.AddComponent<GraphicRaycaster>();
                panels[i] = Box("Safe Area", canvas.transform, 0, 0, 1, 1);
            }
            Layout();
            root = panels[0];
            LoadInterface();
            for (int i = 0; i <= 100; i++) percent[i] = i + "%";
            for (int i = 0; i < numbers.Length; i++) numbers[i] = i.ToString();
            for (int i = 0; i < times.Length; i++) times[i] = $"{i / 60:00}:{i % 60:00}";
            InitGuidance();
            root = panels[1];
            Box("Shade", root, 0, 0, 1, 1).gameObject.AddComponent<Image>().color = new Color(0, .04f, .08f, .88f);
            title = Label("", .04f, .71f, .92f, .25f, 49);
            balance = Label("", 0, .59f, 1, .10f, 29);
            for (int i = 0; i < 6; i++)
            {
                int id = i;
                upgrades[i] = Label("", .05f + i % 2 * .46f, .49f - i / 2 * .093f, .44f, .082f, 27, () => g.Upgrade(id));
            }
            for (int i = 0; i < 3; i++)
            {
                int id = i;
                choices[i] = Label("", .09f, .55f - i * .14f, .82f, .115f, 34, () => g.Pick(id), true);
            }
            Label("Keep the fire lit until 00:00. Pawns gather wood.\nKnights and archers fight automatically.", .02f, .215f, .96f, .078f, 24);
            guideStart = Label("Learn to play   •   Guided Night 1", .1f, .143f, .8f, .061f, 26, g.StartGuide, true);
            Label("<", .05f, .045f, .14f, .088f, 40, () => Change(-1));
            Label("Start night", .21f, .045f, .58f, .088f, 36, () => { if (!g.choosing) g.Begin(); }, true);
            Label(">", .81f, .045f, .14f, .088f, 40, () => Change(1));
            root = panels[2];
            Box("Shade", root, 0, 0, 1, 1).gameObject.AddComponent<Image>().color = Ink;
            result = Label("", 0, .56f, 1, .26f, 52);
            bonus = Label("Double embers", .12f, .43f, .76f, .09f, 34, g.ads.ShowRewarded_DoubleEmbers);
            revive = Label("First light  +45% fuel", .12f, .43f, .76f, .09f, 34, g.ads.ShowRewarded_FirstLight);
            Label("Camp hub", .12f, .29f, .76f, .1f, 34, () => { if (g.state == GameManager.State.Victory) g.number = Mathf.Min(60, g.number + 1); g.Preview(); }, true);
        }
        void Change(int d) { if (!g.choosing) { g.number = Mathf.Clamp(g.number + d, 1, g.save.unlocked); g.Preview(); } }
        Rect safe;
        void Layout()
        {
            safe = Screen.safeArea;
            Vector2 size = new Vector2(Screen.width, Screen.height);
            foreach (var p in panels) { p.anchorMin = safe.min / size; p.anchorMax = safe.max / size; }
        }
        static void Show(Text t, bool visible) => t.transform.parent.gameObject.SetActive(visible);
        public void Refresh()
        {
            panels[0].gameObject.SetActive(g.Running);
            panels[1].gameObject.SetActive(g.choosing || g.state == GameManager.State.Prep);
            panels[2].gameObject.SetActive(g.state == GameManager.State.Victory || g.state == GameManager.State.Defeat);
            title.text = g.choosing ? "MIDNIGHT\nChoose one perk" : $"TORCHLIGHT RELAY\nSurvive Until Dawn\n\n{g.night.biome}  /  {g.number:00}";
            balance.text = g.choosing ? "" : $"{g.save.embers} embers    /    {g.save.gold} banked gold\nCamp upgrades";
            for (int i = 0; i < 6; i++)
            {
                Show(upgrades[i], !g.choosing);
                upgrades[i].text = names[i] + "  " + g.Level(i) + "\n" + (g.Level(i) == 5 ? "MAX" : (g.Level(i) + 1) * g.data.upgradeCost + " embers");
            }
            for (int i = 0; i < 3; i++) { Show(choices[i], g.choosing); choices[i].text = perks[g.cards[i]]; }
            for (int i = 12; i < panels[1].childCount; i++) panels[1].GetChild(i).gameObject.SetActive(!g.choosing);
            Show(guideStart, !g.choosing && g.number == 1);
            ResetGuidance();
            bool won = g.state == GameManager.State.Victory;
            result.text = won ? $"{(g.number == 60 ? "FINAL DAWN" : "DAWN")}\n+{g.earned * (g.doubled ? 2 : 1)} embers" : "FIRE OUT\nNight " + g.number;
            Show(bonus, won && !g.doubled); Show(revive, !won && g.remaining < 30 && !g.revived);
            last = (-1, -1, -1, -1, -1);
            UpdateStats();
        }
        (int, int, int, int, int) last;
        void LateUpdate() => UpdateStats();
        void UpdateStats()
        {
            if (Screen.safeArea != safe) { Layout(); FitActions(); }
            if (!g.Running) return;
            int s = Mathf.CeilToInt(g.remaining), f = Mathf.CeilToInt(100 * g.fuel / g.MaxFuel);
            var values = (s, f, g.wood, g.gold, g.Count);
            if (last != values)
            {
                last = values;
                stats[0].text = numbers[g.number]; stats[1].text = times[Mathf.Clamp(s, 0, 210)];
                stats[2].text = percent[Mathf.Clamp(f, 0, 100)];
                stats[3].text = numbers[Mathf.Min(g.wood, 9999)];
                stats[4].text = g.gold < 10000 ? numbers[g.gold] : "9999+";
                stats[5].text = numbers[g.Count];
            }
            UpdateGuidance();

        }
    }
}
