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
        readonly Button[] main = new Button[3], hires = new Button[6];
        readonly Text[] unlocks = new Text[6];
        readonly Image[] symbolsByButton = new Image[3];
        readonly RectTransform[] captionStrips = new RectTransform[3];
        readonly Text[] captions = new Text[3];
        readonly Image[] resourceIcons = new Image[12];
        Button supplies, scout, pack;
        RectTransform dock, tray, recruits, modal, inventory, help, settings;
        Image threat, hand, fireIcon;
        Text labelsOption, alertsOption;
        bool labels = true, alerts = true;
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
                g.audioPlayer.Play(Cue.Click);
                if (pressed) pressed.localScale = Vector3.one;
                pressed = rect; clickTime = Time.unscaledTime; action();
            });
            return button;
        }
        static Sprite Portrait(string role)
        {
            var idle = CharacterArt.Get(role)[0][0];
            Vector2 center = idle.rect.center;
            return Sprite.Create(idle.texture, new Rect(center.x - 25, center.y - 25, 50, 50),
                Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect);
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
        const float StatusHeight = .095f;
        void InitActions()
        {
            var top = Box("Status", root, 0, 1 - StatusHeight, 1, StatusHeight);
            top.gameObject.AddComponent<Image>().color = Ink;
            Picture(top, icons[Moon], .01f, .18f, .045f, .64f);
            stats[0] = Caption(top, "", .055f, 0, .045f, 1, 30, Gold);
            stats[1] = Caption(top, "", .105f, 0, .135f, 1, 43, Color.white);
            pack = ActionButton(top, "Backpack", .92f, .02f, .08f, .96f, () => TogglePack(), 0);
            Picture(pack.transform, icons[Bag], .12f, .18f, .76f, .76f);
            int[] items = { Log, Coin, Knight };
            for (int i = 0; i < 3; i++)
            {
                float x = .545f + i * .125f;
                Picture(top, icons[items[i]], x, .17f, .046f, .66f);
                stats[i + 3] = Caption(top, "", x + .046f, 0, .077f, 1, 29, Color.white);
            }
            var track = Box("Fuel", top, .291f, .41f, .16f, .18f);
            track.gameObject.AddComponent<Image>().color = new Color32(66, 56, 54, 255);
            fuelBar = Box("Level", track, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            Picture(top, icons[Flame], .244f, .12f, .046f, .76f);
            stats[2] = Caption(top, "", .455f, 0, .08f, 1, 26, Gold);
            dock = Box("Actions", root, .092f, .009f, .816f, .123f);
            Sprite[] symbols = { Art.Get("beacon"), icons[Flame], icons[Swords] };
            string[] titles = { "Build", "Refuel", "Recruit" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var b = main[i] = ActionButton(dock, titles[i], i / 3f + .024f, 0, .285f, 1, () => Primary(index), 0);
                var r = (RectTransform)b.transform;
                var icon = symbolsByButton[i] = Picture(r, symbols[i], .26f, .437f, .48f, .42f);
                if (i == 1) fireIcon = icon;
                // Keep the caption clear of both the frame texture and the low-fuel pulse.
                var strip = captionStrips[i] = Box("Caption", r, 0, 0, 1, .31f);
                var background = strip.gameObject.AddComponent<Image>();
                background.color = new Color32(16, 28, 41, 255);
                background.raycastTarget = false;
                captions[i] = Caption(strip, i == 1 ? "Refuel camp" : titles[i], .025f, 0, .95f, 1, 24, Color.white);
            }
            tray = Box("Options", root, .055f, .14f, .89f, .155f);
            recruits = Box("Recruit panel", tray, 0, 0, 1, 1);
            string[] names = { "Pawn", "Archer", "Knight", "Guardian", "Healer", "Ranger" };
            for (int i = 0; i < hires.Length; i++)
            {
                int id = i;
                hires[i] = ActionButton(recruits, names[i], .333f * (i % 3), i < 3 ? .5f : 0, .33f, .5f,
                    () => { g.Hire(id); CloseTray(); });
                var portrait = i < 3 ? icons[Pawn + i] : Portrait(GameManager.Roles[i]);
                Price(hires[i], portrait, names[i], g.Price(i), i > 0);
                if (i >= 3) unlocks[i] = Caption((RectTransform)hires[i].transform, "Night " + GameManager.UnlockNight[i],
                    .03f, .67f, .94f, .24f, 24, Color.white);
            }
            tray.gameObject.SetActive(false);
            InitBag();
            FitActions();
        }
        void FitActions()
        {
            if (!dock) return;
            float aspect = world.targetTexture ? 1f / world.aspect : safe.height / Mathf.Max(1, safe.width);
            float width = Mathf.Min(.45f, .51f * aspect);
            dock.anchorMin = new Vector2(.99f - width, .012f);
            dock.anchorMax = new Vector2(.99f, .154f);
            tray.anchorMin = new Vector2(.99f - Mathf.Min(.48f, .64f * aspect), .165f);
            tray.anchorMax = new Vector2(.99f, .605f);
            float menuWidth = Mathf.Min(.91f, aspect * 1.05f);
            foreach (var rect in new[] { inventory, help, settings })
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
                var r = Box(name + " panel", modal, .06f, .05f, .88f, .90f);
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
            Caption(help, "Keep the fire lit until 00:00.\nRefuel camp spends " + g.data.refuel + " wood.\nOnly the campfire uses fuel.\nTap a tree to send a pawn.\nTap Build to place a beacon.\n\nTap a defender, then a position.\nArchers and Rangers need light.\nGuardians absorb nearby damage.\nHealers restore nearby allies.\nRanger arrows pierce enemies.\nTap an enemy to focus attacks.\nDrag to pan. Pinch to zoom.", .06f, .21f, .88f, .63f, 26, Ink);
            Row(help, Bag, "Back", .06f, () => PageOnly(inventory));
            VolumeControl("Music", .67f, true);
            VolumeControl("Sound effects", .50f, false);
            labelsOption = Row(settings, Hammer, "Labels", .35f, () => { labels = !labels; SaveOptions(); }).GetComponentInChildren<Text>();
            alertsOption = Row(settings, Swords, "Alerts", .205f, () => { alerts = !alerts; SaveOptions(); }).GetComponentInChildren<Text>();
            Row(settings, Bag, "Back", .06f, () => PageOnly(inventory));
            modal.gameObject.SetActive(false);
        }
        void VolumeControl(string name, float y, bool music)
        {
            var row = Box(name + " row", settings, .09f, y, .82f, .16f);
            var label = Caption(row, name, 0, .55f, .72f, .45f, 26, Ink);
            label.alignment = TextAnchor.MiddleLeft;
            var amount = Caption(row, "", .72f, .55f, .28f, .45f, 26, Ink);
            amount.alignment = TextAnchor.MiddleRight;
            var target = Box(name + " slider", row, 0, 0, 1, .56f);
            target.gameObject.AddComponent<Image>().color = Color.clear;
            var rail = Box("Track", target, .04f, .36f, .92f, .28f);
            rail.gameObject.AddComponent<Image>().color = Ink;
            var fill = Box("Fill", rail, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            fill.color = Teal;
            var travel = Box("Travel", target, .04f, 0, .92f, 1);
            var thumb = Box("Thumb", travel, 0, .04f, 0, .92f);
            thumb.sizeDelta = new Vector2(26, 0);
            var handle = thumb.gameObject.AddComponent<Image>();
            handle.color = Ink;
            Box("Grip", thumb, .23f, .15f, .54f, .70f).gameObject.AddComponent<Image>().color = Gold;
            var slider = target.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.handleRect = thumb;
            slider.fillRect = fill.rectTransform;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = (music ? g.audioPlayer.Music : g.audioPlayer.Effects) * 100;
            amount.text = percent[(int)slider.value];
            slider.onValueChanged.AddListener(value =>
            {
                amount.text = percent[(int)value];
                g.audioPlayer.SetVolume(music, value / 100f);
            });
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
            if (settings.gameObject.activeInHierarchy && page != settings) PlayerPrefs.Save();
            inventory.gameObject.SetActive(page == inventory); help.gameObject.SetActive(page == help); settings.gameObject.SetActive(page == settings);
            labelsOption.text = labels ? "Action labels • On" : "Action labels • Off";
            alertsOption.text = alerts ? "Enemy arrows • On" : "Enemy arrows • Off";
        }
        void TogglePack()
        {
            if (settings.gameObject.activeInHierarchy) PlayerPrefs.Save();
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
            return open;
        }
        void Primary(int id)
        {
            bool cancel = id == 0 && g.mode == 1 || id == 2 && tray.gameObject.activeSelf;
            CloseTray(); g.ClearSelection(); Notify("");
            HideBeacon();
            if (cancel) return;
            if (id == 0)
            {
                g.mode = 1;
                Notify(g.wood < g.data.beacon ? $"Beacon needs {g.data.beacon} wood." :
                    $"Beacon • {g.data.beacon} wood\nChoose a spot or tap Cancel.");
            }
            else if (id == 1) g.Refuel();
            else
            {
                tray.gameObject.SetActive(true);
                UpdateButtons();
            }
        }
        public bool WorldArea(Vector2 p)
        {
            bool Inside(RectTransform r) => r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, p);
            return !MenuOpen && safe.Contains(p) && p.y < safe.yMin + (1 - StatusHeight) * safe.height && !Inside(dock) && !Inside(tray) && !Inside((RectTransform)hint.transform.parent)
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
                var strip = captionStrips[i].gameObject;
                if (strip.activeSelf != show)
                {
                    strip.SetActive(show);
                    var rect = symbolsByButton[i].rectTransform;
                    rect.anchorMin = show ? new Vector2(.26f, .437f) : new Vector2(.2f, .28f);
                    rect.anchorMax = show ? new Vector2(.74f, .857f) : new Vector2(.8f, .86f);
                }
                if (i == 0) captions[i].text = g.mode == 1 ? "Cancel" : "Build";
                bool highlight = i == 0 && g.mode == 1 || i == 2 && recruits.gameObject.activeInHierarchy;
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
                for (int i = 3; i < hires.Length; i++)
                {
                    bool locked = g.save.unlocked < GameManager.UnlockNight[i];
                    unlocks[i].gameObject.SetActive(locked);
                    hires[i].transform.GetChild(0).gameObject.SetActive(!locked);
                    Available(hires[i], !locked && !guided && capacity && defenders < 8 && g.gold >= g.Price(i));
                }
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
