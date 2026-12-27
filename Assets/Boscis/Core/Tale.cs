using System.Collections.Generic;

namespace Boscis.Core
{
    /// <summary>What you have to do for one step of a mission of the open world's story.</summary>
    public enum Beat : byte
    {
        Go,         // get to the place
        Drive,      // get there in something with wheels (Seconds: in time)
        Sail,       // get there in a boat
        Fly,        // get there in the air
        Take,       // pick up Many things that lie round the place
        Fight,      // knock out Many of them there
        Hold,       // stay there for Seconds while Many come at a time
        Lose,       // Many stars: shake the police off
        Plant,      // Many bombs, a moment each; then get away and it goes up
        Sneak,      // get there without one of Many guards seeing you
        Chase,      // somebody runs: catch them
        Choose,     // two places, two endings
    }

    /// <summary>Who's in the gang, and since which mission.</summary>
    public enum Pal : byte { Socket, Moth, Dial, Fuse, Wings }

    public sealed class Scene
    {
        public Beat Do; public string At, Say; public int Many; public float Seconds;
        /// <summary>Whose look the others have: 0 Rust's gang, 1 the dock rats, 2 smugglers, 3 the army, 4 the police.</summary>
        public int Foes;
        public Scene By(int foes) { Foes = foes; return this; }
    }

    public sealed class Chapter
    {
        public string Name, Say; public int Pay, Arc;
        public Scene[] Scenes;
        /// <summary>You start with nothing: the money is gone (mission 16) or you drop everything.</summary>
        public bool Broke;
        /// <summary>Something for your garage: a ride's name, or empty.</summary>
        public string Prize = "";
        /// <summary>A short film before or after: "caught", "dial", "camp", "gang", "alone".</summary>
        public string Film = "";
    }

    /// <summary>The story of the open world: 32 missions in three arcs, one after the other, two endings and one more after that.</summary>
    public static class Tale
    {
        public const int Last = 32, Gold = 33;
        public const byte NoEnd = 0, Gang = 1, Alone = 2;

        static Scene S(Beat b, string at, string say, int many = 1, float seconds = 0f) => new Scene { Do = b, At = at, Say = say, Many = many, Seconds = seconds };
        static Chapter C(int arc, string name, string say, int pay, params Scene[] scenes) => new Chapter { Arc = arc, Name = name, Say = say, Pay = pay, Scenes = scenes };

