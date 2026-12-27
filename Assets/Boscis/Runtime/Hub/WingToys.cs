using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>What you can play with in the west wing, and what swims there (the walls: World/HubWing.cs).</summary>
    public partial class HubMap
    {
        void WingToys(Toys toys)
        {
            foreach (var c in _cabs) Cabinet.Create(Dynamic, c.Key, CabSize, c.Value == 4 ? 3 : c.Value, c.Value == 3);
            WhackGnash.Create(Dynamic, Whack, 180f);
            ClawMachine.Create(Dynamic, Claw, 180f, ClawSize);
            toys.Hoop(CageRim, CageRim + new Vector3(0, 1.35f, 0.32f), 180f);
            toys.DrumKit(Kit, 90f);
            Guitarist.Create(Dynamic, Axe, 90f);
            Guitarist.Create(Dynamic, Low, 90f, true);
            Trumpeter.Create(Dynamic, Horn, 90f);
            toys.Synth(SynthAt, 90f);
            Trophies.Create(Dynamic, Cups, TinyLab, new Vector3(FarW + 1.4f, 0.43f, TunZ));
            foreach (var a in Arms) LabArm.Create(Dynamic, a);

            // Fish on both sides of the tunnel, and the big ones all the way round it.
            const float e = -X - 0.15f, w = West + 0.15f;
            System.Func<float, float, float, float, Bounds> tank = (x0, x1, z0, z1) => { var b = new Bounds(); b.SetMinMax(new Vector3(x0 + 0.5f, 0.7f, z0 + 0.5f), new Vector3(x1 - 0.5f, 4.1f, z1 - 0.5f)); return b; };
            Life.Fishes(tank(TunX + Half, e, SeaS, SeaN), "#FF7A1A", "#FFD23A", "#4FB3FF", "#FF5FA8", "#8CF06A");
            Life.Fishes(tank(w, TunX - Half, SeaS, TunZ - Half), "#FFD23A", "#C86BFF");
            Life.Fishes(tank(w, TunX - Half, TunZ + Half, SeaN), "#4FB3FF", "#FF7A1A");
            var sea = new Bounds();
            sea.SetMinMax(new Vector3(West, 0, SeaS), new Vector3(-X, WH, SeaN));
            var life = SeaLife.Create(Dynamic, sea);
            // The shark's model stands upright: its nose is up.
            life.Swim("Shark", 0.5f, 1.15f, 0f, Quaternion.Euler(90f, 0, 0), 0f, new Vector3(-19.3f, 1.9f, -3.6f), new Vector3(-17.8f, 2.4f, 0.2f), new Vector3(-19.5f, 3.4f, 4.2f), new Vector3(-23.4f, 3.9f, 4.4f), new Vector3(-28.5f, 3.95f, 4.2f), new Vector3(-32.6f, 3.2f, 3.9f), new Vector3(-35.4f, 3.75f, 1.4f), new Vector3(-35f, 3.7f, -1.6f), new Vector3(-32.4f, 2.6f, -3.8f), new Vector3(-28.6f, 3.9f, -4.1f), new Vector3(-23.6f, 3.4f, -4.2f));
            life.Swim("Turtle", 0.9f, 0.42f, 2f, Quaternion.identity, 26f, new Vector3(-22.6f, 1.5f, -2.6f), new Vector3(-19f, 1.2f, -1.6f), new Vector3(-17.4f, 2.0f, 1.4f), new Vector3(-20.6f, 2.8f, 2.4f), new Vector3(-23.6f, 2.2f, 1.2f));
            life.Swim("Turtle", 0.65f, 0.38f, 1f, Quaternion.identity, 30f, new Vector3(-30.6f, 1.4f, 3.4f), new Vector3(-33f, 1.9f, 2.9f), new Vector3(-35.2f, 1.5f, 4.2f), new Vector3(-32.8f, 1.2f, 4.9f));
            life.Drift(new Vector3(-24.4f, 2.6f, 4.6f), new Vector3(-23.8f, 3.1f, 3.2f), new Vector3(-17.2f, 3.2f, 4.8f), new Vector3(-30.2f, 2.7f, -4.4f), new Vector3(-35.6f, 2.9f, -3.2f));
        }
    }
}
