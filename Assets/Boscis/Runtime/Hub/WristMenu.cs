using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Everything about you, on your left wrist: look at the watch and press it (VR), press M (PC) or MENU (phone). A menu floats in
    /// front of you with your monster, your ability, quests, settings, and the mods if you switched those on in the secret
    /// room. Pick something and a panel opens beside it with a spinning model and SELECT. Works in every map.
    /// </summary>
    public class WristMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static readonly string[] Pages = { "MONSTER", "ABILITY", "QUESTS", "SETTINGS", "HAIR", "MODS", "MAP", "VIDEO" };
        const int ModsAt = 5, MapAt = 6;
        public const int VideoAt = 7;
        static bool Island => IslandView.Now != null;
        /// <summary>The tabs there are now: a map only where there's something to find, mods only if you switched them on.</summary>
        static List<int> Tabs()
        {
            var l = new List<int>();
            if (Island) l.Add(MapAt);
            for (int i = 0; i <= ModsAt; i++) { if (i != ModsAt || Save.Data.ModMenu) l.Add(i); if (i == 3) l.Add(VideoAt); }
            return l;
        }
        static readonly Color Soft = new Color(0.85f, 0.9f, 1f), Gold = new Color(1f, 0.85f, 0.3f);
        static Game G => Game.Instance;

        WorldBoard _menu, _watch;
        SidePanel _side;
        PokeButton _face;
        Transform _strap;
        TextMesh _time;
        int _page;
        string _picked = "", _shown = "";
        Pose _at;
        float _refresh;

        // ---------------------------------------------------------------- the watch

        void BuildWatch()
        {
            var hand = G.Player.LeftHandVisual;
            _strap = new GameObject("Watch").transform;
            _strap.SetParent(hand, false);
            // Fingers +Z, back of the hand +Y: the face looks out of the back of your wrist, readable with your arm across your chest.
            _strap.localPosition = new Vector3(0, 0.006f, -0.045f);
            _strap.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
            Make.Shape(PrimitiveType.Cylinder, _strap, "Band", new Vector3(0, 0, -0.012f), new Vector3(0.086f, 0.012f, 0.078f), "Rubber").transform.localRotation = Quaternion.Euler(0, 0, 90f);
            Make.Box(_strap, "Case", new Vector3(0, 0, 0.034f), new Vector3(0.07f, 0.056f, 0.014f), "HullDark", 0f, false, 0.006f);
            _watch = WorldBoard.Create(new Pose(_strap.position + _strap.forward * 0.041f, _strap.rotation), new Vector2(0.6f, 0.46f), "", false, _strap);
            _watch.transform.localScale = Vector3.one * 0.105f;
            foreach (var c in _watch.GetComponentsInChildren<Collider>()) Destroy(c);
            _face = _watch.AddButton("MENU", new Vector2(0, -0.05f), new Vector2(0.52f, 0.28f), Toggle);
            _face.SetStyle("ButtonOn");
            _time = _watch.ContentLabel("", new Vector2(0, 0.17f), 0.07f, new Color(0.5f, 1f, 0.9f));
            Layers.SetRecursive(_strap.gameObject, Layers.Player);
            _face.gameObject.layer = Layers.Actor; // so a finger or the pointer finds it
            Looks.Lit(_strap.gameObject);
        }

        void Watch()
        {
            var p = G.Player;
            if (p == null || p.LeftHandVisual == null) return;
            if (_strap == null) BuildWatch();
            bool arm = p.Avatar.Has(BodyPart.LeftArm) && !p.Dead && !p.AsMonster.HasValue;
            if (_strap.gameObject.activeSelf != arm) _strap.gameObject.SetActive(arm);
            if (!arm) return;
            // It wakes up when you look at it.
            Vector3 d = p.HeadPosition - _strap.position;
            bool looked = p.InVR ? Vector3.Dot(_strap.forward, d.normalized) > 0.45f && Vector3.Dot(p.Camera.transform.forward, -d.normalized) > 0.8f && d.magnitude < 0.75f : true;
            _face.Interactable = looked;
            if (_face.gameObject.activeSelf != looked)
            {
                _face.gameObject.SetActive(looked);
                _face.Text.gameObject.SetActive(looked);
                if (looked) p.Buzz(0.2f, 0.03f);
            }
            _time.text = System.DateTime.Now.ToString("HH:mm");
        }

        // ---------------------------------------------------------------- open and close

        void Update()
        {
            if (G == null || G.Player == null) return;
            Watch();
            Ask();
            if (!G.Player.InVR && Controls.Wrist) Toggle();
            if (_menu == null) return;
            var head = G.Player.HeadPosition;
            if ((head - _menu.transform.position).magnitude > 2.6f || G.Player.Tools.MenuOpen) { Close(); return; }
            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.25f;
            var s = Save.Data;
            if (_page == MapAt && Island) { _refresh = 0.1f; if (IslandView.Now.Moved()) Fill(); return; }
            string now = s.Owned.Count + "|" + s.Ability + "|" + s.Monster + "|" + s.Xp + string.Join(",", s.QuestProgress.Select(q => q.ToString()).ToArray()) + s.ModMenu + s.StoryUnlocked;
            if (now != _shown) { _shown = now; Fill(); }
        }

        float _asked;
        /// <summary>The first time in VR: which headset is it? Never again after that, whatever you do with the question.</summary>
        void Ask()
        {
            if (Save.Data.AskedHeadset || !G.Player.InVR || IsOpen || G.Map == null || G.Map.Id != "hub" || Application.absoluteURL.Contains("test")) return;
            _asked += Time.deltaTime;
            if (_asked < 5f) return;
            Save.Data.AskedHeadset = true;
            Save.Profile.Touch();
            Open(VideoAt);
            _sheet = 2;
            Fill();
        }

        public void Toggle() { if (IsOpen) Close(); else Open(Island ? MapAt : _page); }

        public void Close()
        {
            if (_menu != null) _menu.Shut();
            _menu = null;
            _side = null;
            IsOpen = false;
        }

        public void Open(int page)
        {
            Close();
            if (G.Player.Tools.MenuOpen) G.Player.Tools.CloseMenu();
            IsOpen = true;
            _page = page;
            _picked = "";
            _sheet = 0;
            var cam = G.Player.Camera.transform;
            bool vr = G.Player.InVR;
            Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            if (f.sqrMagnitude < 0.1f) f = G.Player.transform.forward;
            _at = vr ? new Pose(cam.position + f * 0.55f + Vector3.down * 0.12f, Quaternion.LookRotation(-f)) : new Pose(cam.TransformPoint(new Vector3(0, 0, 1.15f)), Quaternion.LookRotation(-cam.forward, cam.up));
            G.ShowHud("", 0.01f);
            _menu = WorldBoard.Create(_at, new Vector2(3.5f, 2.4f), "", false);
            _menu.transform.localScale = Vector3.one * (vr ? 0.23f : 0.36f);
            if (vr && _strap != null && _strap.gameObject.activeSelf) _menu.Light.From(_strap, new Vector3(0, 0, 0.05f));
            Sfx.Play(Sfx.Power, _at.position, 0.16f);
            Fill();
        }

        void Fill()
        {
            if (_menu == null) return;
            _menu.Clear();
            var tabs = Tabs();
            int n = tabs.Count;
            if (!tabs.Contains(_page)) _page = tabs[0];
            float w = 3.36f / n;
            for (int i = 0; i < n; i++)
            {
                int p = tabs[i];
                _menu.AddButton(Pages[p], new Vector2(-1.68f + w * (i + 0.5f), 1.02f), new Vector2(w - 0.04f, 0.24f), () => { _page = p; _picked = ""; _sheet = 0; Fill(); }).SetStyle(p == _page ? "ButtonOn" : "ButtonOff");
            }
            _menu.AddButton("X", new Vector2(1.6f, -1.05f), new Vector2(0.24f, 0.2f), Close).SetStyle("ButtonRed");
            bool side = _page < 2 || _page == 4;
            if (!side && _side != null) { Destroy(_side.gameObject); _side = null; }
            switch (_page)
            {
                case 0: MonsterPage(); break;
                case 1: AbilityPage(); break;
                case 2: QuestPage(); break;
                case 3: SettingsPage(); break;
                case 4: HairPage(); break;
                case VideoAt: VideoPage(); break;
                case MapAt: IslandView.Now.Page(_menu, Fill); break;
                default: ModPage(); break;
            }
            // Both halves together in front of you.
            _menu.transform.position = _at.position + _at.rotation * new Vector3(side ? 0.86f * _menu.transform.localScale.x : 0f, 0, 0);
            Layers.SetRecursive(_menu.gameObject, Layers.Actor);
            Looks.Lit(_menu.gameObject);
        }

        // ---------------------------------------------------------------- monster, ability

        static string Dots(float v, float most) { int n = Mathf.Clamp(Mathf.RoundToInt(v / most * 8f), 1, 8); return new string('|', n) + new string('.', 8 - n); }

        void MonsterPage()
        {
            var p = Save.Profile;
            var mine = (MonsterKind)p.Data.Monster;
            var kinds = Monsters.Pickable.Where(k => k != MonsterKind.Umbra || p.Has(k)).ToList();
            const int per = 10;
            if (_picked == "") { _picked = mine.ToString(); _sheet = Mathf.Max(0, kinds.IndexOf(mine)) / per; }
            Sheets((kinds.Count + per - 1) / per);
            for (int n = 0; n < per && _sheet * per + n < kinds.Count; n++)
            {
                int i = _sheet * per + n;
                var info = Monsters.Get(kinds[i]);
                bool has = p.Has(info.Kind), on = _picked == info.Kind.ToString();
                _menu.AddButton(info.Name + (info.Kind == mine ? "  *" : has ? "" : "  (shop)"), new Vector2(n % 2 == 0 ? -0.85f : 0.85f, 0.68f - (n / 2) * 0.33f), new Vector2(1.62f, 0.29f), () => { _picked = info.Kind.ToString(); Fill(); })
                    .SetStyle(on ? "Yellow" : info.Kind == mine ? "ButtonOn" : has ? "Button" : "ButtonOff");
            }
            var pick = kinds.FirstOrDefault(k => k.ToString() == _picked);
            var it = Monsters.Get(pick);
            bool own = p.Has(pick);
            var item = ShopCatalog.For(pick);
            _side = SidePanel.Open(_menu, _side, it.Name, $"{it.Perk}: {it.PerkTip}\nSpeed {Dots(it.Speed, 6f)}  Health {Dots(it.Hp, 480f)}", Looks.Monster(pick, 0.95f),
                !own ? item.Bundle != null ? "IN THE ROADMAN BUNDLE" : item.Price + " COINS IN THE SHOP" : pick == mine ? "THIS IS YOU" : "SELECT", !own ? "ButtonOff" : pick == mine ? "ButtonOn" : "Yellow", () =>
                {
                    if (!own) { G.ShowHud($"{it.Name}: {item.Price} coins, level {item.Level}.\nIt's in the shop at the hub", 2.5f); return; }
                    p.Data.Monster = (int)pick;
                    p.Touch();
                    G.SendPicks();
                    Sfx.Play(Sfx.Voice(pick), G.Player.HeadPosition, 0.6f);
                    G.ShowHud("You'll be the " + it.Name, 1.5f);
                    Fill();
                });
        }

        int _sheet;
        /// <summary>The arrows at the bottom, when there's more than fits.</summary>
        void Sheets(int count)
        {
            _sheet = (_sheet + count) % count;
            if (count < 2) return;
            _menu.AddButton("<", new Vector2(-1.45f, -1.05f), new Vector2(0.4f, 0.22f), () => { _sheet--; Fill(); }).SetStyle("Yellow");
            _menu.ContentLabel($"{_sheet + 1} / {count}", new Vector2(-1.02f, -1.05f), 0.08f, Color.white);
            _menu.AddButton(">", new Vector2(-0.6f, -1.05f), new Vector2(0.4f, 0.22f), () => { _sheet++; Fill(); }).SetStyle("Yellow");
        }

        static Color Mine()
        {
            float r, g, b;
            Profile.ColorFromCode(Save.Data.R, Save.Data.G, Save.Data.B, out r, out g, out b);
            return new Color(Mathf.Lerp(0.08f, 1f, r), Mathf.Lerp(0.08f, 1f, g), Mathf.Lerp(0.08f, 1f, b));
        }

        /// <summary>Haircuts: look, pay, done. Hair sits where hats sit, so it's one or the other.</summary>
        void HairPage()
        {
            var p = Save.Profile;
            var all = ShopCatalog.Of(Slot.Hat).Where(i => i.Hair).ToList();
            const int per = 10;
            if (all.Count == 0) return;
            if (_picked == "") { var on = all.FirstOrDefault(p.Using) ?? all[0]; _picked = on.Id; _sheet = all.IndexOf(on) / per; }
            Sheets((all.Count + per - 1) / per);
            for (int i = 0; i < per && _sheet * per + i < all.Count; i++)
            {
                var h = all[_sheet * per + i];
                bool has = p.Owns(h.Id), wears = has && p.Using(h);
                _menu.AddButton(h.Name + (wears ? "  *" : has ? "" : "  " + h.Price), new Vector2(i % 2 == 0 ? -0.85f : 0.85f, 0.68f - (i / 2) * 0.33f), new Vector2(1.62f, 0.29f), () => { _picked = h.Id; Fill(); })
                    .SetStyle(_picked == h.Id ? "Yellow" : wears ? "ButtonOn" : has ? "Button" : "ButtonOff");
            }
            _menu.ContentLabel(p.Data.Bananas + " COINS", new Vector2(0.75f, -1.05f), 0.066f, Gold);
            var pick = all.FirstOrDefault(h => h.Id == _picked) ?? all[0];
            bool own = p.Owns(pick.Id), worn = own && p.Using(pick);
            _side = SidePanel.Open(_menu, _side, pick.Name, string.IsNullOrEmpty(pick.Tip) ? " " : pick.Tip, Looks.Monkey(Mine(), 0.9f, pick.Id, "", ""), own ? worn ? "SHAVE IT OFF" : "WEAR IT" : "CUT IT: " + pick.Price + " COINS", worn ? "ButtonOn" : own || p.Data.Bananas >= pick.Price ? "Yellow" : "ButtonOff", () =>
            {
                if (!own)
                {
                    var r = p.Buy(pick.Id);
                    if (r != BuyResult.Bought) { G.ShowHud(r == BuyResult.LevelTooLow ? "Level " + pick.Level + " first" : "Not enough coins", 2f); return; }
                    Sfx.Play(Sfx.Coin, G.Player.HeadPosition, 0.6f);
                }
                p.ToggleEquip(pick.Id);
                Sfx.Play(Sfx.Snip, G.Player.HeadPosition, 0.7f);
                Fill();
            });
        }

        void AbilityPage()
        {
            var p = Save.Profile;
            var mine = Abilities.Clamp(p.Data.Ability);
            var all = Abilities.All.Where(a => a != Ability.IronBoscis || p.Has(a)).ToList();
            const int per = 10;
            if (_picked == "") { _picked = mine.ToString(); _sheet = Mathf.Max(0, all.IndexOf(mine)) / per; }
            Sheets((all.Count + per - 1) / per);
            for (int i = 0; i < per && _sheet * per + i < all.Count; i++)
            {
                var a = all[_sheet * per + i];
                bool has = p.Has(a);
                _menu.AddButton(Abilities.Name(a) + (a == mine ? "  *" : has ? "" : "  (shop)"), new Vector2(i % 2 == 0 ? -0.85f : 0.85f, 0.68f - (i / 2) * 0.33f), new Vector2(1.62f, 0.29f), () => { _picked = a.ToString(); Fill(); })
                    .SetStyle(_picked == a.ToString() ? "Yellow" : a == mine ? "ButtonOn" : has ? "Button" : "ButtonOff");
            }
            _menu.ContentLabel((G.Player.InVR ? "A button" : "Q") + " uses it", new Vector2(0.75f, -1.05f), 0.066f, Soft);
            var pick = all.FirstOrDefault(a => a.ToString() == _picked);
            bool own = p.Has(pick);
            var item = ShopCatalog.For(pick);
            _side = SidePanel.Open(_menu, _side, Abilities.Name(pick), $"{item.Tip}.\nReady again after {Abilities.Cooldown(pick):0} s", Looks.Skill(pick, 0.85f),
                !own ? item.Bundle != null ? "IN THE ROADMAN BUNDLE" : item.Price + " COINS IN THE SHOP" : pick == mine ? "USING IT" : "SELECT", !own ? "ButtonOff" : pick == mine ? "ButtonOn" : "Yellow", () =>
                {
                    if (!own) { G.ShowHud(item.Bundle != null ? "It comes with the free bundle.\nTake the lift in the lab" : $"{item.Name}: {item.Price} coins, level {item.Level}.\nTake the lift in the lab", 2.5f); return; }
                    p.Data.Ability = (int)pick;
                    p.Touch();
                    G.SendPicks();
                    Sfx.Play(Sfx.Power, G.Player.HeadPosition, 0.6f);
                    Fill();
                });
        }

        // ---------------------------------------------------------------- quests

        void QuestPage()
        {
            var list = Save.Profile.TodaysQuests(Game.Today);
            for (int i = 0; i < list.Count; i++)
            {
                int index = i, got = Save.Data.QuestProgress[i];
                var q = list[i];
                bool done = got >= q.Goal, claimed = Save.Data.QuestClaimed[i];
                float y = 0.62f - i * 0.46f;
                _menu.ContentLabel(q.Text, new Vector2(-0.45f, y + 0.08f), 0.085f, Color.white);
                _menu.ContentLabel($"{got} / {q.Goal}     {q.Reward} coins + {Levels.QuestXp} XP", new Vector2(-0.45f, y - 0.1f), 0.066f, done ? new Color(0.5f, 1f, 0.6f) : Soft);
                _menu.AddButton(claimed ? "DONE" : done ? "CLAIM" : "NOT YET", new Vector2(1.22f, y), new Vector2(0.85f, 0.32f), () =>
                {
                    int before = Save.Profile.Level, n = Save.Profile.ClaimQuest(Game.Today, index);
                    if (n <= 0) return;
                    bool up = Save.Profile.Level > before;
                    Sfx.Play(up ? Sfx.Win : Sfx.Coin, G.Player.HeadPosition);
                    G.ShowHud($"+{n} coins, +{Levels.QuestXp} XP" + (up ? $"\nLEVEL {Save.Profile.Level}!" : ""), 2.5f);
                    Fill();
                }).SetStyle(claimed ? "ButtonOff" : done ? "Yellow" : "Button");
            }
            var p = Save.Profile;
            int from = Levels.XpFor(p.Level), to = Levels.XpFor(p.Level + 1);
            _menu.ContentLabel(p.Level >= Levels.Max ? $"LEVEL {p.Level}" : $"LEVEL {p.Level}     {p.Data.Xp - from} / {to - from} XP     {p.Data.Bananas} COINS", new Vector2(0, -0.78f), 0.09f, Gold);
        }

        // ---------------------------------------------------------------- settings

        void SettingsPage()
        {
            var d = Save.Data;
            Sheets(2);
            if (_sheet == 1) { MoreSettings(d); return; }
            _menu.AddButton("Gore: " + (!d.Gore ? "OFF" : d.Cheese ? "CHEESE" : "BLOOD"), Spot(0), Small, () =>
            {
                if (!d.Gore) { d.Gore = true; d.Cheese = false; } else if (!d.Cheese) d.Cheese = true; else { d.Gore = false; d.Cheese = false; }
                Save.Profile.Touch();
                G.ApplyMood();
                Fill();
            }).SetStyle(!d.Gore ? "ButtonOff" : d.Cheese ? "Yellow" : "ButtonRed");
            Blur(d, 1);
            Option(2, "Voice chat", d.Voice, () => d.Voice = !d.Voice);
            Option(3, "Snap turning", d.SnapTurn, () => d.SnapTurn = !d.SnapTurn);
            Option(4, "Mimic copies my voice", d.MimicVoice, () => d.MimicVoice = !d.MimicVoice);
            Option(5, "Rip my own limbs", d.SelfRip, () => d.SelfRip = !d.SelfRip);
            Option(6, "Music", d.Music, () => d.Music = !d.Music);
            Option(7, "Monkey noises", d.BotVoices, () => d.BotVoices = !d.BotVoices);
            Option(8, "Dark edges when fast", d.Comfort, () => d.Comfort = !d.Comfort);
            Option(9, "Show frames per second", d.ShowFps, () => d.ShowFps = !d.ShowFps);
            _menu.AddButton("VIDEO SETTINGS", Spot(10), Small, () => { _page = VideoAt; _sheet = 0; Fill(); }).SetStyle("Yellow");
            _menu.AddButton("BACK TO THE HUB", Spot(11), Small, () => { Close(); G.LeaveToHub(); }).SetStyle("Yellow");
            Dial(0, $"Sound {Mathf.RoundToInt(d.Volume * 10)}", by => d.Volume = Mathf.Clamp01(d.Volume + by * 0.1f));
            // Everybody holds their controllers a bit differently.
            Dial(1, $"Hands up/down {d.HandTilt * 15}°", by => d.HandTilt = Mathf.Clamp(d.HandTilt + by, -6, 6));
            Dial(2, $"Hands roll {d.HandRoll * 15}°", by => d.HandRoll = Mathf.Clamp(d.HandRoll + by, -12, 12));
            _menu.ContentLabel(
                "Push the ground with your hands. Grip grabs, trigger uses, A is your ability.\nPress the left stick: flashlight. Hip and shoulders: your slots (squeeze to take, let go to put back).\nPoint at a button and pull the trigger, or poke it. Y spawn menu, hold X for the hub.\nCars: grab the wheel, right trigger drives, left trigger brakes, B gets out.",
                new Vector2(0, -0.74f), 0.058f, Soft);
            _menu.ContentLabel("Boscis v" + Application.version + "   " + Save.Credits, new Vector2(0.75f, -1.05f), 0.05f, Gold);
        }

        void MoreSettings(SaveData d)
        {
            _menu.AddButton("SPAWN THE CAMERA", Spot(0), Small, () => { Close(); PeelCam.Spawn(); }).SetStyle("Button");
            if (d.WayOut > 0) _menu.AddButton($"THE WAY OUT: {WayOut.At(d.WayOut).Level}\nSTART OVER", Spot(2), Small, () => { d.WayOut = 0; Save.Profile.Touch(); Fill(); }).SetStyle("ButtonOff");
            if (PeelCam.Recording) _menu.AddButton("STOP RECORDING", Spot(1), Small, () => { PeelCam.StopNow(); Fill(); }).SetStyle("ButtonRed");
            _menu.ContentLabel("The camera: squeeze a grip to hold it, let go and it floats.\nThe trigger of the hand that holds it takes the picture..", new Vector2(0, -0.1f), 0.066f, Soft);
        }
        void Blur(SaveData d, int spot)
        {
            string[] blur = { "OFF", "A BIT", "LOTS" };
            _menu.AddButton("Motion blur: " + blur[Mathf.Clamp(d.MotionBlur, 0, 2)], Spot(spot), Small, () => { d.MotionBlur = (d.MotionBlur + 1) % 3; Save.Profile.Touch(); Rush.Refresh(G.Player); Fill(); }).SetStyle(d.MotionBlur > 0 ? "ButtonOn" : "ButtonOff");
        }

        // ---------------------------------------------------------------- video

        static readonly string[] Tells =
        {
            "Looks as good as your headset can keep up with, and turns things down when it stutters.",
            "As fast as it gets: a slightly smaller picture, a bit of grass, details close by only.",
            "Bumpy textures, the sun's shadows, grass everywhere, details far away.",
            "PRETTY plus real materials that reflect the room, glowing light and film colours.",
            "Everything: mirrors in water and wet floors, light in the mist, and rain. Heavy.",
            "What you picked on the next page."
        };

        /// <summary>How the game looks: say which headset you have and it sets itself up, or pick a style, or put your own together on the next page.</summary>
        void VideoPage()
        {
            var d = Save.Data;
            Sheets(3);
            if (_sheet == 1) { OwnVideo(); return; }
            if (_sheet == 2) { WhichHeadset(); return; }
            var on = Pace.Style;
            for (int i = 0; i < Look.Names.Length; i++)
            {
                var s = (Style)i;
                bool can = Look.Can(s, Pace.On);
                var b = _menu.AddButton(Look.Names[i], new Vector2(-1.13f + i % 3 * 1.13f, 0.62f - i / 3 * 0.36f), new Vector2(1.08f, 0.32f), () =>
                {
                    if (!can) { G.ShowHud("Too heavy for this headset.\nEPIC is the most it can do", 2.5f); return; }
                    if (s == Style.Own && d.OwnLook == 0) d.OwnLook = Pace.Look.Pack();
                    d.Graphics = (int)s;
                    Save.Profile.Touch();
                    Pace.Restart();
                    Fill();
                });
                b.SetStyle(!can ? "ButtonOff" : s == on ? "ButtonOn" : s == Style.RayTracing ? "Yellow" : "Button");
                if (!can) b.Text.color = new Color(0.45f, 0.48f, 0.52f);
            }
            _menu.ContentLabel(Tells[(int)on], new Vector2(0, -0.14f), 0.066f, Color.white);
            _menu.AddButton("My headset:  " + Look.Headsets[(int)Pace.On], new Vector2(-0.57f, -0.42f), new Vector2(2.2f, 0.26f), () => { _sheet = 2; Fill(); }).SetStyle("Button");
            _menu.AddButton("FPS: " + (d.ShowFps ? "ON" : "OFF"), new Vector2(1.13f, -0.42f), new Vector2(1.08f, 0.26f), () => { d.ShowFps = !d.ShowFps; Save.Profile.Touch(); Fill(); }).SetStyle(d.ShowFps ? "ButtonOn" : "ButtonOff");
            _menu.ContentLabel($"{Mathf.RoundToInt(Pace.Fps)} frames per second right now", new Vector2(0, -0.70f), 0.066f, Pace.Fps > 65f ? new Color(0.5f, 1f, 0.6f) : Gold);
        }

        void WhichHeadset()
        {
            _menu.ContentLabel("Which headset are you on? The game sets itself up for it.", new Vector2(0, 0.74f), 0.075f, Color.white);
            for (int i = 1; i < Look.Headsets.Length; i++)
            {
                var h = (Headset)i;
                _menu.AddButton(Look.Headsets[i], new Vector2(i % 2 == 1 ? -0.85f : 0.85f, 0.46f - (i - 1) / 2 * 0.3f), new Vector2(1.62f, 0.26f), () =>
                {
                    Save.Data.Headset = (int)h;
                    var best = Look.Best(Pace.On);
                    Save.Data.Graphics = (int)best;
                    Save.Profile.Touch();
                    Pace.Restart();
                    Sfx.Play(Sfx.Power, G.Player.HeadPosition, 0.4f);
                    G.ShowHud("Set up for " + Look.Headsets[(int)Pace.On] + ":\n" + Look.Names[(int)best], 2.5f);
                    _sheet = 0;
                    Fill();
                }).SetStyle(h == Pace.On ? "ButtonOn" : "Button");
            }
            _menu.ContentLabel("Not sure? Leave it: AUTO finds out by itself.", new Vector2(0, -0.74f), 0.066f, Soft);
        }

        void OwnVideo()
        {
            var l = Pace.Look;
            bool strong = Look.Can(Style.RayTracing, Pace.On);
            string[] grass = { "OFF", "A BIT", "NORMAL", "LOTS" }, far = { "NEAR", "NORMAL", "FAR" };
            Pick(0, "Sharpness: " + l.Sharp + "%", true, () => { l.Sharp = l.Sharp >= 130 ? 70 : l.Sharp + 10 - l.Sharp % 10; Mine(l); });
            Pick(1, "Grass: " + grass[l.Grass], l.Grass > 0, () => { l.Grass = (l.Grass + 1) % 4; Mine(l); });
            Pick(2, "Details: " + far[l.Far], l.Far > 0, () => { l.Far = (l.Far + 1) % 3; Mine(l); });
            Switch(3, "Bumpy textures", l.Bumps, () => { l.Bumps = !l.Bumps; Mine(l); });
            Switch(4, "Shadows", l.Shadows, () => { l.Shadows = !l.Shadows; Mine(l); });
            Switch(5, "Real materials", l.Shine, () => { l.Shine = !l.Shine; Mine(l); });
            Switch(6, "Bloom", l.Bloom, () => { l.Bloom = !l.Bloom; Mine(l); });
            Switch(7, "Film colours", l.Grade, () => { l.Grade = !l.Grade; Mine(l); });
            Blur(Save.Data, 8);
            Switch(9, "Mirrors", l.Mirrors, () => { l.Mirrors = !l.Mirrors; Mine(l); }, strong);
            Switch(10, "Light in the mist", l.Air, () => { l.Air = !l.Air; Mine(l); }, strong);
            Switch(11, "Rain", l.Rain, () => { l.Rain = !l.Rain; Mine(l); }, strong);
            _menu.ContentLabel("Change anything here and it's MY OWN.\nSharpness, shadows and mirrors cost the most.", new Vector2(0, -0.5f), 0.066f, Soft);
            _menu.ContentLabel($"{Mathf.RoundToInt(Pace.Fps)} fps", new Vector2(0.75f, -1.05f), 0.066f, Gold);
        }

        void Mine(Look l)
        {
            Save.Data.OwnLook = l.Pack();
            Save.Data.Graphics = (int)Style.Own;
            Save.Profile.Touch();
            Pace.Restart();
            Fill();
        }

        void Pick(int i, string name, bool on, System.Action turn) => _menu.AddButton(name, Spot(i), Small, turn).SetStyle(on ? "ButtonOn" : "ButtonOff");

        void Switch(int i, string name, bool on, System.Action flip, bool can = true)
        {
            var b = _menu.AddButton(name + (on ? ": ON" : ": OFF"), Spot(i), Small, () => { if (can) flip(); else G.ShowHud("Too heavy for this headset", 2f); });
            b.SetStyle(on ? "ButtonOn" : "ButtonOff");
            if (!can) b.Text.color = new Color(0.45f, 0.48f, 0.52f);
        }

        static readonly Vector2 Small = new Vector2(1.08f, 0.21f);

        /// <summary>A number with - and + next to it, in the row under the switches.</summary>
        void Dial(int i, string name, System.Action<int> turn)
        {
            float x = -1.13f + i * 1.13f, y = -0.36f;
            _menu.ContentLabel(name, new Vector2(x, y), 0.056f, Color.white);
            foreach (int by in new[] { -1, 1 })
            {
                int way = by;
                _menu.AddButton(by < 0 ? "-" : "+", new Vector2(x + by * 0.44f, y), new Vector2(0.18f, 0.2f), () => { turn(way); Save.Profile.Touch(); Fill(); });
            }
        }

        static Vector2 Spot(int i) => new Vector2(-1.13f + (i % 3) * 1.13f, 0.70f - (i / 3) * 0.25f);

        void Option(int i, string name, bool on, System.Action flip)
        {
            _menu.AddButton(name + (on ? ": ON" : ": OFF"), Spot(i), Small, () =>
            {
                flip();
                Save.Profile.Touch();
                G.ApplyMood();
                Fill();
            }).SetStyle(on ? "ButtonOn" : "ButtonOff");
        }

        // ---------------------------------------------------------------- mods

        void ModPage()
        {
            var d = Save.Data;
            Sheets(3);
            if (_sheet == 1)
            {
                Mod(0, "GIANT", Mods.Giant, () => { Mods.Giant = !Mods.Giant; Mods.Tiny = false; });
                Mod(1, "TINY", Mods.Tiny, () => { Mods.Tiny = !Mods.Tiny; Mods.Giant = false; });
                Mod(2, "SUPER JUMP", Mods.SuperJump, () => Mods.SuperJump = !Mods.SuperJump);
                Mod(3, "GHOST", Mods.Ghost, () => Mods.Ghost = !Mods.Ghost);
                Mod(4, "SPIDER CLIMB", Mods.Spider, () => Mods.Spider = !Mods.Spider);
                Mod(5, "STICKY HANDS", Mods.Sticky, () => Mods.Sticky = !Mods.Sticky);
                Mod(6, "FAST GUNS", Mods.Endless, () => Mods.Endless = !Mods.Endless);
                Mod(7, "EXPLODING PUNCHES", Mods.Boom, () => Mods.Boom = !Mods.Boom);
                _menu.ContentLabel("Spider: walls hold on to you.\nSticky: squeeze a grip and your hand stays where it is.", new Vector2(0, -0.72f), 0.066f, Soft);
                return;
            }
            if (_sheet == 2)
            {
                Mod(0, "BIG HEAD", Mods.BigHead, () => Mods.BigHead = !Mods.BigHead);
                Mod(1, "UPSIDE DOWN", Mods.UpsideDown, () => Mods.UpsideDown = !Mods.UpsideDown);
                Mod(2, "RAINBOW", Mods.Rainbow, () => Mods.Rainbow = !Mods.Rainbow);
                Mod(3, "TRAILS", Mods.Trails, () => Mods.Trails = !Mods.Trails);
                Mod(4, "DISCO", Mods.Disco, () => Mods.Disco = !Mods.Disco);
                Mod(5, "SLOW MOTION", Mods.SlowMotion, () => { if (G.Net.PlayerCount > 1) G.ShowHud("Only when you're alone:\nthe others live in normal time", 2f); else Mods.SlowMotion = !Mods.SlowMotion; });
                _menu.ContentLabel("Look in a mirror. Everybody else sees it anyway.", new Vector2(0, -0.72f), 0.066f, Soft);
                return;
            }
            Mod(0, "FLY", Mods.Fly, () => Mods.Fly = !Mods.Fly);
            Mod(1, "SPEED", Mods.Speed, () => Mods.Speed = !Mods.Speed);
            Mod(2, "LOW GRAVITY", Mods.LowGravity, () => Mods.LowGravity = !Mods.LowGravity);
            Mod(3, "PLATFORMS", Mods.Platforms, () => Mods.Platforms = !Mods.Platforms);
            Mod(4, "LONG ARMS (VR)", d.LongArms, () => d.LongArms = !d.LongArms);
            _menu.AddButton("SPAWN CASH  +$5000", new Vector2(0.95f, -1.05f), new Vector2(1f, 0.22f), () => { Save.Profile.Cash(5000); Sfx.Play(Sfx.Coin, G.Player.HeadPosition); G.ShowHud("$" + d.Cash, 1.2f); }).SetStyle("ButtonOn");
            Mod(5, "CAN'T BE CAUGHT", Mods.Invincible, () => Mods.Invincible = !Mods.Invincible);
            _menu.ContentLabel($"Fly speed  {d.FlySpeed}", new Vector2(-0.95f, -0.32f), 0.08f, Color.white);
            _menu.AddButton("-", new Vector2(-1.52f, -0.32f), new Vector2(0.26f, 0.24f), () => Fly(-2));
            _menu.AddButton("+", new Vector2(-0.38f, -0.32f), new Vector2(0.26f, 0.24f), () => Fly(2));
            _menu.AddButton("UNLOCK ALL", new Vector2(0.32f, -0.32f), new Vector2(0.86f, 0.27f), UnlockAll).SetStyle("Yellow");
            _menu.AddButton("ALL OFF", new Vector2(1.24f, -0.32f), new Vector2(0.8f, 0.27f), () => { Mods.Reset(); d.LongArms = false; Save.Profile.Touch(); Fill(); }).SetStyle("ButtonRed");
            _menu.ContentLabel(G.Player.InVR ? "Fly: left stick moves you, right stick goes up and down,\na trigger flies where you look.\nPlatforms: squeeze a grip in the air and hold on." : "Fly: WASD, up with Space, down with Ctrl.\nPlatforms: hold Space in the air and you stand on one.", new Vector2(0, -0.72f), 0.07f, Soft);
        }

        void Fly(int by) { Save.Data.FlySpeed = Mathf.Clamp(Save.Data.FlySpeed + by, 2, 30); Save.Profile.Touch(); Fill(); }

        void Mod(int i, string name, bool on, System.Action flip)
        {
            _menu.AddButton(name + (on ? ": ON" : ": OFF"), new Vector2(i % 2 == 0 ? -0.85f : 0.85f, 0.66f - (i / 2) * 0.33f), new Vector2(1.62f, 0.28f), () => { flip(); Save.Profile.Touch(); Fill(); }).SetStyle(on ? "ButtonOn" : "ButtonOff");
        }

        public static void UnlockAll()
        {
            Save.Profile.UnlockAll();
            Sfx.Play(Sfx.Win, G.Player.HeadPosition);
            G.ShowHud("Everything is yours: the whole shop,\nlevel 50, VIP", 3.5f);
        }

        void OnDestroy() => IsOpen = false;

        // for the automatic playtest
        public void DevOpen(int page) { if (page < 0) Close(); else Open(page); }
        public void DevPick(string what) { _picked = what; Fill(); }
    }
}