        public static readonly Chapter[] All =
        {
            // ---- the gang war
            With(C(1, "THE BIG ONE", "The biggest bank there is. Everybody's in.", 0,
                S(Beat.Go, "bank3", "Meet the gang at the bank"), S(Beat.Fight, "bank3", "The guards", 4).By(4), S(Beat.Take, "bank3in", "Grab the gold", 5), S(Beat.Hold, "bank3", "The alarm! Hold them off", 2, 30f).By(4)), "caught"),
            C(1, "NEW BOSS", "Prison, or work for the PBI. Agent Pith wants your old gang.", 200,
                S(Beat.Go, "hideout", "Socket sleeps behind the junkyard"), S(Beat.Chase, "carnival", "Moth thinks you're the police. Catch them!"), S(Beat.Take, "farm", "Something to sell: old scrap at the farm", 4), S(Beat.Go, "fence", "Meet the fence")),
            C(1, "GLOW", "Rust's gang has bananas that glow. Had.", 350,
                S(Beat.Sneak, "junkyard", "Get in without being seen", 3), S(Beat.Take, "junkyardin", "The blue bananas", 4), S(Beat.Go, "fence", "To the fence, quick", 1, 150f)),
            C(1, "OUT ON BAIL", "Dial opens safes. Right now somebody's locked Dial in.", 400,
                S(Beat.Drive, "gunshop", "The van goes past the gun shop. Bring something with wheels"), S(Beat.Fight, "gunshop", "Get Dial out", 4).By(4), S(Beat.Lose, "", "Lose the police", 2)),
            C(1, "LAST NIGHT OF THE FAIR", "Fuse does the fireworks at the carnival.", 400,
                S(Beat.Go, "carnival", "Find Fuse"), S(Beat.Hold, "bigtop", "Rust's gang is here too. Keep Fuse alive", 2, 40f), S(Beat.Plant, "bigtop", "Fuse has an idea", 2)),
            C(1, "WHOSE STREET", "Take the docks back.", 500,
                S(Beat.Fight, "dealer", "First corner", 3).By(1), S(Beat.Fight, "docks", "Second corner", 4).By(1), S(Beat.Hold, "docksin", "And now keep it", 2, 35f).By(1)),
            C(1, "SHOPPING TRIP", "Everything on the wall, please.", 500,
                S(Beat.Go, "gunshop", "The gun shop"), S(Beat.Take, "gunshop", "Take it all", 6), S(Beat.Lose, "", "That was loud. Lose them", 3)),
            Win(C(1, "THE JUNKYARD", "Wings is in Rust's shed. So is a golden e-bike.", 800,
                S(Beat.Drive, "junkyard", "Bring something with wheels"), S(Beat.Fight, "junkyardin", "Everybody out", 6), S(Beat.Take, "junkyardin", "The load of blue bananas", 5), S(Beat.Drive, "lighthouse", "Away from here!", 1, 120f)), "Ebike"),

            // ---- the south
            C(2, "MOVING DAY", "South, with everything you own.", 500,
                S(Beat.Drive, "motel", "Drive to the closed-down motel", 1, 200f), S(Beat.Fight, "motel", "They followed you", 4)),
            C(2, "NIGHT TIDE", "The coastguard looks the other way. Sometimes.", 700,
                S(Beat.Go, "harbour", "Down to the harbour"), S(Beat.Take, "harbour", "Load the boxes", 4), S(Beat.Sail, "docks", "Take a boat round to the docks")),
            C(2, "HOW TO BLOW THINGS UP", "Fuse: plant it, get away, enjoy.", 600,
                S(Beat.Go, "motel", "Fuse waits at the motel"), S(Beat.Plant, "oldcrane", "The old crane. Nobody needs it", 3)),
            C(2, "ARMOURED", "A truck full of money, and it won't stop for you.", 900,
                S(Beat.Drive, "southroad", "Get in its way"), S(Beat.Fight, "southroad", "The guards", 5).By(4), S(Beat.Take, "southroad", "The money", 5), S(Beat.Lose, "", "Lose the police", 3)),
            Win(C(2, "GOLD PAINT", "A rich monkey has a gold car. For now.", 900,
                S(Beat.Sneak, "dealer", "Everybody's at the party. Don't be seen", 4).By(1), S(Beat.Drive, "motel", "Drive it home without a scratch", 1, 170f)), "Supercar"),
            C(2, "SOMEBODY'S TALKING", "The gang knows there's a mole. Agent Pith wants to meet.", 300,
                S(Beat.Sneak, "cliffs", "To the cliffs. Nobody may see you", 4), S(Beat.Go, "motel", "Back before they miss you", 1, 110f)),
            C(2, "HARBOUR BANK", "The biggest job so far.", 2500,
                S(Beat.Go, "bank", "The bank"), S(Beat.Fight, "bank", "The guards", 5).By(4), S(Beat.Plant, "bankin", "The vault", 1), S(Beat.Take, "bankin", "Fill the bags", 6), S(Beat.Lose, "", "Everybody's after you", 4)),
            Lost(C(2, "THE MOTEL", "Tonight you're rich.", 0,
                S(Beat.Go, "motel", "Home. Something's wrong"), S(Beat.Hold, "motel", "Rust! Hold as long as you can", 4, 60f), S(Beat.Go, "harbour", "Dial's dead. Run for the boat!", 1, 90f)), "dial"),

            // ---- the second island: from nothing
            C(3, "A HUNDRED AND A HANDGUN", "You're washed up on a beach.", 100,
                S(Beat.Go, "washup", "The beach"), S(Beat.Go, "woodhouse", "There's a house in the woods"), S(Beat.Take, "camp", "Wood for a fire", 5)),
            C(3, "FOUR WALLS", "It's a hole. It's your hole.", 200,
                S(Beat.Take, "camp", "Planks", 6), S(Beat.Go, "lastshop", "A generator from the last shop"), S(Beat.Go, "camp", "Bring it home")),
            C(3, "DINNER", "Five mouths. Four, now.", 250,
                S(Beat.Take, "fishing", "Whatever the sea left", 6), S(Beat.Go, "cafe", "Sell the rest at the cafe")),
            C(3, "SMALL CHANGE", "One handgun between four.", 400,
                S(Beat.Go, "lastshop", "This is a robbery. Sorry"), S(Beat.Take, "lastshop", "The till", 3), S(Beat.Lose, "", "Run", 1)),
            Win(C(3, "SCRAP ON WHEELS", "Socket builds one car out of three.", 450,
                S(Beat.Take, "smugglers", "An engine, more or less", 3), S(Beat.Take, "airport2", "Wheels", 4), S(Beat.Go, "camp", "To Socket")), "Buggy"),
            C(3, "SPECIAL DELIVERY", "No lights, no questions.", 600,
                S(Beat.Go, "smugglers", "The smugglers have a parcel"), S(Beat.Drive, "facility", "Through the woods", 1, 90f), S(Beat.Drive, "airport2", "And out the other side", 1, 130f)),
            C(3, "THEY FOUND US", "Rust's scouts are in the woods.", 700,
                S(Beat.Hold, "camp", "Defend the camp", 3, 50f), S(Beat.Chase, "smugglers", "One got away. Nobody goes home to tell!")),
            C(3, "KEYS", "One good job, then an apartment.", 900,
                S(Beat.Go, "guns2", "Something with a bit more bang"), S(Beat.Fight, "airport2", "A courier with friends", 5).By(2), S(Beat.Take, "airport2", "The case", 1), S(Beat.Go, "flat", "Your own front door")),
            C(3, "NICE VIEW", "The first big bank, the quiet way.", 1500,
                S(Beat.Go, "flat", "The plan's on the table"), S(Beat.Fly, "boat3", "Over to the rich"), S(Beat.Sneak, "bank3", "Past the guards", 4).By(4), S(Beat.Take, "bank3in", "Quietly", 5)),
            C(3, "LOUD", "The second bank. Through the wall.", 2000,
                S(Beat.Plant, "bank", "Knock knock", 3), S(Beat.Take, "bankin", "Everything", 6), S(Beat.Lose, "", "They heard that", 4)),
            C(3, "TWO AT ONCE", "Two banks, one clock.", 2500,
                S(Beat.Take, "bank3in", "First one", 4), S(Beat.Drive, "runway3", "To the runway!", 1, 60f), S(Beat.Fly, "bank", "Across the sea", 1, 150f), S(Beat.Take, "bankin", "Second one", 4), S(Beat.Lose, "", "Lose them", 4)),
            C(3, "EYES IN THE SKY", "Look at the army first. From far away.", 600,
                S(Beat.Go, "lookout", "The hill above the base"), S(Beat.Sneak, "facility", "Closer", 4).By(3), S(Beat.Go, "camp", "Tell the others")),
            C(3, "DRESS CODE", "Two uniforms, nearly your size.", 800,
                S(Beat.Sneak, "base", "The laundry's by the gate", 4).By(3), S(Beat.Take, "base", "Uniforms", 4), S(Beat.Go, "flat", "Try them on")),
            Win(C(3, "FORT COCONUT", "From the gate down to the bottom.", 3000,
                S(Beat.Fight, "facility", "The gate", 6).By(3), S(Beat.Fight, "facilityin", "The hall", 5).By(3), S(Beat.Take, "facilitylab", "Whatever that is", 5), S(Beat.Drive, "camp", "Out, with wheels", 1, 120f)), "Tank"),
            C(3, "VISITOR PASS", "Agent Pith calls you in. That night your watch buzzes.", 0,
                S(Beat.Go, "bureau", "The PBI"), S(Beat.Go, "bureauin", "Have a good look round"), S(Beat.Choose, "bureau", "Pith's calling. Answer (blue), or drop the watch in the sea (red)")),
            C(3, "THE PBI JOB", "The last one.", 5000),          // its scenes: LastWith, LastWithout
            Win(C(4, "GOLD", "Rust still has your car.", 4000,
                S(Beat.Drive, "junkyard", "One more time"), S(Beat.Fight, "junkyardin", "Rust, and everybody Rust knows", 8), S(Beat.Drive, "motel", "Take it home", 1, 200f)), "Supercar"),
        };

