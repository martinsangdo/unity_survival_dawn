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
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Button privacyButton, bonusButton;
#endif
        Text objective, title, balance, hint, result, bonus, revive;
        RectTransform camp, shop, midnight;
        Text location, instructions, previousNight, nextNight, startNight, openShop;
        readonly string[] benefits = { "Longer fire", "Faster chopping", "Wider light", "Stronger arrows", "More knight HP", "Extra wood & gold" };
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
                var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
                b.onClick.AddListener(() => g.audioPlayer.Play(Cue.Click));
                b.onClick.AddListener(action);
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
                scale.referenceResolution = new Vector2(1280, 720); scale.matchWidthOrHeight = 1f;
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
            root = camp = Box("Camp", panels[1], 0, 0, 1, 1);
            Label("HEROES BY FIRE", .21f, .884f, .58f, .09f, 40);
            if (!string.IsNullOrEmpty(AdManager.PrivacyPolicyUrl))
                Label("Privacy policy", .02f, .865f, .18f, .12f, 22,
                    () => Application.OpenURL(AdManager.PrivacyPolicyUrl));
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            privacyButton = Label("Ad privacy", .80f, .865f, .18f, .12f, 22, g.ads.Privacy).GetComponentInParent<Button>(true);
            privacyButton.gameObject.SetActive(false);
#endif
            location = Label("", .16f, .78f, .68f, .08f, 25, accent: true);
            title = Label("", .16f, .68f, .68f, .1f, 43);
            previousNight = Label("<", .035f, .71f, .115f, .12f, 36, () => Change(-1));
            nextNight = Label(">", .85f, .71f, .115f, .12f, 36, () => Change(1));

            objective = Label("", .025f, .55f, .95f, .11f, 34);
            instructions = Label("", .035f, .405f, .93f, .14f, 25, accent: true);
            guideStart = Label("Start Night 1 with guide", .12f, .265f, .76f, .116f, 34, () => { if (g.number == 1) g.StartGuide(); else g.Begin(); }, true);
            startNight = Label("Start without guide", .19f, .154f, .62f, .09f, 25, g.Begin);
            Label("Campaign map", .035f, .032f, .42f, .095f, 25, () => ShowRoute(g.number));
            openShop = Label("", .47f, .032f, .495f, .095f, 24, () => ShowShop(true));
            InitRoute();

            root = shop = Box("Upgrades", panels[1], 0, 0, 1, 1);
            Label("Camp upgrades", .04f, .86f, .92f, .11f, 42);
            balance = Label("", .02f, .715f, .96f, .14f, 25, accent: true);
            for (int i = 0; i < upgrades.Length; i++)
            {
                int id = i;
                upgrades[i] = Label("", .04f + i % 2 * .47f, .535f - i / 2 * .18f, .45f, .165f, 25, () => g.Upgrade(id));
            }
            Label("Back to camp", .2f, .035f, .6f, .11f, 32, () => ShowShop(false), true);

            ShowShop(false);

            root = midnight = Box("Perks", panels[1], 0, 0, 1, 1);
            Label("MIDNIGHT\nChoose one perk", .04f, .71f, .92f, .25f, 49);
            for (int i = 0; i < 3; i++)
            {
                int id = i;
                choices[i] = Label("", .24f, .55f - i * .14f, .52f, .115f, 34, () => g.Pick(id), true);
            }
            root = panels[2];
            Box("Shade", root, 0, 0, 1, 1).gameObject.AddComponent<Image>().color = Ink;
            result = Label("", 0, .56f, 1, .26f, 52);
            bonus = Label("Double embers", .26f, .43f, .48f, .11f, 34, g.ads.ShowRewarded_DoubleEmbers);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            bonusButton = bonus.GetComponentInParent<Button>(true);
