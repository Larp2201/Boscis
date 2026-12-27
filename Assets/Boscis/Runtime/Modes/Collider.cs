using System.Collections;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The rules of the accelerator: every twenty seconds it fires. Whoever is in the tunnel changes for twenty seconds; whoever is too near the spot where the beams meet blows up five seconds later.</summary>
    public abstract partial class ModeController
    {
        public const float ZapEvery = 20f, Fuse = 5f;
        static readonly Doing[] Changes = { Doing.Giant, Doing.Tiny, Doing.BigHead, Doing.Wings, Doing.Rainbow | Doing.Trail, Doing.Disco | Doing.BigHead, Doing.Bubble };
        /// <summary>For the automatic playtest: how often it fired, how many changed, how many blew up.</summary>
        public static int Fired, Changed, Blown;
        float _zap;
        bool _humming;
        int _nextChange;

        void Zaps(float dt)
        {
            if (Info.Phase == RoundPhase.Countdown || Info.Phase == RoundPhase.Over) { _zap = 0f; _humming = false; return; }
            _zap += dt;
            if (!_humming && _zap >= ZapEvery - TubeShow.Charge) { _humming = true; G.Emit(new NetAct { Kind = ActKind.Fx, A = 107 }); }
            if (_zap < ZapEvery) return;
            _zap = 0f;
            _humming = false;
            Fired++;
            foreach (var a in Actors.ToList())
            {
                if (!a.Alive || a.Gone || a.InFilm || Time.time < a.ClearUntil || !Map.Tube.In(a.Body)) continue;
                if ((a.Body - Map.Tube.Point).sqrMagnitude < Map.Tube.Near * Map.Tube.Near) { StartCoroutine(Doomed(a)); continue; }
                Changed++;
                a.Mutate(Changes[_nextChange++ % Changes.Length], ZapEvery);
            }
        }

        /// <summary>For the automatic playtest: charge it now.</summary>
        public void DevZap() { _zap = ZapEvery - TubeShow.Charge; _humming = false; }

        IEnumerator Doomed(Actor a)
        {
            for (int left = (int)Fuse; left > 0; left--)
            {
                if (a.Gone || !a.Alive || a.Over || a.InFilm) yield break;
                a.Hud($"TOO CLOSE TO THE COLLISION\n{left}", 0.95f);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 108, B = a.Id, F = left });
                yield return new WaitForSeconds(1f);
            }
            if (a.Gone || !a.Alive || a.Over || a.InFilm || Info.Phase == RoundPhase.Over) yield break;
            Blown++;
            Booms++;
            G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(a.Body), F = 3f });
            Kill(null, a);
            if (!a.Alive) Apart(a, Vector3.up * 5f, 4);
            if (!Combat && !Mortal) Returns(a, 4f);
        }

        /// <summary>In a mode where nobody ever dies: back again after a moment.</summary>
        void Returns(Actor a, float after) => StartCoroutine(Later(after, () => { if (a.Gone || a.Alive || a.Over) return; a.Revive(); Put(a, SafeSpot(a)); Dirty(); }));
    }
}
