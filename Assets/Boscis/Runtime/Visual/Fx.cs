using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Things everybody sees and hears: shots, booms, splats, ripped noses. Runs the same on every machine.</summary>
    public static class Fx
    {
        public static void Show(NetAct a)
        {
            Vector3 p = Num.U(a.P), q = Num.U(a.Q);
            var g = Game.Instance;
            switch (a.Kind)
            {
                case ActKind.Shot:
                    Gizmo.Hit(q);
                    PirateView.Hit(p, q, a.B, (WeaponId)a.A);
                    CabinView.Hit(p, q, a.B, (WeaponId)a.A);
                    var flies = Weapons.Get((WeaponId)a.A);
                    if (flies != null && flies.Messy) Mess.Fly(flies, p, q - p, a.F, a.B == g.MyId);
                    else if (flies != null && (flies.Thrown || flies.Id == WeaponId.BlackHole)) Lob.Fly(flies, p, q - p, a.F, a.B == g.MyId, a.B);
                    else if (flies != null && flies.Flies > 0f) Dart.Fly(flies, p, q - p, a.F > 0f ? a.F : 0f, a.B == g.MyId);
                    else Shot((WeaponId)a.A, p, q);
                    var shooter = a.B == g.MyId ? null : NetThing.Get(a.B);
                    if (shooter != null) shooter.Kicks((WeaponId)a.A);
                    if (a.B == g.MyId && g.Player.Tools.Loan != WeaponId.None) g.Player.Tools.Kicks();
                    break;
                case ActKind.Sound: Sfx.Play(Sfx.ByIndex(a.A), p, 0.9f); break;
                case ActKind.Wreck: if (a.A >= 10) WoodWall.Take(a); else Wrecks.Take(a); break;
                case ActKind.Explosion: Gore.Boom(p, Mathf.Clamp(a.F, 0.5f, 6f)); Shake(p, a.F * 3f); break;
                case ActKind.Fx:
                    if (a.A == 1) Gore.Burst(p, q.sqrMagnitude > 0.01f ? q : Vector3.up, 24);
                    else if (a.A == 10 || a.A == 11) { Holes.Show(a.B, (WeaponId)(int)a.F, a.S, a.A == 11); var shot = NetThing.Get(a.B); if (shot != null) shot.Winces(-shot.transform.forward); }
                    else if (a.A == 9) Bleed(NetThing.Get(a.B), p, q.sqrMagnitude > 0.01f ? q : Vector3.up);
                    else if (a.A == 2) { Gore.Burst(p, Vector3.up, 40); Lump.Throw(p, Vector3.up * 2f, 4, Save.Gore ? Inside.Flesh : Inside.Stuffing); Sfx.Play(Sfx.Splat, p); }
                    else if (a.A == 3) { Gore.Burst(p, Vector3.up, 55); Lump.Throw(p, Vector3.up * 3.5f, 6, Save.Gore ? Inside.Flesh : Inside.Stuffing); Sfx.Play(Sfx.Splat, p); Sfx.Play(Sfx.Rip, p); Shake(p, 8f); }
                    else if (a.A == 4) { Gore.Splash(p); Sfx.Play(Sfx.Splash, p); }
                    else if (a.A == 6) { Shock.Show(p, Mathf.Clamp(a.F, 1f, 8f)); Sfx.Play(Sfx.Slam, p); Shake(p, a.F * 2f); }
                    else if (a.A == 7) { Sfx.Play(Sfx.Growl, p); Boulder.Throw(p, q, Mathf.Clamp(a.F, 0.05f, 4f)); }
                    else if (a.A == 8) { Gore.Dust(p, Vector3.up, 30); Sfx.Play(Sfx.RockBreak, p); Shake(p, 6f); }
                    else if (a.A == 12) Headshot(a.B, p, q, a.F > 0.5f);
                    else if (a.A == 13) EchoMark.Ping(a.S, a.F);
                    else if (a.A == 15) { var board = Car.Of(NetThing.Get(a.B)); if (board != null) board.Show((Trick)Mathf.Clamp((int)a.F, 0, 6)); }
                    else if (a.A == 16) { var plane = Car.Of(NetThing.Get(a.B)); if (plane != null) plane.Scatter(p, q); }
                    else if (a.A == 17) { Sfx.Play(Sfx.Whoosh2, p, 0.9f); var kart = Car.Of(NetThing.Get(a.B)); if (kart != null && Game.Instance.Player.Car == kart) Game.Instance.ShowHud("BOOST!", 0.8f); }
                    else if (a.A == 19) { Sfx.Play(Sfx.Thud, p, Mathf.Clamp(a.F * 0.06f, 0.15f, 1f)); if (a.F > 9f) Gore.Dust(p + Vector3.down * 0.1f, Vector3.up, 6); }
                    else if (a.A == 20) { Sfx.Play(Sfx.Win, Game.Instance.Player.HeadPosition, 0.8f); StadiumMap.Cheer(a.B); Confetti.Throw(p + Vector3.up * 2f); }
                    else if (a.A == 18) Lift.Move(a.B, (int)a.F);
                    else if (a.A == 22) { var jeep = Car.Of(NetThing.Get(a.B)); if (jeep != null) jeep.DoorsAre((int)a.F & 3); }
                    else if (a.A == 21) Rope.Take(a.B, p, a.F > 0f);
                    else if (a.A == 23) Spores.Show(p, Mathf.Clamp(a.F, 1f, 8f));
                    else if (a.A == 24) IceSpikes.Show(p, q);
                    else if (a.A == 25) FireBreath.Show(a.B, p, q, Mathf.Clamp(a.F, 0.2f, 4f));
                    else if (a.A == 27) { var who = (a.S ?? "").Split(','); int by, to; if (who.Length == 2 && int.TryParse(who[0], out by) && int.TryParse(who[1], out to)) Film.Play((Finisher)a.B, by, to); }
                    else if (a.A == 30) Ablaze.On(a.B, a.F);
                    else if (a.A == 31) Iced.On(a.B, a.F);
                    else if (a.A == 104) Smear.On(a.B, p, q, (WeaponId)(int)a.F);
                    else if (a.A == 105) SnowSuit.On(a.B, a.F);
                    else if (a.A == 106) Mutant.On(a.B, (Doing)(int)p.x, a.F);
                    else if (a.A == 107) TubeShow.Go();
                    else if (a.A == 108) TubeShow.Tick(a.B, a.F);
                    else if (a.A == 32) Vapour.Blow(a.B, p, q, a.F, a.S == "o");
                    else if (a.A == 33) Hole.Open(p, a.F);
                    else if (a.A == 34) GrappleLine.Show(a.B, p, a.F, a.S ?? "r");
                    else if (a.A == 35) PowerShow.Blink(p, q);
                    else if (a.A == 37) Decoy.Send(a.B, p, q, a.F);
                    else if (a.A == 38) PowerShow.Bolt(p, q, a.B == 1);
                    else if (a.A == 39) IceRink.Lay(p, a.F, a.B);
                    else if (a.A == 40) { Sfx.Play(Sfx.Bong, p, 0.5f); for (int i = 0; i < 8; i++) Gore.Flake(p, Random.onUnitSphere * 1.5f, 0.5f); }
                    else if (a.A == 41) MagnetField.On(a.B, a.F);
                    else if (a.A == 42) Gizmo.Shatter(p, q);
                    else if (a.A == 43) Avalanche.Come(a.F, Mathf.Min(33f, 25f + a.B * 2.5f));
                    else if (a.A == 44) Thread_.Tie(a.B, p, q, a.F);
                    else if (a.A == 45) { var neck = BeastFx.Look(a.B); if (neck != null) neck.Stretch(p, a.F); Sfx.Play(Sfx.Swish, p); }
                    else if (a.A == 46) ClownBalloon.Throw(p, q, a.F, a.B);
                    else if (a.A == 47) Undertow.Show(p, Mathf.Clamp(a.F, 1f, 14f));
                    else if (a.A == 48) GhostTrain.Come(p, q, a.F);
                    else if (a.A == 49) Tendrils.Show(p, Mathf.Clamp(a.F, 0.5f, 5f), 3.2f);
                    else if (a.A == 50) BeastFx.Invite(p);
                    else if (a.A == 51) Doom.Mark(p, 1.7f, a.F);
                    else if (a.A == 52) PipeDoor.Take(a);
                    else if (a.A == 57) { if (a.B != g.MyId) Sonar.Noise(p, a.F, true); }
                    else if (a.A == 58) BusSign.Take(a);
                    else if (a.A == 66) PartyBalloon.Let(a.B, p, q, a.F);
                    else if (a.A == 67) PartyBalloon.Burst(a.B, p);
                    else if (a.A == 65) WildsView.Knock(a.B, p);
                    else if (a.A == 64) TongueFx.Show(p, q, a.F);
                    else if (a.A == 63) PirateView.Show(a, p, q);
                    else if (a.A == 62) BandView.Heard(a.B, a.F, p);
                    else if (a.A == 61) { Sfx.Play(Sfx.Gulp, p, 0.7f); if (a.F <= 0f) Sfx.Play(Sfx.Burp, p, 0.9f); }
                    else if (a.A == 60) Sfx.Play(Sfx.Knock, p, 0.3f);
                    else if (a.A == 59) { Sfx.Play(Sfx.Scream, p, 1f); Sfx.Play(Sfx.Roar, p, 0.8f); Shake(p, 14f); }
                    else if (a.A == 53) { Sonar.Noise(p, a.F > 1f ? 1.1f : 0.7f, false); Sfx.Play(Sfx.Step, p, a.F); if (a.F > 1f) { Sfx.Play(Sfx.Thud, p, 0.8f); Shake(p, 1.2f); } }
                    else if (a.A == 54) { var from = (a.S ?? "").Split(' '); if (from.Length == 2) PeekHand.Show(p, q, new Vector3(from[0] == "0" ? 0f : from[0][0] == '-' ? -1f : 1f, 0, from[1] == "0" ? 0f : from[1][0] == '-' ? -1f : 1f), Mathf.Clamp(a.F, 1f, 9f)); }
                    else if (a.A == 55)
                    {
                        g.Map.Lights.Flicker(Mathf.Clamp(a.F, 0.3f, 10f));
                        if (a.F < 1f) Sfx.Play(Sfx.Echo, g.Player.HeadPosition, 0.6f);
                        else { Sfx.Play(Sfx.Whisper, g.Player.HeadPosition - g.Player.Camera.transform.forward * 0.4f, 1f); Sfx.Play(Sfx.Sting, g.Player.HeadPosition, 0.7f); g.Player.Buzz(0.7f, 0.5f); }
                    }
                    else if (a.A == 56) { var tank = Car.Of(NetThing.Get(a.B)); if (tank != null) tank.Fired(p, q); }
                    else if (a.A == 26) Portal.Enter(Game.Instance.Player.Camera.transform, a.S);
                    else if (a.A == 14) Smack(p, q, a.F);
                    else if (a.A == 5) { Gore.Dust(p, Vector3.up, 20); Sfx.Play(Sfx.Squeak, p, 0.6f); }
                    break;
                case ActKind.Ripped:
                {
                    var thing = NetThing.Get(a.A);
                    if (LimbPart.Is((BodyPart)a.B)) { if (thing != null && thing.Look != null) Tear(thing, LimbPart.LimbOf((BodyPart)a.B)); break; }
                    var av = g.AvatarOf(a.A);
                    var part = (BodyPart)Mathf.Clamp(a.B, 0, FingerPart.End - 1);
                    bool body = thing != null && thing.Kind == NetThing.Corpse;
                    if (body && !FingerPart.Is(part)) thing.Missing |= (byte)(1 << (int)part);
                    if (av != null) av.LosePart(part, body ? 99999f : MonkeyAvatar.GrowsBack);
                    if (a.A == g.MyId) g.Player.Buzz(1f, 0.3f);
                    break;
                }
                case ActKind.Say: if (a.B >= 0 && a.B <= (int)Line.Scream) Speech.Show(a.A, (Line)a.B, (int)a.F); break;
                case ActKind.HudAll: g.ShowHud(a.S, a.F); break;
                case ActKind.Attach:
                {
                    var t = NetThing.Get(a.A);
                    var look = t != null ? t.Look : g.AvatarOf(a.A) != null ? g.AvatarOf(a.A).Monster : null;
                    if (look != null) look.ThrowVine(p, a.F);
                    Sfx.Play(Sfx.Squeak, p);
                    break;
                }
                case ActKind.Kill:
                {
                    var av = g.AvatarOf(a.A);
                    Vector3 at = av != null ? av.Body.position + Vector3.down * 0.25f : p;
                    Gore.Burst(at, Vector3.up, 8);
                    Speech.Hush(a.A);
                    break;
                }
                case ActKind.LaserShow:
                    Sfx.Play(Sfx.Laser, p, 0.5f);
                    Tracer.Show(p, q, 0.055f, "Laser");
                    Tracer.Show(p, q, 0.02f, "Light");
                    Flash.Show(q, 0.16f);
                    Gore.Dust(q, (p - q).normalized, 2);
                    break;
                case ActKind.LightsOut:
                    if (g.Map != null && (g.Player.HeadPosition - p).magnitude < a.F) { g.Map.Lights.Flicker(0.5f); g.Map.Lights.Dim(Mathf.Clamp(a.A, 1, 12)); Sfx.Play(Sfx.Bang, g.Player.HeadPosition, 0.5f); }
                    break;
                case ActKind.Copy:
                {
                    var from = g.AvatarOf(a.B);
                    var t = NetThing.Get(a.A);
                    var on = t != null && t.Look != null ? t.Look.Monkey : g.AvatarOf(a.A);
                    if (from != null && on != null && from != on) on.Copy(from);
                    break;
                }
                case ActKind.Scare:
                    if (a.A == 1)
                    {
                        var t = NetThing.Get(a.B);
                        var look = t != null && t.Look != null ? t.Look : g.AvatarOf(a.B) != null ? g.AvatarOf(a.B).Monster : null;
                        if (look != null) look.Stun(a.F);
                        Sfx.Play(Sfx.Laser, look != null ? look.transform.position : p, 0.8f);
                    }
                    else if (a.B == g.MyId) g.Dread.Jump(Monsters.Clamp((int)a.F));
                    break;
                case ActKind.MimicSpeak: Voice.Mimic(a.A, p); break;
            }
        }

        /// <summary>A limb comes off a monster: what's in there sprays out of the hole.</summary>
        static void Tear(NetThing t, Limb l)
        {
            Vector3 at, way;
            Quaternion turn;
            t.Look.Where(l, out at, out way, out turn);
            var inside = Anatomy.Of(t.Beast);
            t.TornAt = Time.time;
            t.Look.SetLost(t.Look.Lost | Limbs.Bit(l), true);
            if (inside == Inside.Crystal || inside == Inside.Stone)
            {
                Gore.Spray(at, way, 30, inside);
                Lump.Throw(at, way * 1.5f, 4, inside, Anatomy.Skin(t.Beast), 0.8f);
                Sfx.Play(Sfx.RockBreak, at);
                Shake(at, 5f);
                return;
            }
            bool big = l == Limb.Head || l == Limb.Body;
            if (t.Beast != MonsterKind.Mimic) // a Mimic bleeds like the monkey it looks like
            {
                Gore.Spray(at, way, big ? 90 : 55, inside);
                Lump.Throw(at, way * 1.8f, l == Limb.Body ? 5 : big ? 3 : 2, inside, null, l == Limb.Body ? 1.3f : 0.9f);
                Sfx.Play(Sfx.Splat, at);
            }
            Sfx.Play(Sfx.Rip, at);
            Taffy.Pull(t.transform, at, big ? 0.15f : 0.085f, inside);
            Shake(at, 4f);
        }

        /// <summary>One in the head. A big gun takes the whole thing off.</summary>
        static void Headshot(int id, Vector3 at, Vector3 way, bool big)
        {
            if (way.sqrMagnitude < 0.01f) way = Vector3.up;
            Gore.Burst(at, way, big ? 120 : 60);
            Gore.Burst(at, Vector3.up, big ? 70 : 20);
            Sfx.Play(Sfx.Splat, at);
            if (!big) return;
            var av = Game.Instance.AvatarOf(id);
            if (av != null && !av.HideHead) av.LosePart(BodyPart.Head);
            Lump.Throw(at, way.normalized * 3.5f, 6, Save.Gore ? Inside.Flesh : Inside.Stuffing, null, 0.7f);
            Shake(at, 5f);
        }

        /// <summary>Somebody meets a wall.</summary>
        static void Smack(Vector3 at, Vector3 normal, float speed)
        {
            float k = Mathf.Clamp01((speed - 3f) / 11f);
            Sfx.Play(Sfx.Slam, at, 0.4f + k * 0.6f);
            if (k < 0.1f) return;
            Sfx.Play(Sfx.Splat, at);
            Gore.Burst(at + normal * 0.05f, normal, Mathf.RoundToInt(30 + 110 * k));
            Gore.Splat(at, normal, 0.5f + 1.1f * k);
            for (int i = 0; i < 2 + k * 6; i++)
            {
                RaycastHit hit;
                Vector3 off = Vector3.ProjectOnPlane(Random.insideUnitSphere, normal) * (0.5f + k);
                if (Physics.Raycast(at + normal * 0.25f + off, -normal, out hit, 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Gore.Splat(hit.point, hit.normal, Random.Range(0.12f, 0.45f));
            }
            Lump.Throw(at + normal * 0.1f, normal * 2f, Mathf.RoundToInt(2 + 5 * k), Save.Gore ? Inside.Flesh : Inside.Stuffing, null, 0.8f);
            Shake(at, 4f + 6f * k);
        }

        static void Bleed(NetThing t, Vector3 at, Vector3 dir)
        {
            var inside = t != null && t.Kind == NetThing.Monster ? Anatomy.Of(t.Beast) : Save.Gore ? Inside.Flesh : Inside.Stuffing;
            Gore.Spray(at, dir, 16, inside);
            if (t != null) t.Winces(-dir); // (the blood comes out towards whoever did it)
        }

        public static void Quake(Vector3 at, float reach) => Shake(at, reach * 5f);

        internal static void Shake(Vector3 at, float reach)
        {
            var r = Game.Instance.Player;
            float d = Vector3.Distance(r.HeadPosition, at);
            if (d < reach) r.Buzz(1f - d / reach, 0.2f);
        }

        static void Shot(WeaponId w, Vector3 from, Vector3 to)
        {
            w = Weapons.Plain(w);
            switch (w)
            {
                case WeaponId.None: Sfx.Play(Sfx.Pew, from, 0.6f); MuzzleFire.Show(from, to - from, 0.15f, false); return;
                case WeaponId.Silenced:
                    // Hardly anything to see, and not much to hear.
                    Sfx.Play(Sfx.Pew, from, 0.28f);
                    Sfx.Play(Sfx.Click, from, 0.35f);
                    MuzzleFire.Show(from, to - from, 0.07f, false);
                    Casing.Eject(from, to - from, false);
                    Gore.Dust(to, (from - to).normalized, 3);
                    return;
                case WeaponId.Taser: Sfx.Play(Sfx.Laser, from, 0.8f); TaserWires.Show(from, to); return;
                case WeaponId.Launcher: Sfx.Play(Sfx.Launch, from); Rocket.Launch(from, to); return;
                case WeaponId.GoldCannon: Sfx.Play(Sfx.Launch, from); Sfx.Play(Sfx.Coin, from, 0.6f); Rocket.Gold(from, to); MuzzleFire.Show(from, to - from, 0.4f, true); return;
                case WeaponId.Firework: Sfx.Play(Sfx.Whoosh2, from, 0.9f); Rocket.Party(from, to); return;
                case WeaponId.Flamer: Gadgets.Fire(from, to - from); return;
                case WeaponId.FreezeGun: Sfx.Play(Sfx.Ice, from, 0.5f); Gadgets.Frost(from, to); return;
                case WeaponId.Railgun: Beam.Show(from, to); return;
                case WeaponId.Harpoon: Sfx.Play(Sfx.Twang, from); HarpoonLine.Show(from, to); return;
                case WeaponId.Chainsaw: Gadgets.Sparks(to, (from - to).normalized); return;
                case WeaponId.Flashlight: case WeaponId.Vape: case WeaponId.Beer: case WeaponId.PyroBlue: case WeaponId.PyroGreen: case WeaponId.PyroRed: case WeaponId.PyroYellow: case WeaponId.FlagBlue: case WeaponId.FlagGreen: return;
                case WeaponId.BananaGun:
                    Sfx.Play(Sfx.Pew, from, 0.8f);
                    Rocket.Banana(from, to);
                    return;
                case WeaponId.DoubleBarrel:
                case WeaponId.Shotgun:
                    Sfx.Play(Sfx.Buckshot, from);
                    float len = Vector3.Distance(from, to);
                    for (int i = 0; i < 5; i++) Gore.Dust(to + Random.insideUnitSphere * len * 0.08f, (from - to).normalized, 2);
                    break;
                case WeaponId.Sniper:
                case WeaponId.LeverGun: case WeaponId.HandCannon: Sfx.Play(Sfx.BigShot, from, 0.9f); break;
                case WeaponId.BoltRifle: Sfx.Play(Sfx.BigShot, from); break;
                case WeaponId.Crossbow: Sfx.Play(Sfx.Twang, from); Bolt.Fly(from, to); return;
                default: Sfx.Play(w == WeaponId.Minigun ? Sfx.Rattle : w == WeaponId.Revolver ? Sfx.Revolver : Sfx.Shot, from, w == WeaponId.Minigun ? 0.55f : 1f); break;
            }
            // A bang you feel: something low under it, and a flame out of the barrel.
            bool big = w == WeaponId.Sniper || w == WeaponId.BoltRifle || w == WeaponId.Shotgun || w == WeaponId.DoubleBarrel || w == WeaponId.Revolver, fast = w == WeaponId.Minigun || w == WeaponId.Smg || w == WeaponId.Rifle;
            if (!fast) Sfx.Play(Sfx.Thud, from, big ? 0.8f : 0.5f);
            MuzzleFire.Show(from, to - from, big ? 0.34f : fast ? 0.19f : 0.23f, !fast || Random.value < 0.3f);
            if (w != WeaponId.Revolver) Casing.Eject(from, to - from, w == WeaponId.Shotgun || w == WeaponId.DoubleBarrel);
            Gore.Dust(to, (from - to).normalized, 4);
        }
    }

    /// <summary>A taser: two thin wires, and lightning that keeps jumping along them for as long as it hurts.</summary>
    public class TaserWires : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t = 1.1f, _next;
        LineRenderer _bolt;

        public static void Show(Vector3 a, Vector3 b)
        {
            var go = new GameObject("Wires") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            var w = go.AddComponent<TaserWires>();
            w._a = a;
            w._b = b;
            Vector3 side = Vector3.Cross(b - a, Vector3.up).normalized * 0.012f;
            foreach (int s in new[] { -1, 1 })
            {
                var l = Line(go.transform, "Metal", 0.004f, 8);
                for (int i = 0; i < 8; i++) { float k = i / 7f; l.SetPosition(i, Vector3.Lerp(a, b, k) + side * s * (1f + k * 2f) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.08f); }
            }
            w._bolt = Line(go.transform, "NeonBlue", 0.014f, 14);
            Flash.Show(b, 0.12f);
        }

        static LineRenderer Line(Transform on, string mat, float width, int n)
        {
            var go = new GameObject("Line") { layer = Layers.Actor };
            go.transform.SetParent(on, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Palette.Mat(mat);
            l.widthMultiplier = width;
            l.positionCount = n;
            l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }

        void Update()
        {
            _t -= Time.deltaTime;
            if (_t <= 0f) { Destroy(gameObject); return; }
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = 0.045f;
            for (int i = 0; i < 14; i++) { float k = i / 13f; _bolt.SetPosition(i, Vector3.Lerp(_a, _b, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.08f + (i == 0 || i == 13 ? Vector3.zero : Random.insideUnitSphere * 0.05f)); }
            _bolt.enabled = Random.value < 0.75f;
        }
    }

    /// <summary>A ring racing out over the floor.</summary>
    public class Shock : MonoBehaviour
    {
        float _t, _reach;
        public static void Show(Vector3 at, float reach)
        {
            var go = Make.Shape(PrimitiveType.Cylinder, GameMap.Loose, "Shock", Vector3.zero, new Vector3(0.1f, 0.03f, 0.1f), "Zone");
            go.transform.position = at + Vector3.up * 0.06f;
            go.layer = Layers.Actor;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Shock>()._reach = reach;
            for (int i = 0; i < 14; i++) { Vector3 d = Quaternion.Euler(0, i * 360f / 14f, 0) * Vector3.forward; Gore.Dust(at + d * reach * 0.35f + Vector3.up * 0.1f, d + Vector3.up * 0.3f, 3); }
        }
        void Update()
        {
            _t += Time.deltaTime / 0.35f;
            if (_t >= 1f) { Destroy(gameObject); return; }
            float r = Mathf.Sqrt(_t) * _reach * 2f;
            transform.localScale = new Vector3(r, 0.09f * (1f - _t), r);
        }
    }

    /// <summary>What the Sporeback shakes out of its back.</summary>
    public class Spores : MonoBehaviour
    {
        float _left = 3f, _next, _reach;
        public static void Show(Vector3 at, float reach)
        {
            var go = new GameObject("Spores");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at;
            go.AddComponent<Spores>()._reach = reach;
            Sfx.Play(Sfx.Hiss, at, 0.6f);
            for (int i = 0; i < 60; i++) Gore.Spore(at + Random.insideUnitSphere * 0.5f, Random.onUnitSphere * reach * Random.Range(0.4f, 1.1f), 3.2f);
        }
        void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f) { Destroy(gameObject); return; }
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = 0.05f;
            Gore.Spore(transform.position + Random.insideUnitSphere * _reach * 0.8f, Random.insideUnitSphere * 0.3f + Vector3.up * 0.1f, 1.5f);
        }
    }

    /// <summary>A row of ice runs along the ground and ends in a big one.</summary>
    public class IceSpikes : MonoBehaviour
    {
        float _t;
        readonly List<KeyValuePair<Transform, float>> _rows = new List<KeyValuePair<Transform, float>>();
        public static void Show(Vector3 from, Vector3 to)
        {
            var go = new GameObject("IceSpikes");
            go.transform.SetParent(GameMap.Loose, false);
            var it = go.AddComponent<IceSpikes>();
            float far = Vector3.Distance(from, to);
            int n = Mathf.Clamp(Mathf.RoundToInt(far / 1.1f), 1, 14);
            for (int i = 1; i <= n; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, i / (float)n);
                RaycastHit hit;
                if (i < n) { if (!Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue; at = hit.point; }
                var ice = Make.Model("IceCluster", go.transform);
                if (ice == null) continue;
                ice.transform.position = at;
                ice.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                ice.transform.localScale = Vector3.zero;
                ice.name = i == n ? "Big" : "Small";
                it._rows.Add(new KeyValuePair<Transform, float>(ice.transform, 0.25f + far * i / n / 18f));
            }
            Layers.SetRecursive(go, Layers.Actor);
            Sfx.Play(Sfx.Ice, from);
        }
        void Update()
        {
            float was = _t;
            _t += Time.deltaTime;
            bool any = false;
            foreach (var r in _rows)
            {
                float k = _t - r.Value;
                if (k < 0f) { any = true; continue; }
                if (was < r.Value) { Gore.Dust(r.Key.position, Vector3.up, 5); if (r.Key.name == "Big") { Sfx.Play(Sfx.Ice, r.Key.position); Fx.Shake(r.Key.position, 3f); } }
                float size = k < 0.12f ? k / 0.12f : k > 1.6f ? Mathf.Clamp01(1f - (k - 1.6f) / 0.5f) : 1f;
                r.Key.localScale = Vector3.one * size * (r.Key.name == "Big" ? 1.15f : 0.5f);
                any |= k < 2.1f;
            }
            if (!any) Destroy(gameObject);
        }
    }

    /// <summary>Fire out of a mouth, for as long as the breath lasts. It follows whoever breathes it.</summary>
    public class FireBreath : MonoBehaviour
    {
        float _left;
        int _who;
        Vector3 _way;
        public static void Show(int who, Vector3 at, Vector3 way, float seconds)
        {
            var go = new GameObject("FireBreath");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at;
            var f = go.AddComponent<FireBreath>();
            f._left = seconds;
            f._who = who;
            f._way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            Sfx.Play(Sfx.Hiss, at);
        }
        void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f) { Destroy(gameObject); return; }
            var t = NetThing.Get(_who);
            if (t != null) transform.position = t.transform.position + Vector3.up * 1.75f + _way * 0.45f;
            for (int i = 0; i < 4; i++) Gore.Flame(transform.position, (_way + Random.insideUnitSphere * 0.24f) * Random.Range(5f, 9f), Random.Range(0.35f, 0.7f), Random.Range(0.12f, 0.3f));
        }
    }

    /// <summary>The Ore Golem's rock on its way over. The host decides who it hits.</summary>
    public class Boulder : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time;
        public static void Throw(Vector3 a, Vector3 b, float time)
        {
            var go = new GameObject("Boulder");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = a;
            var rock = Make.Model("Boulder", go.transform);
            if (rock != null)
            {
                var size = Make.RenderBounds(rock.transform);
                rock.transform.localScale *= 0.85f / Mathf.Max(0.1f, Mathf.Max(size.size.x, Mathf.Max(size.size.y, size.size.z)));
                rock.transform.position += go.transform.position - Make.RenderBounds(rock.transform).center;
            }
            Layers.SetRecursive(go, Layers.Actor);
            var r = go.AddComponent<Boulder>();
            r._a = a; r._b = b; r._time = time;
        }
        void Update()
        {
            _t += Time.deltaTime / _time;
            if (_t >= 1f) { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(_a, _b, _t) + Vector3.up * Mathf.Sin(_t * Mathf.PI) * Mathf.Min(2f, _time * 1.4f);
            transform.Rotate(420f * Time.deltaTime, 130f * Time.deltaTime, 0, Space.Self);
        }
    }

    /// <summary>Gnash's perk: where everybody is, right through the walls. Only the one who screamed sees it.</summary>
    public class EchoMark : MonoBehaviour
    {
        int _id;
        float _left;
        TextMesh _t;
        public static void Show(float seconds)
        {
            var g = Game.Instance;
            foreach (var a in g.Round.Actors)
            {
                if (a.Id == g.MyId || (a.Flags & ActorFlags.Dead) != 0) continue;
                var go = new GameObject("Echo");
                go.transform.SetParent(GameMap.Loose, false);
                var e = go.AddComponent<EchoMark>();
                e._id = a.Id;
                e._left = seconds;
                e._t = Make.Text(go.transform, "( o )", Vector3.zero, 0.3f, new Color(1f, 0.35f, 0.3f));
                Make.AlwaysOnTop(e._t);
                go.AddComponent<FaceCamera>();
                e.LateUpdate();
            }
        }
        static Material _blue;
        /// <summary>Light you see right through the walls.</summary>
        public static Material Blue { get { if (_blue == null) _blue = new Material(Resources.Load<Shader>("Shaders/Ping")) { name = "Ping", renderQueue = 3900 }; return _blue; } }
        /// <summary>Blackout: every half a minute everybody can see where the others are, right through the walls.</summary>
        public static void Ping(string ids, float seconds)
        {
            var g = Game.Instance;
            Sfx.Play(Sfx.Echo, g.Player.HeadPosition, 0.8f);
            foreach (var one in (ids ?? "").Split(','))
            {
                int id;
                if (!int.TryParse(one, out id) || id == g.MyId || g.AvatarOf(id) == null) continue;
                var go = new GameObject("Ping");
                go.transform.SetParent(GameMap.Loose, false);
                var e = go.AddComponent<EchoMark>();
                e._id = id;
                e._left = seconds;
                e._body = Shape(go.transform);
                e.LateUpdate();
            }
        }

        Transform _body;

        /// <summary>A monkey made of blue light.</summary>
        static Transform Shape(Transform on)
        {
            var body = new GameObject("Shape").transform;
            body.SetParent(on, false);
            var m = Make.Model("ProboscisMonkey", body);
            foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith("Fur") && r.name != "Nose") { Destroy(r.gameObject); continue; }
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Blue;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (float x in new[] { -0.24f, 0.24f }) Make.Shape(PrimitiveType.Capsule, body, "Arm", new Vector3(x, -0.38f, 0.04f), new Vector3(0.1f, 0.24f, 0.1f), "White").GetComponent<Renderer>().sharedMaterial = Blue;
            Layers.SetRecursive(body.gameObject, Layers.Actor);
            return body;
        }

        void LateUpdate()
        {
            _left -= Time.deltaTime;
            var av = Game.Instance.AvatarOf(_id);
            if (_left <= 0f || av == null) { Destroy(gameObject); return; }
            float d = (av.Body.position - Game.Instance.Player.HeadPosition).magnitude;
            if (_body != null)
            {
                transform.SetPositionAndRotation(av.Body.position, av.Body.rotation);
                transform.localScale = Vector3.one * Mathf.Max(1f, d * 0.045f) * Mathf.Clamp01(_left * 4f); // far away is still easy to spot
                return;
            }
            transform.position = av.Body.position + Vector3.down * 0.2f;
            transform.localScale = Vector3.one * Mathf.Max(0.7f, d * 0.12f) * (1f + 0.15f * Mathf.Sin(_left * 14f));
        }
    }

    /// <summary>The flame at the end of a barrel: a spiky tongue and a star around it, gone before you know it, and a bit of smoke.</summary>
    public class MuzzleFire : MonoBehaviour
    {
        static Mesh _flame, _star;
        static readonly Stack<MuzzleFire> Spare = new Stack<MuzzleFire>();
        float _t, _size;

        static Mesh Spikes(int n, float inner, float outer, float forward)
        {
            // A star that's pulled forward in the middle.
            var v = new List<Vector3> { new Vector3(0, 0, forward), new Vector3(0, 0, -forward * 0.08f) };
            var t = new List<int>();
            for (int i = 0; i < n * 2; i++)
            {
                float a = i * Mathf.PI / n, r = i % 2 == 0 ? outer * (i % 4 == 0 ? 1f : 0.62f) : inner;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, i % 2 == 0 ? forward * 0.3f : 0f));
            }
            for (int i = 0; i < n * 2; i++)
            {
                int a = 2 + i, b = 2 + (i + 1) % (n * 2);
                t.AddRange(new[] { 0, a, b, 1, b, a, 0, b, a, 1, a, b });
            }
            var m = new Mesh { name = "MuzzleFire" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static GameObject Part(Transform on, Mesh mesh, string mat, float size)
        {
            var go = new GameObject("Fire") { layer = Layers.Actor };
            go.transform.SetParent(on, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static void Show(Vector3 at, Vector3 way, float size, bool smoke)
        {
            var p = Game.Instance.Player;
            float d = p != null ? (p.HeadPosition - at).magnitude : 0f;
            if (d > 90f) return;
            if (_flame == null) { _flame = Spikes(5, 0.07f, 0.2f, 1f); _star = Spikes(7, 0.13f, 0.52f, 0.22f); }
            MuzzleFire f = null;
            while (Spare.Count > 0 && f == null) f = Spare.Pop();
            if (f == null)
            {
                f = new GameObject("MuzzleFire") { layer = Layers.Actor }.AddComponent<MuzzleFire>();
                DontDestroyOnLoad(f.gameObject);
                Part(f.transform, _star, "MuzzleRed", 1f);
                Part(f.transform, _flame, "MuzzleRed", 1f);
                Part(f.transform, _star, "MuzzleHot", 0.55f);
                Part(f.transform, _flame, "MuzzleHot", 0.72f);
            }
            f.gameObject.SetActive(true);
            f._t = 0f;
            f._size = size * Random.Range(0.85f, 1.2f) * (1f + d * 0.02f);
            f.transform.SetPositionAndRotation(at, (way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way) : Quaternion.identity) * Quaternion.Euler(0, 0, Random.Range(0, 360f)));
            f.transform.localScale = Vector3.one * f._size;
            if (smoke && d < 20f) Gore.Dust(at + way.normalized * 0.06f, way.normalized + Vector3.up * 0.4f, 2);
        }

        void Update()
        {
            // At least two pictures long, or half of them would never be seen.
            _t += Mathf.Min(Time.deltaTime, 0.034f);
            if (_t > 0.065f) { gameObject.SetActive(false); Spare.Push(this); return; }
            float k = _t / 0.065f;
            transform.localScale = new Vector3(1f + k * 0.4f, 1f + k * 0.4f, 1f - k * 0.45f) * _size;
        }
    }

    /// <summary>The empty shell that hops out of a gun.</summary>
    public class Casing : MonoBehaviour
    {
        static int _many;
        Vector3 _v, _spin;
        float _t, _floor;

        public static void Eject(Vector3 muzzle, Vector3 way, bool shell)
        {
            var p = Game.Instance.Player;
            if (p == null || _many > 14 || (p.HeadPosition - muzzle).sqrMagnitude > 36f) return;
            way = way.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, way).normalized, at = muzzle - way * 0.3f + side * 0.03f;
            var go = Make.Shape(PrimitiveType.Cylinder, GameMap.Loose, "Casing", Vector3.zero, shell ? new Vector3(0.016f, 0.02f, 0.016f) : new Vector3(0.008f, 0.011f, 0.008f), shell ? "Red" : "Gold");
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(90f, 0, 0));
            go.layer = Layers.Small;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var c = go.AddComponent<Casing>();
            c._v = side * Random.Range(1.1f, 1.8f) + Vector3.up * Random.Range(1.2f, 2f) - way * 0.3f;
            c._spin = Random.insideUnitSphere * 900f;
            RaycastHit hit;
            c._floor = Physics.Raycast(at + side * 0.4f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y + 0.008f : at.y - 9f;
        }

        void OnEnable() => _many++;
        void OnDisable() => _many--;

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_t > 2.5f) { Destroy(gameObject); return; }
            if (_v.sqrMagnitude < 0.01f) return;
            _v += Physics.gravity * dt;
            Vector3 p = transform.position + _v * dt;
            if (p.y < _floor)
            {
                p.y = _floor;
                if (_v.y < -1f) Sfx.Play(Sfx.Clink, p, 0.12f);
                _v = _v.y < -0.8f ? new Vector3(_v.x * 0.5f, -_v.y * 0.35f, _v.z * 0.5f) : Vector3.zero;
            }
            transform.position = p;
            transform.Rotate(_spin * dt, Space.Self);
        }
    }

    /// <summary>A crossbow's bolt: it flies fast and stays where it lands for a while.</summary>
    public class Bolt : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time;
        public static void Fly(Vector3 a, Vector3 b)
        {
            var go = new GameObject("Bolt");
            go.transform.SetParent(GameMap.Loose, false);
            Make.Shape(PrimitiveType.Cylinder, go.transform, "Shaft", new Vector3(0, 0, -0.14f), new Vector3(0.011f, 0.15f, 0.011f), "Wood").transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Make.Shape(PrimitiveType.Cylinder, go.transform, "Head", new Vector3(0, 0, 0.01f), new Vector3(0.018f, 0.02f, 0.018f), "Metal").transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Make.Shape(PrimitiveType.Cube, go.transform, "Fin", new Vector3(0, 0, -0.26f), new Vector3(0.05f, 0.003f, 0.05f), "Red");
            Layers.SetRecursive(go, Layers.Actor);
            Vector3 d = b - a;
            go.transform.rotation = d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d) : Quaternion.identity;
            go.transform.position = a;
            var f = go.AddComponent<Bolt>();
            f._a = a; f._b = b; f._time = Mathf.Max(0.02f, d.magnitude / 75f);
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (_t > _time + 5f) { Destroy(gameObject); return; }
            bool was = transform.position == _b;
            transform.position = Vector3.Lerp(_a, _b, _t / _time);
            if (!was && _t >= _time) Sfx.Play(Sfx.Knock, _b, 0.6f);
        }
    }

    /// <summary>A bullet's streak.</summary>
    public class Tracer : MonoBehaviour
    {
        float _t = 0.09f, _w;
        public static void Show(Vector3 a, Vector3 b, float width, string mat)
        {
            var go = Make.Shape(PrimitiveType.Cube, GameMap.Loose, "Tracer", Vector3.zero, Vector3.one, mat);
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.01f) d = Vector3.up * 0.1f;
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(d);
            go.transform.localScale = new Vector3(width, width, d.magnitude);
            go.layer = Layers.Actor;
            go.AddComponent<Tracer>()._w = width;
        }
        void Update()
        {
            _t -= Time.deltaTime;
            if (_t <= 0f) { Destroy(gameObject); return; }
            var s = transform.localScale;
            s.x = s.y = _w * _t / 0.09f;
            transform.localScale = s;
        }
    }

    /// <summary>Slow shots you can see coming (rockets and bananas). Only for show: the shooter's machine decides what they hit.</summary>
    public class Rocket : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time;
        bool _banana;
        public static void Launch(Vector3 a, Vector3 b) => Make(a, b, false, 38f);
        public static void Banana(Vector3 a, Vector3 b) => Make(a, b, true, 55f);
        public static void Gold(Vector3 a, Vector3 b) => Make(a, b, false, 38f, "Gold")._end = 1;
        public static void Party(Vector3 a, Vector3 b) => Make(a, b, false, 38f, "Red")._end = 2;
        int _end;
        static Rocket Make(Vector3 a, Vector3 b, bool banana, float speed, string paint = "Olive")
        {
            var go = new GameObject("Shot");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = a;
            if (banana) Boscis.Make.Model("Banana", go.transform);
            else { Boscis.Make.Shape(PrimitiveType.Sphere, go.transform, "Shell", Vector3.zero, new Vector3(0.12f, 0.12f, 0.24f), paint); Boscis.Make.Shape(PrimitiveType.Sphere, go.transform, "Fire", new Vector3(0, 0, -0.16f), Vector3.one * 0.12f, "NightGlow"); }
            Layers.SetRecursive(go, Layers.Actor);
            var r = go.AddComponent<Rocket>();
            r._a = a; r._b = b; r._banana = banana;
            r._time = Mathf.Max(0.03f, Vector3.Distance(a, b) / speed);
            if ((b - a).sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(b - a);
            return r;
        }
        void Update()
        {
            _t += Time.deltaTime / _time;
            transform.position = Vector3.Lerp(_a, _b, _t);
            if (_banana) transform.Rotate(900f * Time.deltaTime, 0, 0, Space.Self);
            if (_end == 2) Gore.Flame(transform.position, Random.insideUnitSphere * 0.6f, 0.3f, 0.1f);
            if (_t < 1f) return;
            if (_banana) Gore.Dust(_b, (_a - _b).normalized, 5);
            if (_end > 0) Sparkle.Show(_b + (_a - _b).normalized * 0.3f, _end == 1);
            Destroy(gameObject);
        }
    }
}