#endif
            revive = Label("First light  +45% fuel", .26f, .43f, .48f, .11f, 34, g.ads.ShowRewarded_FirstLight);
            Label("Camp hub", .26f, .29f, .48f, .11f, 34, () => { if (g.state == GameManager.State.Victory) g.number = Mathf.Min(g.data.Count, g.number + 1); g.Preview(); }, true);
        }
        const int RouteRows = 3, NightsPerRow = NightData.NightsPerMap;
        RectTransform route;
        Text routeHeading, earlier, later;
        readonly RectTransform[] regions = new RectTransform[RouteRows];
        readonly Text[] stops = new Text[RouteRows], bosses = new Text[RouteRows];
        readonly Image[] badges = new Image[RouteRows];
        readonly Text[] nodes = new Text[RouteRows * NightsPerRow];
        int routeStart;
        void InitRoute()
        {
            root = route = Box("Campaign", panels[1], 0, 0, 1, 1);
            routeHeading = Label("", .16f, .86f, .68f, .13f, 31);
            earlier = Label("<", .03f, .875f, .115f, .1f, 34, () => ShowRoute(routeStart - nodes.Length));
            later = Label(">", .855f, .875f, .115f, .1f, 34, () => ShowRoute(routeStart + nodes.Length));
            earlier.transform.parent.name = "Earlier nights";
            later.transform.parent.name = "Later nights";
            for (int row = 0; row < RouteRows; row++)
            {
                float y = .625f - row * .226f;
                var band = regions[row] = Box("Region", root, .03f, y, .94f, .21f);
                var bg = band.gameObject.AddComponent<Image>();
                bg.color = Ink;
                bg.raycastTarget = false;
                root = band;
                stops[row] = Label("", .015f, .53f, .48f, .42f, 28);
                bosses[row] = Label("", .015f, .12f, .48f, .37f, 22, accent: true);
                var path = Box("Path", band, .56f, .43f, .355f, .035f).gameObject.AddComponent<Image>();
                path.color = Gold;
                path.raycastTarget = false;
                for (int j = 0; j < NightsPerRow; j++)
                {
                    int index = row * NightsPerRow + j;
                    nodes[index] = Label("", .50f + .17f * j, .16f, .145f, .57f, 28, () => SelectNight(routeStart + index));
                }
                badges[row] = Picture(band, crests[0], .855f, .74f, .115f, .24f);
                badges[row].color = Gold;
                root = route;
            }
            var dialog = Box("Reset confirmation", panels[1], 0, 0, 1, 1);
            Label("Back to camp", .03f, .035f, .54f, .105f, 28, () => ShowShop(false), true);
            Label("Reset progress", .62f, .035f, .35f, .105f, 24, () =>
            {
                route.gameObject.SetActive(false);
                dialog.gameObject.SetActive(true);
            });
            route.gameObject.SetActive(false);

            dialog.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f);
            root = Box("Reset card", dialog, .12f, .2f, .76f, .6f);
            root.gameObject.AddComponent<Image>().color = Ink;
            Label("Erase all progress?", .04f, .72f, .92f, .2f, 40);
            Label("You'll lose all unlocked nights, upgrades, gold and embers.\nYou'll start at Night 1. This can't be undone.",
                .05f, .36f, .9f, .34f, 27, accent: true);
            Label("Cancel", .05f, .08f, .42f, .2f, 28, () =>
            {
                dialog.gameObject.SetActive(false);
                route.gameObject.SetActive(true);
            }, true);
            var erase = Label("Erase progress", .53f, .08f, .42f, .2f, 28, () =>
            {
                dialog.gameObject.SetActive(false);
                g.ResetProgress();
            });
            erase.color = new Color32(125, 24, 24, 255);
            dialog.gameObject.SetActive(false);
        }
        void ShowRoute(int night)
        {
            routeStart = (night - 1) / nodes.Length * nodes.Length + 1;
            camp.gameObject.SetActive(false);
            route.gameObject.SetActive(true);
            Show(earlier, routeStart > 1);
            Show(later, routeStart + nodes.Length <= g.data.Count);
            routeHeading.text = $"Campaign map\nNights {routeStart}–{Mathf.Min(routeStart + nodes.Length - 1, g.data.Count)}";
            for (int row = 0; row < RouteRows; row++)
            {
                int first = routeStart + row * NightsPerRow;
                regions[row].gameObject.SetActive(first <= g.data.Count);
                if (first > g.data.Count) continue;
                int lastNight = first + NightsPerRow - 1;
                stops[row].text = $"{NightData.MapIndex(first) + 1:00}  {g.data.nights[first - 1].biome}";
                bosses[row].text = $"Boss • {BossFight.Title(lastNight)}";
                int bossId = BossFight.IndexFor(first);
                badges[row].sprite = crests[bossId];
                badges[row].color = bossId < 10 ? Gold : Color.white;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                int number = routeStart + i;
                var button = nodes[i].transform.parent.GetComponent<Button>();
                button.name = "Travel to night " + number;
                button.interactable = number <= g.save.unlocked && number <= g.data.Count;
                button.image.color = number == g.number ? Gold : Color.white;
                nodes[i].text = button.interactable ? number.ToString() : $"{number}\nLocked";
            }
        }
        void SelectNight(int number)
        {
            if (number > g.save.unlocked || number > g.data.Count) return;
            ShowShop(false);
            g.number = number;
            g.Preview();
        }
        void Change(int d) { if (!g.choosing) { g.number = Mathf.Clamp(g.number + d, 1, Mathf.Min(g.save.unlocked, g.data.Count)); g.Preview(); } }
        Rect safe;
        void Layout()
        {
            safe = Screen.safeArea;
            Vector2 size = new Vector2(Screen.width, Screen.height);
            foreach (var p in panels) { p.anchorMin = safe.min / size; p.anchorMax = safe.max / size; }
        }
        static void Show(Text t, bool visible) => t.transform.parent.gameObject.SetActive(visible);
        void ShowShop(bool open)
        {
            route.gameObject.SetActive(false);
            shop.gameObject.SetActive(open);
            camp.gameObject.SetActive(!open);
        }
        public void Refresh()
        {
            panels[0].gameObject.SetActive(g.Running);
            panels[1].gameObject.SetActive(g.choosing || g.state == GameManager.State.Prep);
            panels[2].gameObject.SetActive(g.state == GameManager.State.Victory || g.state == GameManager.State.Defeat);
            midnight.gameObject.SetActive(g.choosing);
            bool preparing = !g.choosing && g.state == GameManager.State.Prep;
            if (!preparing)
            {
                shop.gameObject.SetActive(false);
                camp.gameObject.SetActive(false);
            }
            if (g.choosing)
            {
                for (int i = 0; i < choices.Length; i++) choices[i].text = perks[g.cards[i]];
            }
            else if (preparing)
            {
                ShowShop(shop.gameObject.activeSelf);
                RefreshCamp();
            }
            ResetGuidance();
            bool won = g.state == GameManager.State.Victory;
            result.text = won ? $"{(g.number == g.data.Count ? "FINAL DAWN" : "DAWN")}\n+{g.earned * (g.doubled ? 2 : 1)} embers" :
                g.remaining <= 0 && g.BossPending ? "BOSS SURVIVED\nNight " + g.number : "FIRE OUT\nNight " + g.number;
            Show(bonus, won && !g.doubled); Show(revive, !won && g.remaining > 0 && g.remaining < 30 && !g.revived);
            last = (-1, -1, -1, -1, -1);
            UpdateStats();
        }
        void RefreshCamp()
        {
            location.text = $"{g.night.biome}  •  Night {g.number}  ({(g.number - 1) % NightsPerRow + 1}/{NightsPerRow})";
            title.text = g.Plan.title;
            Show(previousNight, g.number > 1);
            Show(nextNight, g.number < Mathf.Min(g.save.unlocked, g.data.Count));
            objective.text = g.night.finale
                ? $"Defeat {BossFight.Title(g.number)} before dawn.\nKeep the fire lit."
                : "Keep the fire lit until dawn.";
            instructions.text = g.night.finale
                ? $"The boss arrives with 01:00 left.\nFirst attack • {BossFight.Tip(g.number)}."
                : $"Tap a tree to gather wood.\nTap the fire to refuel it for {g.data.refuel} wood.\nYour defenders fight automatically.";
            bool first = g.number == 1;
            guideStart.text = first ? "Start Night 1 with guide" : $"Start Night {g.number}";
            Show(startNight, first);
            openShop.text = $"Camp upgrades\n{g.save.embers} embers";
            balance.text = $"{g.save.embers} embers  •  {g.save.gold} banked gold\nTap to buy a permanent upgrade.";
            for (int i = 0; i < upgrades.Length; i++)
            {
                int level = g.Level(i);
                int cost = (level + 1) * g.data.upgradeCost;
                string price = level >= 5 ? "MAX" : $"{cost} embers";
                upgrades[i].text = $"{names[i]}  Lv. {level}\n{benefits[i]}\n{price}";
                upgrades[i].transform.parent.GetComponent<Button>().interactable = level < 5 && g.save.embers >= cost;
            }
        }
        (int, int, int, int, int) last;
        void LateUpdate() => UpdateStats();
        void UpdateStats()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (camp.gameObject.activeInHierarchy)
            {
                if (privacyButton.gameObject.activeSelf != g.ads.PrivacyRequired)
                    privacyButton.gameObject.SetActive(g.ads.PrivacyRequired);
                privacyButton.interactable = !g.ads.Busy;
            }
            if (g.state == GameManager.State.Victory)
                bonusButton.interactable = !g.ads.RequiresAd(g.number) || !g.ads.Busy;
#endif
            if (g.state == GameManager.State.Victory && !g.doubled)
                bonus.text = g.ads.RequiresAd(g.number) ? g.ads.OfferLabel : "Double embers";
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