        /// <summary>You stay with the gang.</summary>
        public static readonly Scene[] LastWith =
        {
            S(Beat.Fight, "bureau", "The front door", 6).By(4), S(Beat.Take, "bureaufiles", "Photo, name, stamp: fake IDs for everybody", 5), S(Beat.Take, "bureauin", "As much money as you can carry", 8), S(Beat.Lose, "", "Lose them", 5),
            S(Beat.Sneak, "airport", "Blend in. Don't run", 4).By(4), S(Beat.Fly, "runway3", "Wings flies. To the third island!"), S(Beat.Go, "villa", "Home"),
        };
        /// <summary>You sell the gang.</summary>
        public static readonly Scene[] LastWithout =
        {
            S(Beat.Sneak, "bureau", "The getaway truck. Let the air out of its tyres", 3), S(Beat.Go, "bureauin", "Go in with them, as if nothing's wrong"), S(Beat.Lose, "", "It goes wrong. Get away", 3),
            S(Beat.Plant, "woodhouse", "Everybody meets at the old house. Get there first", 4), S(Beat.Go, "camp", "They're inside. Walk away"), S(Beat.Go, "villa", "A new name, an island, nobody else"),
        };

        static Chapter With(Chapter c, string film) { c.Film = film; return c; }
        static Chapter Win(Chapter c, string prize) { c.Prize = prize; return c; }
        static Chapter Lost(Chapter c, string film) { c.Broke = true; c.Film = film; return c; }

