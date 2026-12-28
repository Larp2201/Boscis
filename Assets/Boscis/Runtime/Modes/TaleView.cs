using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The story as you see it: the gang where it hangs around, what to do now, how far it is, and the films.</summary>
    public class TaleView : MonoBehaviour
    {
        static Game G => Game.Instance;
        public static TaleView Now { get; private set; }
        int _mission = -1, _step, _films = -1;
        byte _end;
        float _left;
        string _home = "";
        Vector3? _to;
        readonly List<GameObject> _gang = new List<GameObject>();
        static readonly string[] Hats = { "CapRed", "HatBeanie", "HatFedora", "HatMiner", "HatCaptain" }, Faces = { "Glasses", "", "FaceMonocle", "FaceGoggles", "FaceMoustache" }, Coats = { "Dungarees", "Puffer", "SuitGrey", "HiVis", "HawaiiRed" };
        /// <summary>For the automatic playtest.</summary>
        public static int Crew => Now != null ? Now._gang.Count : 0;

        void Awake() { Now = this; }
        void OnDestroy() { if (Now == this) Now = null; }

        public void Hear(RoundInfo r)
        {
            _to = null;
            Again = false;
            foreach (var o in r.Options)
            {
                if (o.StartsWith("way-again")) { Again = true; continue; }
                if (!o.StartsWith("way-tale") && !o.StartsWith("way-film") && !o.StartsWith("tale")) continue;
                var p = o.Split(' ');
                int n; float x, y, z;
                if (p.Length < 5 || !int.TryParse(p[1], out n) || !F(p[2], out x) || !F(p[3], out y) || !F(p[4], out z)) continue;
                if (p[0] == "way-tale") { _mission = n; _step = Mathf.RoundToInt(x); _end = (byte)Mathf.RoundToInt(y); _left = z; }
                else if (p[0].StartsWith("way-film")) { if (_films != n) { _films = n; if (!Film.On) Film.Tell(p[0].Substring(8)); } }
                else if (p[0] == "talego" || p[0] == "talestart") _to = new Vector3(x, y, z);
            }
            if (_films < 0) _films = 0;
            string home = _mission <= 0 ? "villa" : _mission == 1 ? "town" : _mission == 2 ? "" : Tale.Home(_mission);
            string who = home + _mission + _end;
            if (who == _home) return;
            _home = who;
            foreach (var g in _gang) if (g != null) Destroy(g);
            _gang.Clear();
            Vector3 at;
            if (!IslandMap.Spots.TryGetValue(home, out at)) return;
            for (int i = 0; i < 5; i++)
            {
                if (!Tale.Here((Pal)i, _mission <= 0 ? Tale.Gold : _mission, _end)) continue;
                var q = Quaternion.Euler(0, -56f + i * 28f, 0);
                Vector3 p = at + q * Vector3.forward * 3.4f, on;
                if (GameMap.NavPoint(p, 2f, out on)) p = on;
                var k = Keeper.Create(transform, new Pose(p, q * Quaternion.Euler(0, 180f, 0)), 200 + i * 7, Hats[i], Faces[i], Coats[i]);
                Make.Text(k.transform, ((Pal)i).ToString().ToUpperInvariant(), Vector3.up * 1.35f, 0.16f, new Color(1f, 0.85f, 0.4f)).transform.localRotation = Quaternion.Euler(0, 180f, 0);
                _gang.Add(k.gameObject);
            }
        }
        static bool F(string s, out float f) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);

        /// <summary>Your next step, for the corner of your eye and for the watch.</summary>
        public string Line
        {
            get
            {
                var c = Tale.Get(_mission);
                if (c == null) return "";
                var s = Tale.Of(_mission, _end);
                string t = _step < 1 || _step > s.Length ? "NEXT: " + c.Name : s[_step - 1].Say;
                if (_step > 0 && _left > 0f) t += "  " + Mathf.CeilToInt(_left) + " s";
                return t;
            }
        }
        /// <summary>A mission is running; and is it one you're only doing again?</summary>
        public bool Playing => _mission > 0 && _step > 0;
        public bool Again { get; private set; }
        public Vector3? To => _to;
        public string Title { get { var c = Tale.Get(_mission); return c == null ? "" : _mission + ". " + c.Name; } }

        public void Say(StringBuilder sb)
        {
            string l = Line;
            if (l == "") return;
            sb.Append(l);
            if (_to.HasValue) { Vector3 d = _to.Value - G.Player.HeadPosition; d.y = 0; sb.Append("  ").Append((int)d.magnitude).Append(" m"); }
            sb.Append('\n');
        }
    }
}
