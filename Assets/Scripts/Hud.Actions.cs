using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Step = Torchlight.FirstNight.Step;

namespace Torchlight
{
    public partial class Hud
    {
        // Atlas slots match InterfaceAtlas.Bake. All interactive objects are built once.
        const int Panel = 3, Coin = 4, Log = 5, Flame = 6, Pawn = 7, Archer = 8, Knight = 9, Close = 10, Gear = 11, Hammer = 12, Swords = 13, Bag = 14, Moon = 15;
        readonly Sprite[] icons = new Sprite[16];
        readonly Button[] main = new Button[3], hires = new Button[3];
        readonly Image[] symbolsByButton = new Image[3];
        readonly Text[] captions = new Text[3];
        readonly Image[] resourceIcons = new Image[12];
        Button supplies, scout, build, pack;
        RectTransform dock, tray, recruits, construction, modal, inventory, help, settings;
        Image threat, hand, fireIcon;
        Text labelsOption, alertsOption;
        bool labels = true, alerts = true, atSpot;
        Vector2 spot;
        float clickTime;
        Transform pressed;
        public bool MenuOpen => modal && modal.gameObject.activeSelf;
        void LoadInterface()
        {
            var texture = Resources.Load<Texture2D>("Interface");
            for (int i = 0; i < icons.Length; i++)
            {
                var rect = new Rect(i % 4 * 128, i / 4 * 128, 96, 96);
                icons[i] = Sprite.Create(texture, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 14);
            }
            labels = Application.isBatchMode || PlayerPrefs.GetInt("relay.labels", 1) != 0;
            alerts = Application.isBatchMode || PlayerPrefs.GetInt("relay.alerts", 1) != 0;
        }
        Image Picture(Transform parent, Sprite sprite, float x, float y, float w, float h, bool slice = false)
        {
            var image = Box("Art", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
            if (slice) image.type = Image.Type.Sliced;
            else image.preserveAspect = true;
            return image;
        }
        Text Caption(RectTransform parent, string value, float x, float y, float w, float h, int size, Color color)
        {
            var previous = root; root = parent;
            var t = Label(value, x, y, w, h, size);
            t.color = color; root = previous; return t;
        }
        Button ActionButton(RectTransform parent, string name, float x, float y, float w, float h, UnityAction action, int frame = Panel)
        {
            var rect = Box(name, parent, x, y, w, h);
            var bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = icons[frame];
            if (frame == Panel) bg.type = Image.Type.Sliced; else bg.preserveAspect = true;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = bg;
            var colors = button.colors;
            colors.disabledColor = new Color(.62f, .65f, .71f, 1);
            colors.pressedColor = new Color(.8f, .68f, .48f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (pressed) pressed.localScale = Vector3.one;
                pressed = rect; clickTime = Time.unscaledTime; action();
            });
            return button;
        }
        void Price(Button button, Sprite sprite, string name, int cost, bool gold)
        {
            var r = (RectTransform)button.transform;
            Picture(r, sprite, .2f, .5f, .6f, .46f);
            Caption(r, name, 0, .31f, 1, .2f, 24, Ink);
            Picture(r, icons[gold ? Coin : Log], .18f, .05f, .32f, .26f);
            Caption(r, cost.ToString(), .46f, .04f, .34f, .28f, 26, Ink);

        }
        static void Available(Button b, bool active)
        {
            if (b.interactable == active) return;
            b.interactable = active;
            b.image.color = active ? Color.white : new Color32(179, 192, 211, 255);
            foreach (var text in b.GetComponentsInChildren<Text>(true))
                text.color = active ? Ink : Color.white;
            foreach (var picture in b.GetComponentsInChildren<Image>(true))
                if (picture != b.image) picture.color = active ? Color.white : Color.gray;
        }
        void InitActions()
        {
            var top = Box("Status", root, 0, .878f, 1, .122f);
            top.gameObject.AddComponent<Image>().color = Ink;
            Picture(top, icons[Moon], .025f, .54f, .085f, .42f);
            stats[0] = Caption(top, "", .10f, .54f, .1f, .42f, 30, Gold);
            stats[1] = Caption(top, "", .34f, .51f, .32f, .49f, 43, Color.white);
            pack = ActionButton(top, "Backpack", .86f, .49f, .125f, .51f, () => TogglePack(), 0);
            Picture(pack.transform, icons[Bag], .12f, .18f, .76f, .76f);
            int[] items = { Log, Coin, Knight };
            for (int i = 0; i < 3; i++)
            {
                float x = .025f + i * .32f;
                Picture(top, icons[items[i]], x, .195f, .105f, .34f);
                stats[i + 3] = Caption(top, "", x + .097f, .19f, .18f, .34f, 29, Color.white);
            }
            var track = Box("Fuel", top, .105f, .06f, .74f, .09f);
            track.gameObject.AddComponent<Image>().color = new Color32(66, 56, 54, 255);
            fuelBar = Box("Level", track, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            Picture(top, icons[Flame], .02f, 0, .09f, .23f);
            stats[2] = Caption(top, "", .85f, .01f, .135f, .21f, 23, Gold);
            dock = Box("Actions", root, .092f, .009f, .816f, .123f);
            int[] symbols = { Hammer, Flame, Swords };
            string[] titles = { "Build", "Refuel", "Recruit" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var b = main[i] = ActionButton(dock, titles[i], i / 3f + .024f, 0, .285f, 1, () => Primary(index), 0);
                var r = (RectTransform)b.transform;
                var icon = symbolsByButton[i] = Picture(r, icons[symbols[i]], .26f, .437f, .48f, .42f);
                if (i == 1) fireIcon = icon;
                captions[i] = Caption(r, titles[i], .07f, .268f, .86f, .178f, 24, Ink);
            }
            tray = Box("Options", root, .055f, .14f, .89f, .155f);
            recruits = Box("Recruit panel", tray, 0, 0, 1, 1);
            construction = Box("Build panel", tray, 0, 0, 1, 1);
            string[] names = { "Pawn", "Archer", "Knight" };
            int[] costs = { g.data.pawn, g.data.archer, g.data.knight };
            for (int i = 0; i < 3; i++)
            {
                int id = i;
                hires[i] = ActionButton(recruits, names[i], .333f * i, 0, .33f, 1, () => { g.Hire(id); CloseTray(); });
                Price(hires[i], icons[Pawn + i], names[i], costs[i], i > 0);
            }
            build = ActionButton(construction, "Beacon", .3f, 0, .4f, 1, ConfirmBeacon);
            Price(build, Art.Get("beacon"), "Beacon", g.data.beacon, false);
            tray.gameObject.SetActive(false);
            InitBag();
            FitActions();
        }
        void FitActions()
        {
            if (!dock) return;
            // Keep the action tiles square even in a wide editor Game view.
            float aspect = world.targetTexture ? 1f / world.aspect : safe.height / Mathf.Max(1, safe.width);
            float width = Mathf.Min(.95f, .46f * aspect);
            dock.anchorMin = new Vector2(.5f - width / 2, .009f);
            dock.anchorMax = new Vector2(.5f + width / 2, .009f + Mathf.Min(.123f, width * .28f / aspect));
            float menuWidth = Mathf.Min(.91f, aspect * .68f);
            foreach (var rect in new[] { tray, inventory, help, settings })
            {
                rect.anchorMin = new Vector2(.5f - menuWidth / 2, rect.anchorMin.y);
                rect.anchorMax = new Vector2(.5f + menuWidth / 2, rect.anchorMax.y);
            }
        }
        void InitBag()
        {
            modal = Box("Pause", root, 0, 0, 1, 1);
            modal.gameObject.AddComponent<Image>().color = new Color(0, .02f, .07f, .77f);
            RectTransform Page(string name)
            {
                var r = Box(name + " panel", modal, .06f, .18f, .88f, .64f);
                Picture(r, icons[Panel], 0, 0, 1, 1, true);
                Caption(r, name, .12f, .84f, .76f, .125f, 38, Ink);
                var close = ActionButton(r, "Close", .81f, .85f, .15f, .108f, TogglePack, 2);
                Picture(close.transform, icons[Close], .15f, .2f, .7f, .65f);
                return r;
            }
            inventory = Page("Backpack");
            help = Page("How to play");
            settings = Page("Settings");
            Button Row(RectTransform page, int icon, string label, float y, UnityAction action)
            {
                var b = ActionButton(page, label, .09f, y, .82f, .13f, action);
                Picture(b.transform, icons[icon], .045f, .12f, .18f, .76f);
                Caption((RectTransform)b.transform, label, .21f, 0, .76f, 1, 28, Ink);
                return b;
            }
            supplies = Row(inventory, Log, "+50 wood", .69f, () => { g.ads.ShowRewarded_RescueCaravan(); Gain(Vector2.zero, 50, false); TogglePack(); });
            scout = Row(inventory, Flame, "Reveal map • 8s", .54f, () => { g.ads.ShowRewarded_ScoutFlare(); TogglePack(); });
            Row(inventory, Moon, "Center camp", .39f, () => { g.pan.SnapToCampfire(); TogglePack(); });
            Row(inventory, Pawn, "Help", .24f, () => PageOnly(help));
            Row(inventory, Gear, "Settings", .09f, () => PageOnly(settings));
            Caption(help, "Keep the fire lit until 00:00.\nTap the fire to spend " + g.data.refuel + " wood.\n\nTap a tree to send a pawn.\nTap open ground to build.\n\nTap a defender, then a position.\nArchers need camp or beacon light.\nTap an enemy to focus attacks.\nDrag the map to explore.", .06f, .21f, .88f, .63f, 26, Ink);
            Row(help, Bag, "Back", .06f, () => PageOnly(inventory));
            labelsOption = Row(settings, Hammer, "Labels", .57f, () => { labels = !labels; SaveOptions(); }).GetComponentInChildren<Text>();
            alertsOption = Row(settings, Swords, "Alerts", .4f, () => { alerts = !alerts; SaveOptions(); }).GetComponentInChildren<Text>();
            Row(settings, Bag, "Back", .1f, () => PageOnly(inventory));
            modal.gameObject.SetActive(false);
        }
        void SaveOptions()
        {
            if (!Application.isBatchMode)
            {
                PlayerPrefs.SetInt("relay.labels", labels ? 1 : 0);
                PlayerPrefs.SetInt("relay.alerts", alerts ? 1 : 0);
                PlayerPrefs.Save();
            }
            PageOnly(settings);
        }
        void PageOnly(RectTransform page)
        {
            inventory.gameObject.SetActive(page == inventory); help.gameObject.SetActive(page == help); settings.gameObject.SetActive(page == settings);
            labelsOption.text = labels ? "Action labels • On" : "Action labels • Off";
            alertsOption.text = alerts ? "Enemy arrows • On" : "Enemy arrows • Off";
        }
        void TogglePack()
        {
            CloseTray(); HideBeacon(); g.ClearSelection();
            modal.gameObject.SetActive(!MenuOpen);
            if (MenuOpen)
            {
                PageOnly(inventory);
                Available(supplies, !g.usedWood); Available(scout, !g.usedFlare);
            }
        }
        public bool CloseTray()
        {
            bool open = tray.gameObject.activeSelf;
            tray.gameObject.SetActive(false);
            if (open) HideBeacon();
            return open;
        }
        void Options(bool recruit)
        {
            construction.gameObject.SetActive(!recruit);
            recruits.gameObject.SetActive(recruit);
            tray.gameObject.SetActive(true);
            UpdateButtons();
        }
        public void BuildAt(Vector2 point)
        {
            spot = point; atSpot = true;
            PreviewBeacon(point, false);
            Options(false);
        }
        void ConfirmBeacon()
        {
            CloseTray(); g.mode = 1;
            if (atSpot) g.Tap(spot);
            else Notify("Choose a spot • Build cancels");
        }
        void Primary(int id)
        {
            bool same = tray.gameObject.activeSelf && (id == 0 && construction.gameObject.activeSelf || id == 2 && recruits.gameObject.activeSelf);
            bool cancel = g.mode == 1 && id == 0;
            CloseTray(); g.ClearSelection(); Notify("");
            HideBeacon();
            if (cancel || same) return;
            atSpot = false;
            if (id == 1) g.Refuel(); else Options(id == 2);
        }
        public bool WorldArea(Vector2 p)
        {
            bool Inside(RectTransform r) => r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, p);
            return !MenuOpen && p.y < safe.yMin + .878f * safe.height && !Inside(dock) && !Inside(tray)
                && !Inside((RectTransform)skip.transform.parent) && !Inside((RectTransform)next.transform.parent);
        }
        void UpdateButtons()
        {
            var step = g.Guide.Current;
            bool guided = g.Guide.Active;
            pack.interactable = !guided;
            for (int i = 0; i < 3; i++)
            {
                main[i].interactable = !guided || i == 1 && step == Step.Refuel || i == 2 && step == Step.Archer;
                bool show = labels || guided;
                if (captions[i].enabled != show)
                {
                    captions[i].enabled = show;
                    var rect = symbolsByButton[i].rectTransform;
                    rect.anchorMin = show ? new Vector2(.26f, .437f) : new Vector2(.2f, .28f);
                    rect.anchorMax = show ? new Vector2(.74f, .857f) : new Vector2(.8f, .86f);
                }
                bool highlight = i == 0 && (g.mode == 1 || construction.gameObject.activeInHierarchy) || i == 2 && recruits.gameObject.activeInHierarchy;
                main[i].image.sprite = icons[highlight ? 1 : 0];
            }
            if (tray.gameObject.activeSelf)
            {
                bool capacity = g.Count < 30;
                int workers = 0, defenders = 0;
                foreach (var u in g.allies) if (u.gameObject.activeSelf) { if (u is PawnGatherer) workers++; else defenders++; }
                Available(hires[0], !guided && capacity && workers < 5 && g.wood >= g.data.pawn);
                Available(hires[1], capacity && defenders < 8 && g.gold >= g.data.archer);
                Available(hires[2], !guided && capacity && defenders < 8 && g.gold >= g.data.knight);
                Available(build, g.wood >= g.data.beacon);
            }
            if (pressed)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - clickTime) * 6);
                pressed.localScale = Vector3.one * (1 - .11f * Mathf.Sin(t * Mathf.PI));
                if (t >= 1) pressed = null;
            }
        }
    }
}