        public static Chapter Get(int number) => number < 1 || number > All.Length ? null : All[number - 1];

        /// <summary>The steps of a mission; the last one depends on what you chose.</summary>
        public static Scene[] Of(int number, byte ending)
        {
            var c = Get(number);
            return c == null ? new Scene[0] : number == Last ? ending == Alone ? LastWithout : LastWith : c.Scenes;
        }

        /// <summary>What comes after this many are done. 0: that was everything.</summary>
        public static int Next(int done) => done < 0 ? 1 : done >= Gold ? 0 : done + 1;

        /// <summary>Is this one with you while you're on that mission? Wings: rescued in 8. Dial: dead after 16. Whoever's sold is gone.</summary>
        public static bool Here(Pal p, int mission, byte ending)
        {
            if (mission > Last && ending == Alone) return false;
            if (mission == 1) return true;
            switch (p)
            {
                case Pal.Socket: case Pal.Moth: return mission > 2;
                case Pal.Dial: return mission > 4 && mission <= 16;
                case Pal.Fuse: return mission > 5;
                default: return mission > 8;
            }
        }

        /// <summary>Where the gang hangs around in that part of the story.</summary>
        public static string Home(int mission) => mission <= 8 ? "hideout" : mission <= 16 ? "motel" : mission <= 24 ? "camp" : mission <= Last ? "flat" : "villa";

        /// <summary>What you keep when the motel burns: a hundred and a handgun.</summary>
        public const int LeftOver = 100;
    }

    /// <summary>What people think of you: small favours raise it, robbing them costs some. It changes prices, never the story.</summary>
    public static class Respect
    {
        public static readonly string[] Names = { "Nobody", "Known", "Liked", "Respected", "Legend" };
        static readonly int[] From = { 0, 20, 60, 120, 200 };
        static readonly int[] Off = { 0, 5, 10, 15, 25 };
        public static int Rank(int points) { int r = 0; while (r < From.Length - 1 && points >= From[r + 1]) r++; return r; }
        public static int Price(int price, int points) => price <= 0 ? 0 : System.Math.Max(1, price * (100 - Off[Rank(points)]) / 100);
        public static int After(int points, int by) => System.Math.Max(0, System.Math.Min(400, points + by));
        public const int Favour = 8, Robbery = -6;
    }
}
