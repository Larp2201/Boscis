using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Two rooms that aren't on any plan of the lab: the supermarket at the back of the fridge, and the court under the toilet. The ways in: Hub/Eggs.cs.</summary>
    public partial class HubMap
    {
        const float NoY = 60f;
        /// <summary>Where you come out in the supermarket and in the court.</summary>
        public static readonly Pose InMarket = new Pose(new Vector3(60f, NoY, -5.6f), Quaternion.identity), InCourt = new Pose(new Vector3(90f, NoY, -3.4f), Quaternion.identity);
        /// <summary>The door back, in both.</summary>
        public static readonly Vector3 MarketDoor = new Vector3(60f, NoY, -7.35f), CourtDoor = new Vector3(90f, NoY, -7.35f), Judge = new Vector3(90f, NoY + 1.79f, 5.6f), JuryAt = new Vector3(84.6f, NoY, 1.4f), Freezer = new Vector3(65f, NoY, 0f);

        void Nowhere()
        {
            Shell(60f, 7.4f, 3.3f, "LabFloor", "LabWall", "Ceiling");
            for (int i = 0; i < 4; i++) Prop("CoolerWall", new Vector3(56.2f + i * 2.5f, NoY, 6.95f), 180f);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++) Prop("ShopShelf", new Vector3(55.4f + i * 3.2f, NoY, 0.8f + k * 2.1f), 90f);
            for (int i = 0; i < 4; i++) Prop("ChestFreezer", new Vector3(66.6f, NoY, -2.4f + i * 1.75f), -90f);
            foreach (float x in new[] { 55f, 57.4f }) { Prop("Checkout", new Vector3(x, NoY, -3.2f), 90f); Prop("Till", new Vector3(x, NoY + 0.88f, -2.45f), 90f); }
            for (int i = 0; i < 3; i++) Prop("Trolley", new Vector3(63.6f + i * 0.35f, NoY, -6.4f), 90f);
            Sign("FRIDGE MART", new Vector3(60f, NoY + 2.9f, 7.2f), 180f, 0.42f, new Color(0.35f, 0.75f, 1f));
            Sign("NOW COLDER", new Vector3(66.9f + 0.3f, NoY + 2.4f, 0.4f), -90f, 0.26f, new Color(0.7f, 0.92f, 1f));
            Sign("BACK TO THE LAB", MarketDoor + new Vector3(0, 2.45f, 0.12f), 0f, 0.17f, new Color(0.4f, 1f, 0.6f));
            foreach (float x in new[] { 56.5f, 60f, 63.5f }) foreach (float z in new[] { -4f, 3f }) Lamp(new Vector3(x, NoY + 2.5f, z), new Color(0.9f, 0.96f, 1f), 11f, 1.9f);

            Shell(90f, 7.4f, 4.4f, "RedCarpet", "Wallpaper", "DarkWood");
            Prop("JudgeBench", new Vector3(90f, NoY, 5.3f), 180f);
            Prop("JuryBox", JuryAt, 90f);
            for (int i = 0; i < 3; i++) for (int s = -1; s < 2; s += 2) Prop("Bench", new Vector3(90f + s * 2f, NoY, -2.1f - i * 1.3f), 0f);
            Sign("BANANA COURT", new Vector3(90f, NoY + 3.6f, 7.2f), 180f, 0.5f, new Color(1f, 0.82f, 0.3f));
            Sign("EXIT (THERE IS NO APPEAL)", CourtDoor + new Vector3(0, 2.45f, 0.12f), 0f, 0.15f, new Color(1f, 0.5f, 0.4f));
            foreach (float x in new[] { 86.4f, 93.6f }) foreach (float z in new[] { -4f, 2.6f }) Lamp(new Vector3(x, NoY + 2.9f, z), new Color(1f, 0.86f, 0.68f), 12f, 2.1f);
        }

        /// <summary>A closed room, 15 by 15, that no bot ever walks into.</summary>
        void Shell(float x, float r, float h, string floor, string wall, string roof)
        {
            NoNav(Box("NoFloor", new Vector3(x - r, NoY - 0.3f, -r), new Vector3(x + r, NoY, r), floor));
            NoNav(Box("NoRoof", new Vector3(x - r, NoY + h, -r), new Vector3(x + r, NoY + h + 0.3f, r), roof));
            NoNav(Box("NoN", new Vector3(x - r - 0.3f, NoY - 0.3f, r), new Vector3(x + r + 0.3f, NoY + h + 0.3f, r + 0.3f), wall));
            NoNav(Box("NoS", new Vector3(x - r - 0.3f, NoY - 0.3f, -r - 0.3f), new Vector3(x + r + 0.3f, NoY + h + 0.3f, -r), wall));
            NoNav(Box("NoE", new Vector3(x + r, NoY - 0.3f, -r), new Vector3(x + r + 0.3f, NoY + h + 0.3f, r), wall));
            NoNav(Box("NoW", new Vector3(x - r - 0.3f, NoY - 0.3f, -r), new Vector3(x - r, NoY + h + 0.3f, r), wall));
        }
    }
}
