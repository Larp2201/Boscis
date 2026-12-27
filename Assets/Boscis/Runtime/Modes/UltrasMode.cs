using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>ULTRAS CLASH: ten against ten, blue side against green side. Fists only; flares and flags are allowed. First side to 40 knockouts.</summary>
    public class UltrasMode : PartyMode
    {
        protected override int Fill => 20;
        protected override bool Combat => true;
        protected override float Length => 300f;
        public const int Goal = 40;
        public static readonly Color[] Coats = { new Color(0.08f, 0.24f, 0.85f), new Color(0.05f, 0.5f, 0.2f) };
        static readonly string[] Names = { "BLUE", "GREEN" };
        readonly Vector3[] _home = new Vector3[2];
        readonly int[] _won = new int[2];
        readonly Dictionary<int, WeaponId> _brings = new Dictionary<int, WeaponId>();
        float _charge = 6f;

        protected override void Setup()
        {
            Ends(out _home[0], out _home[1]);
            // On a big map they start close enough to see each other's smoke.
            Vector3 mid = Map.Nearest((_home[0] + _home[1]) * 0.5f, (_home[0] + _home[1]) * 0.5f), way = _home[1] - _home[0];
            way.y = 0;
            for (int t = 0; t < 2; t++)
            {
                if (way.magnitude < 44f) break;
                Vector3 want = mid + way.normalized * (t == 0 ? -20f : 20f), spot;
                if (GameMap.NavPoint(want, 6f, out spot)) _home[t] = spot;
            }
            int i = 0;
            foreach (var a in Shuffled(People).Concat(Bots.Select(b => (Actor)b.Actor))) Join(a, i++);
            foreach (var a in People) a.Hud($"ULTRAS CLASH\nYou're with the {Names[a.Team]} SIDE. Fists only!", 5f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(_home[0]) });
            Show();
        }

        void Join(Actor a, int n)
        {
            a.Team = (byte)(n % 2);
            bool green = a.Team == 1;
            int row = n / 2;
            // Somebody has the flag, four or so have a flare, the rest have their hands free.
            _brings[a.Id] = !a.IsBot ? WeaponId.None : row % 5 == 1 ? (green ? WeaponId.FlagGreen : WeaponId.FlagBlue) : row % 2 == 0 ? (green ? WeaponId.PyroGreen : WeaponId.PyroBlue) : WeaponId.None;
            Put(a, Open(_home[a.Team], 4.5f), _home[1 - a.Team]);
            Kit(a);
        }

        /// <summary>Somewhere round this place where nothing's in your face.</summary>
        Vector3 Open(Vector3 at, float far)
        {
            Vector3 best = at;
            float most = -1f;
            for (int i = 0; i < 7; i++)
            {
                Vector3 p = Round(at, far);
                float free = 3f;
                for (int k = 0; k < 8; k++)
                {
                    RaycastHit hit;
                    if (Physics.Raycast(p + Vector3.up * 0.9f, Quaternion.Euler(0, k * 45f, 0) * Vector3.forward, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) free = Mathf.Min(free, hit.distance);
                }
                if (free > most) { most = free; best = p; }
            }
            return best;
        }

        void Kit(Actor a)
        {
            a.Give(WeaponId.None, true);
            if (a.IsBot) { WeaponId w; if (_brings.TryGetValue(a.Id, out w) && w != WeaponId.None) a.Give(w, true); return; }
            a.Give(a.Team == 1 ? WeaponId.FlagGreen : WeaponId.FlagBlue, true);
            a.Give(a.Team == 1 ? WeaponId.PyroGreen : WeaponId.PyroBlue, true);
        }

        void Show() { Info.Goal = $"BLUE {_won[0]} : {_won[1]} GREEN"; Dirty(); }

        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && by.Team != target.Team;

        protected override void Tick(float dt)
        {
            Falling();
            _charge -= dt;
            if (!Now(dt)) return;
            foreach (var b in Bots)
            {
                var me = b.Actor;
                if (!me.Alive) continue;
                // First everybody stands there singing, then they all go at once.
                if (_charge > 0f) { b.Foe = null; b.Goal = null; b.Act = Gesture.Cheer; continue; }
                if (b.Act == Gesture.Cheer) b.Act = Gesture.None;
                var foe = Nearest(b.transform.position, a => a.Team != me.Team);
                b.Goal = foe != null ? foe.Feet : (Vector3?)null;
                b.Foe = foe != null && (foe.Body - b.transform.position).sqrMagnitude < 400f ? foe : null;
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (by != null && by != target && by.Team != target.Team)
            {
                by.Score++;
                _won[by.Team & 1]++;
                Show();
                if (_won[by.Team & 1] >= Goal) { int side = by.Team; Finish($"THE {Names[side]} SIDE WINS!", a => a.Team == side, 60); return; }
            }
            Return(target, 4f, () => Round(_home[target.Team & 1], 4.5f), Kit);
        }

        protected override void TimeUp()
        {
            if (_won[0] == _won[1]) { Finish("A DRAW. SAME AGAIN NEXT WEEK?", null); return; }
            int side = _won[0] > _won[1] ? 0 : 1;
            Finish($"THE {Names[side]} SIDE WINS!", a => a.Team == side, 60);
        }
    }
}
