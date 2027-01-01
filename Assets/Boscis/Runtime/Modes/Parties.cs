using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What the small modes share: coming back after a while, falling off the map, and things everybody sees (Info.Options, drawn by PartyView).</summary>
    public abstract class PartyMode : ModeController
    {
        protected float Beat;
        /// <summary>Something for everybody to see: what it is, who has it (-1 = nobody) and where it is.</summary>
        protected static string Mark(string look, int owner, Vector3 at) => look + " " + owner + " " + Num.S(at.x) + " " + Num.S(at.y) + " " + Num.S(at.z);

        /// <summary>True twice a second or so: often enough to think.</summary>
        protected bool Now(float dt, float every = 0.4f)
        {
            Beat -= dt;
            if (Beat > 0f) return false;
            Beat = every;
            return true;
        }

        /// <summary>Off the edge: that's the end of you.</summary>
        protected void Falling()
        {
            foreach (var a in Actors.ToList()) if (a.Alive && a.Body.y < Map.Drop) Kill(a.LastHitBy, a);
        }

        protected void Return(Actor a, float after, System.Func<Vector3> where, System.Action<Actor> kit) => StartCoroutine(Later(after, () =>
        {
            if (a.Gone || a.Alive || !Playing) return;
            a.Revive();
            Put(a, where());
            kit(a);
            Dirty();
        }));
        protected void Gun(Actor a, WeaponId w) { a.Give(WeaponId.None); a.Give(w); }
        protected Actor First => Actors.OrderByDescending(a => a.Score).First();
        protected void All(string text, float seconds = 2f) => G.Emit(new NetAct { Kind = ActKind.HudAll, S = text, F = seconds });

        /// <summary>The two start points that are furthest from each other.</summary>
        protected void Ends(out Vector3 a, out Vector3 b)
        {
            var s = Map.RunnerSpawns.Concat(Map.MonsterSpawns).ToList();
            a = b = s[0];
            foreach (var p in s) foreach (var q in s) if ((p - q).sqrMagnitude > (a - b).sqrMagnitude) { a = p; b = q; }
        }

        /// <summary>A place to stand somewhere round this one.</summary>
    }
}
