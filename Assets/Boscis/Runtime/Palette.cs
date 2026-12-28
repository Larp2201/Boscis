using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Every material in the game. The editor build script turns each entry into a material asset in
    /// Resources/Materials so the URP shaders get included in the build; at runtime Mat() loads them and
    /// adds the texture from Resources/Textures (tiled per metre).
    /// </summary>
    public static class Palette
    {
        public enum Kind { Lit, Unlit, Clear, Water, Baked }

        public struct Entry
        {
            public Color Color;
            public Kind Kind;
            public string Texture;
            public float Tile;      // texture repeats every Tile metres
            public float Smooth;
            public float Glow;      // how much it shines by itself
            public Entry(string hex, Kind kind = Kind.Lit, string texture = null, float tile = 1f, float smooth = 0.15f, float glow = 0f)
            {
                Glow = glow;
                ColorUtility.TryParseHtmlString(hex, out Color);
                Kind = kind;
                Texture = texture;
                Tile = tile;
                Smooth = smooth;
            }
        }

        public static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            // Monkeys (Fur is replaced by each player's own colour)
            { "Fur", new Entry("#B9652F", texture: "fur", tile: 0.3f, smooth: 0.05f) },
            { "Belly", new Entry("#E6C79A", texture: "fur", tile: 0.24f, smooth: 0.05f) },
            { "Face", new Entry("#E8A07C", smooth: 0.25f) },
            { "Mouth", new Entry("#4A1016", smooth: 0.7f) },
            { "Iris", new Entry("#7A3F14", smooth: 0.9f) },
            { "Brow", new Entry("#3B1C0E", smooth: 0.1f) },
            { "Nose", new Entry("#DC7D68", smooth: 0.35f) },
            { "Eye", new Entry("#0E0E10", smooth: 0.9f) },
            { "EyeWhite", new Entry("#F4F1EA", smooth: 0.7f) },
            { "Limb", new Entry("#A9A79F", texture: "fur", tile: 0.24f, smooth: 0.1f) },
            { "BotFur", new Entry("#9A5A2D", texture: "fur", tile: 0.3f, smooth: 0.05f) },

            // Monsters
            { "Brute", new Entry("#2B3127", texture: "fur", tile: 0.6f, smooth: 0.1f) },
            { "BruteSkin", new Entry("#6C4B45", texture: "hide", tile: 0.5f, smooth: 0.35f) },
            { "Crawler", new Entry("#18161E", texture: "hide", tile: 0.35f, smooth: 0.55f) },
            { "Statue", new Entry("#D9D6CE", texture: "stone", tile: 1.2f, smooth: 0.4f) },
            { "MonsterEye", new Entry("#FF2B12", Kind.Unlit) },
            { "Shark", new Entry("#FFFFFF", smooth: 0.6f) },
            { "Teeth", new Entry("#E8E2C8", smooth: 0.5f) },
            { "Tooth", new Entry("#E8E2C8", smooth: 0.5f) },

            { "Vine", new Entry("#55642F", texture: "bark", tile: 0.5f, smooth: 0.1f) },
            { "Petal", new Entry("#8C1F48", smooth: 0.3f) },
            { "Hollow", new Entry("#B9B3AC", texture: "hide", tile: 0.5f, smooth: 0.35f) },
            // The lab and its west wing
            // Homes (tools/blender/make_home.py)
            { "Bedding", new Entry("#3F6FB0", texture: "hide", tile: 0.4f, smooth: 0.05f) },
            { "Couch", new Entry("#5F7F78", texture: "hide", tile: 0.3f, smooth: 0.08f) },
            { "Drape", new Entry("#B54A3C", texture: "hide", tile: 0.5f, smooth: 0.05f) },
            { "Canvas", new Entry("#D9C9A8", smooth: 0.1f) },
            { "KitchenDoor", new Entry("#7FA08C", smooth: 0.45f) },
            { "Counter", new Entry("#3A3D42", texture: "marble", tile: 1.2f, smooth: 0.65f) },
            { "BathMirror", new Entry("#BCD3DC", smooth: 0.95f) },
            { "WaterStill", new Entry("#BFE4F2C0", Kind.Clear, smooth: 0.95f) },
            { "TvScreen", new Entry("#16202C", smooth: 0.9f) },
            { "PcScreen", new Entry("#2C5AA8", Kind.Unlit) },
            { "FanGlow", new Entry("#FFFFFF", Kind.Unlit) },
            { "Mesh", new Entry("#C9CCD0C8", Kind.Clear, smooth: 0.1f) },
            { "Laminate", new Entry("#D8BE96", texture: "woodfloor", tile: 2.2f, smooth: 0.35f) },
            { "Tile", new Entry("#E4EEF0", texture: "schooltile", tile: 1.1f, smooth: 0.6f) },
            { "Slat", new Entry("#5A4A40", texture: "grain", tile: 0.8f, smooth: 0.2f) },
            { "LabPanel", new Entry("#DDE4EA", texture: "scratches", tile: 1.6f, smooth: 0.45f) },
            { "LabGlow", new Entry("#7FE3FF", Kind.Unlit) },
            { "WarnGlow", new Entry("#FF9A3038", Kind.Clear, smooth: 0f) },
            { "SeaGlass", new Entry("#2FA6DA38", Kind.Clear, smooth: 0.95f) },
            { "ArcadeFloor", new Entry("#3B2F70", texture: "carpet", tile: 1.1f, smooth: 0.05f) },
            { "ArcadeWall", new Entry("#5846A8", smooth: 0.35f) },
            { "SofaCloth", new Entry("#3D6FD6", texture: "hide", tile: 0.25f, smooth: 0.1f) },
            { "Coral", new Entry("#FF7A6B", smooth: 0.15f) },
            { "Kelp", new Entry("#3E8F55", smooth: 0.3f) },
            { "Turtle", new Entry("#7FAE6A", smooth: 0.35f) },
            { "TurtleShell", new Entry("#6E5B32", smooth: 0.5f) },
            { "Jelly", new Entry("#F6B6FF9C", Kind.Clear, smooth: 0.8f) },
            { "Kraken", new Entry("#5A2440", texture: "hide", tile: 1.2f, smooth: 0.7f) },
            { "Pink", new Entry("#F2A7BC", texture: "hide", tile: 0.4f, smooth: 0.2f) },
            { "Gnash", new Entry("#C9BDB4", texture: "hide", tile: 0.6f, smooth: 0.45f) },
            { "GnashMouth", new Entry("#7A1720", smooth: 0.75f) },
            { "Shadow", new Entry("#050507", smooth: 0.25f) },
            { "Fog", new Entry("#000000FF", Kind.Clear, smooth: 0f) },
            { "FogEye", new Entry("#E9F4FF", Kind.Unlit) },
            { "Claw", new Entry("#1B1716", smooth: 0.6f) },

            // Generic colours used by models (prefix of the part name)
            { "Purple", new Entry("#6B2FA0", smooth: 0.2f) },
            { "Leather", new Entry("#7A4A28", texture: "hide", tile: 0.35f, smooth: 0.25f) },
            { "Gunmetal", new Entry("#4A4F57", texture: "scratches", tile: 0.35f, smooth: 0.65f) },
            { "Olive", new Entry("#5B6538", smooth: 0.3f) },
            { "Camo", new Entry("#4F5B3A", smooth: 0.15f) },
            { "Banana", new Entry("#FFD63A", smooth: 0.35f) },
            { "Plank", new Entry("#A8794A", texture: "planks", tile: 2f) },
            { "Rust", new Entry("#8A5238", texture: "rust", tile: 2f, smooth: 0.3f) },
            { "Bark", new Entry("#6A4A32", texture: "bark", tile: 1.3f, smooth: 0.03f) },
            { "Jungle", new Entry("#2F7A34", smooth: 0.08f) },
            { "PieceLight", new Entry("#EFE3C6", smooth: 0.55f) },
            { "PieceDark", new Entry("#3A2A26", smooth: 0.6f) },
            { "Piece", new Entry("#EFE3C6", smooth: 0.55f) },
            { "Wood", new Entry("#8A5A33", texture: "darkwood", tile: 1.6f) },
            { "Metal", new Entry("#8C9198", texture: "scratches", tile: 0.8f, smooth: 0.6f) },
            { "Gold", new Entry("#F2BE32", smooth: 0.8f) },
            { "OldGold", new Entry("#B9851F", smooth: 0.75f) },
            { "RoyalRed", new Entry("#5E0F1C", smooth: 0.35f) },
            { "Red", new Entry("#C8201E", smooth: 0.3f) },
            { "Blue", new Entry("#2B5FD9", smooth: 0.2f) },
            { "Green", new Entry("#2F9A3A", smooth: 0.2f) },
            { "Black", new Entry("#151517", smooth: 0.4f) },
            { "Stealth", new Entry("#2B2E34", smooth: 0.28f) },
            { "White", new Entry("#F2F2F2", smooth: 0.2f) },
            { "Yellow", new Entry("#F2D333", smooth: 0.3f) },
            { "Orange", new Entry("#FF7A12", smooth: 0.3f) },
            { "Glow", new Entry("#4FE6FF", Kind.Unlit) },
            { "Rock", new Entry("#857B72", texture: "rock", tile: 2.2f) },
            { "Leaf", new Entry("#3E8A2F", smooth: 0.05f) },
            { "Amber", new Entry("#D9820F", smooth: 0.8f, glow: 0.25f) },
            { "Foam", new Entry("#F4EAD2") },
            { "Glass", new Entry("#8FC4DE66", Kind.Clear, smooth: 0.9f) },
            { "PointerDot", new Entry("#FFFFFFE8", Kind.Clear, smooth: 0f) },
            { "PointerLine", new Entry("#FFFFFF90", Kind.Clear, smooth: 0f) },
            { "Bubble", new Entry("#D8F4FF70", Kind.Clear, smooth: 0.95f) },
            { "Shade", new Entry("#0000008C", Kind.Clear, smooth: 0f) },
            { "Zone", new Entry("#FFD34D55", Kind.Clear, smooth: 0f) },
            { "Drop", new Entry("#E4F4FFB8", Kind.Clear, smooth: 0.96f) },
            { "Ghost", new Entry("#9CF0FF55", Kind.Clear, smooth: 0.2f) },
            { "Rubber", new Entry("#1A1A1A", smooth: 0.1f) },
            { "Paint", new Entry("#B3171D", smooth: 0.7f) },
            { "Oxblood", new Entry("#6E1420", texture: "hide", tile: 0.4f, smooth: 0.55f) },
            { "Teak", new Entry("#6B4327", texture: "darkwood", tile: 1.3f, smooth: 0.4f) },
            { "Marble", new Entry("#E9E7E2", texture: "marble", tile: 0.9f, smooth: 0.75f) },
            { "MirrorGlass", new Entry("#AEBFC8", smooth: 0.97f) },
            { "StageCurtain", new Entry("#7A0D16", texture: "carpet", tile: 0.7f, smooth: 0.2f) },
            { "PaintYellow", new Entry("#F4C31A", smooth: 0.7f) },
            { "PaintBlue", new Entry("#1D4FB3", smooth: 0.7f) },
            { "PaintWhite", new Entry("#E9E9E9", smooth: 0.7f) },

            // School
            { "Floor", new Entry("#E2DCCB", texture: "schooltile", tile: 2.6f, smooth: 0.45f) },
            { "Dado", new Entry("#6E8F86", texture: "paintedwall", tile: 3f) },
            { "DadoB", new Entry("#A8745A", texture: "paintedwall", tile: 3f) },
            { "WhiteWall", new Entry("#F1EFE9", texture: "plaster", tile: 2.4f, smooth: 0.05f) }, // white walls and ceilings (White and PaintWhite are for things)
            { "Wall", new Entry("#EDE6D2", texture: "paintedwall", tile: 3f) },
            { "Trim", new Entry("#3F6EA3") },
            { "Locker", new Entry("#3768B0", texture: "paintedmetal", tile: 1.6f, smooth: 0.5f) },
            { "Desk", new Entry("#C99B5B", texture: "grain", tile: 0.9f, smooth: 0.3f) },
            { "Chalkboard", new Entry("#29463A", smooth: 0.05f) },
            { "Ceiling", new Entry("#F3F0E8", texture: "officeceiling", tile: 3.6f) },
            { "GymFloor", new Entry("#D9A65B", texture: "woodfloor", tile: 2f, smooth: 0.55f) },
            { "Mat", new Entry("#2A6BC5", smooth: 0.1f) },
            { "Door", new Entry("#7E5432", texture: "grain", tile: 1f) },
            { "Brick", new Entry("#A6533F", texture: "brick", tile: 1.7f) },
            { "Window", new Entry("#A9DCF5", Kind.Unlit) },
            { "Light", new Entry("#FFF6DA", Kind.Unlit) },

            // Outside / town / parking
            { "Grass", new Entry("#5F9034", texture: "grass", tile: 3.2f, smooth: 0.02f) },
            { "GrassBlade", new Entry("#6E9F3E", smooth: 0.05f) },
            { "WheatStalk", new Entry("#E0B45C", smooth: 0.05f) },
            { "Asphalt", new Entry("#4A4A50", texture: "asphalt", tile: 4f, smooth: 0.1f) },
            { "Concrete", new Entry("#9C9A95", texture: "concrete", tile: 4f) },
            { "Sidewalk", new Entry("#B9B6AE", texture: "paving", tile: 2.4f) },
            { "LineWhite", new Entry("#ECECEC", Kind.Unlit) },
            { "LineYellow", new Entry("#F2C42B", Kind.Unlit) },
            { "Roof", new Entry("#5A3A2E", texture: "shingles", tile: 2.6f, smooth: 0.1f) },
            { "DreamGrass", new Entry("#55B82C", texture: "grass", tile: 3.4f, smooth: 0.02f) },
            { "DreamBlade", new Entry("#5FC632", smooth: 0.05f) },
            { "DreamWall", new Entry("#FBF7EC", smooth: 0.07f) },
            { "DreamPlaster", new Entry("#FFF4DC", texture: "plaster", tile: 2.2f, smooth: 0.04f) },
            { "DreamRoof", new Entry("#8A3F26", texture: "shingles", tile: 2.4f, smooth: 0.08f) },
            { "HouseA", new Entry("#E8C9A0", texture: "plaster", tile: 1.6f) },
            { "HouseB", new Entry("#A8C6E0", texture: "plaster", tile: 1.6f) },
            { "HouseC", new Entry("#E2A6A6", texture: "plaster", tile: 1.6f) },
            { "Water", new Entry("#2F8FD0C8", Kind.Water, smooth: 0.85f) },
            { "MudWater", new Entry("#5A4A34D8", Kind.Water, smooth: 0.8f) },

            // New maps
            { "MallFloor", new Entry("#D9D2C6", texture: "marble", tile: 3.6f, smooth: 0.6f) },
            { "MallWall", new Entry("#C9C1B6", texture: "plaster", tile: 2f) },
            { "Moon", new Entry("#A9A9B2", texture: "moondust", tile: 5f, smooth: 0.02f) },
            { "Hull", new Entry("#E6E8EE", texture: "panels", tile: 4f, smooth: 0.5f) },
            { "HullDark", new Entry("#4D5566", texture: "panels", tile: 4f, smooth: 0.5f) },
            { "Deck", new Entry("#9A6A3C", texture: "deck", tile: 2f, smooth: 0.15f) },
            { "ShipHull", new Entry("#5B3A22", texture: "planks", tile: 2.4f, smooth: 0.15f) },
            { "Sail", new Entry("#EFE6CF", texture: "carpet", tile: 0.7f, smooth: 0.02f) },
            { "TankBack", new Entry("#1C6E9C", Kind.Unlit) },
            { "Planter", new Entry("#A9532F", smooth: 0.15f) },
            { "Straw", new Entry("#C9AE6A", texture: "carpet", tile: 0.4f, smooth: 0.02f) },
            { "Sack", new Entry("#A88652", texture: "carpet", tile: 0.25f, smooth: 0.02f) },
            { "Cloud", new Entry("#F7FBFF", smooth: 0f) },
            { "Rope", new Entry("#B99A62", texture: "carpet", tile: 0.3f, smooth: 0.02f) },
            { "Tarmac", new Entry("#33363F", texture: "tarmac", tile: 4f, smooth: 0.2f) },
            { "NightWall", new Entry("#3B4258", texture: "nightbrick", tile: 2f) },
            { "NightWallB", new Entry("#57405A", texture: "nightbrick", tile: 2f) },
            { "NightGlow", new Entry("#FFCF70", Kind.Unlit) },
            { "Aurora1", new Entry("#3DFFA055", Kind.Clear) },
            { "Aurora2", new Entry("#7A6BFF4C", Kind.Clear) },
            { "NeonPink", new Entry("#FF4FA8", Kind.Unlit) },
            { "NeonBlue", new Entry("#4FA8FF", Kind.Unlit) },
            { "NeonGreen", new Entry("#5BFF8A", Kind.Unlit) },
            { "BoardLight", new Entry("#EAD9B5", texture: "grain", tile: 2.4f, smooth: 0.4f) },
            { "BoardDark", new Entry("#5A3B2A", texture: "grain", tile: 2.4f, smooth: 0.4f) },
            { "Felt", new Entry("#1F6B45", texture: "carpet", tile: 0.6f, smooth: 0.02f) },
            { "Wool", new Entry("#141519", texture: "carpet", tile: 0.35f, smooth: 0.03f) }, // the balaclava
            { "Banner", new Entry("#8E1B2F", smooth: 0.05f) },
            { "Sand", new Entry("#DCC58C", texture: "sand", tile: 2.4f, smooth: 0.02f) },

            // Backrooms
            { "OfficeCarpet", new Entry("#6E7A84", texture: "carpet", tile: 1.0f, smooth: 0.02f) },
            { "HotelWall", new Entry("#5F8068", texture: "wallpaper", tile: 1.6f) },
            { "WheatField", new Entry("#C79A4A", texture: "grass", tile: 3.4f, smooth: 0.02f) },
            { "DarkSea", new Entry("#0E2A3AE0", Kind.Water, smooth: 0.9f) },
            { "Wallpaper", new Entry("#D8C77A", texture: "wallpaper", tile: 2.4f) },
            { "Carpet", new Entry("#B6A15A", texture: "carpet", tile: 1.1f, smooth: 0.02f) },
            { "WallpaperOld", new Entry("#7E7142", texture: "wallpaper", tile: 2.4f) },
            { "Chrome", new Entry("#C9D0D6", smooth: 0.92f) },
            { "WaterPool", new Entry("#6FDCE0A0", Kind.Water, smooth: 0.9f) },
            { "PoolTile", new Entry("#EEF5F3", texture: "schooltile", tile: 0.9f, smooth: 0.75f) },
            { "PoolAqua", new Entry("#A9DAD8", texture: "schooltile", tile: 0.9f, smooth: 0.75f) },
            { "PipeWall", new Entry("#8B7F70", texture: "dirtyconcrete", tile: 3f, smooth: 0.2f) },
            { "PipeBrick", new Entry("#7E6250", texture: "nightbrick", tile: 2.2f, smooth: 0.15f) },
            { "PipeFloor", new Entry("#6E665B", texture: "dirtyconcrete", tile: 3.6f, smooth: 0.45f) },
            { "PipePlate", new Entry("#6A6C6E", texture: "scratches", tile: 1.3f, smooth: 0.6f) },
            { "PipeRust", new Entry("#7A4A33", texture: "rust", tile: 1.6f, smooth: 0.35f) },
            { "PipeSteel", new Entry("#8E9294", texture: "paintedmetal", tile: 1.4f, smooth: 0.6f) },
            { "PipeRed", new Entry("#9A2F22", texture: "paintedmetal", tile: 1.4f, smooth: 0.5f) },
            { "PipeGreen", new Entry("#4C6B52", texture: "paintedmetal", tile: 1.4f, smooth: 0.5f) },
            { "FenceGreen", new Entry("#2E6B4C", texture: "paintedmetal", tile: 1.4f, smooth: 0.4f) },
            { "Harling", new Entry("#CFC4AC", texture: "concrete", tile: 2.4f, smooth: 0.03f) },
            { "BulbHot", new Entry("#FFC27A", Kind.Unlit) },
            { "PartyYellow", new Entry("#E6CC66", texture: "wallpaper", tile: 2.4f) },
            { "PartyPink", new Entry("#E48BB0", texture: "paintedwall", tile: 3f) },
            { "PartyBlue", new Entry("#7DB2DE", texture: "paintedwall", tile: 3f) },
            { "PartyMint", new Entry("#9AD6B4", texture: "paintedwall", tile: 3f) },
            { "PartyFloor", new Entry("#C9A06A", texture: "woodfloor", tile: 2.2f, smooth: 0.4f) },
            { "RedWall", new Entry("#7C1A14", texture: "wallpaper", tile: 2.4f) },
            { "KitA", new Entry("#FFFFFF", texture: "KitA", tile: 1f, smooth: 0.18f) }, { "KitB", new Entry("#FFFFFF", texture: "KitB", tile: 1f, smooth: 0.18f) }, // models with their own picture (tools/blender/make_kit.py)
            { "RedCarpet", new Entry("#5A1613", texture: "carpet", tile: 1.1f, smooth: 0.02f) },
            { "RedCeiling", new Entry("#63201A", texture: "officeceiling", tile: 3.6f) },
            { "RedDoor", new Entry("#3A0E0B", texture: "grain", tile: 1.6f, smooth: 0.25f) },
            { "RedGlow", new Entry("#FF2D1C", Kind.Unlit) },
            { "BRCeiling", new Entry("#E4DDB8", texture: "officeceiling", tile: 3.6f) },

            // Hub / lab / mine
            { "HubFloor", new Entry("#CFC7B5", texture: "whitetile", tile: 4.8f, smooth: 0.4f) },
            { "LabWall", new Entry("#DCE4EA", texture: "panels", tile: 6f, smooth: 0.5f) },
            { "HubTile", new Entry("#C3CBD3", texture: "whitetile", tile: 4.8f, smooth: 0.55f) },
            { "ShopTile", new Entry("#5A4B6E", texture: "darktile", tile: 4f, smooth: 0.55f) },
            { "ShopWall", new Entry("#E9D9C4", texture: "plaster", tile: 2f) },
            { "NeonOrange", new Entry("#FF8A2B", Kind.Unlit) },
            { "CaveWall", new Entry("#C9B6A4", Kind.Baked, texture: "caverock", tile: 2.6f) },
            { "CaveGround", new Entry("#B08A66", Kind.Baked, texture: "dirt", tile: 2f) },
            { "LabFloor", new Entry("#59636E", texture: "darktile", tile: 4.8f, smooth: 0.6f) },
            { "CaveRock", new Entry("#7A6E64", texture: "caverock", tile: 2f, smooth: 0.1f) },
            { "Dirt", new Entry("#6B5139", texture: "dirt", tile: 2f, smooth: 0.02f) },
            { "Rail", new Entry("#6E6A66", texture: "scratches", tile: 0.6f, smooth: 0.6f) },
            { "Copper", new Entry("#D07A3A", texture: "scratches", tile: 0.5f, smooth: 0.6f) },
            { "Iron", new Entry("#9A9EA6", texture: "scratches", tile: 0.5f, smooth: 0.6f) },
            { "Crystal", new Entry("#6FE7FF", Kind.Unlit) },
            { "Darkness", new Entry("#000000", Kind.Unlit) },

            // The four caves under the mine
            { "RustWall", new Entry("#B98E74", Kind.Baked, texture: "caverock", tile: 2.6f) },
            { "RustGround", new Entry("#A9694A", Kind.Baked, texture: "dirt", tile: 2f) },
            { "MossWall", new Entry("#7FA08A", Kind.Baked, texture: "caverock", tile: 2.6f) },
            { "MossGround", new Entry("#6F9A55", Kind.Baked, texture: "grass", tile: 1.8f) },
            { "IceWall", new Entry("#B9DBF2", Kind.Baked, texture: "caverock", tile: 3.4f) },
            { "IceGround", new Entry("#E4F1FB", Kind.Baked, texture: "moondust", tile: 5f) },
            { "EmberWall", new Entry("#9A827A", Kind.Baked, texture: "caverock", tile: 3f) },
            { "EmberGround", new Entry("#8A6E64", Kind.Baked, texture: "rock", tile: 2.4f) },
            { "RustPaint", new Entry("#C98A1E", texture: "rust", tile: 1.6f, smooth: 0.25f) },
            { "RustMetal", new Entry("#8B7D72", texture: "rust", tile: 1.2f, smooth: 0.35f) },
            { "MineLight", new Entry("#FFD79A", Kind.Unlit) },
            { "Moss", new Entry("#4E8A3A", smooth: 0.05f) },
            { "SporeCap", new Entry("#1FA3A8", smooth: 0.55f, glow: 0.35f) },
            { "SporeGlow", new Entry("#7CFFD0", smooth: 0.3f, glow: 0.95f) },
            { "Sporeback", new Entry("#7C8F5C", texture: "hide", tile: 0.8f, smooth: 0.2f) },
            { "Shard", new Entry("#A6DBF7", smooth: 0.92f, glow: 0.10f) },
            { "ShardGlow", new Entry("#6FD0FF", smooth: 0.6f, glow: 1f) },
            { "Cinder", new Entry("#4A403E", texture: "rock", tile: 1.1f, smooth: 0.25f) },
            { "Stitches", new Entry("#C2A27E", texture: "carpet", tile: 0.28f, smooth: 0.05f) },
            { "Longneck", new Entry("#D9C4B2", texture: "hide", tile: 0.5f, smooth: 0.4f) },
            { "ClownSuit", new Entry("#FFFFFF", texture: "carpet", tile: 0.25f, smooth: 0.1f) },
            { "ClownFace", new Entry("#F4F0EA", smooth: 0.35f) },
            { "ClownHair", new Entry("#FF6A14", smooth: 0.1f) },
            { "DiverSuit", new Entry("#A8976A", texture: "carpet", tile: 0.3f, smooth: 0.15f) },
            { "DiverGlass", new Entry("#5CFFB0", smooth: 0.9f, glow: 0.9f) },
            { "Uniform", new Entry("#2A3358", texture: "carpet", tile: 0.22f, smooth: 0.08f) },
            { "HeadLight", new Entry("#FFF0B8", Kind.Unlit) },
            { "Brass", new Entry("#C9913C", smooth: 0.75f) },
            { "Hair", new Entry("#0C0A0B", smooth: 0.55f) },
            { "Wire", new Entry("#14110F", smooth: 0.5f) },
            { "Partygoer", new Entry("#B58E2C", texture: "hide", tile: 0.45f, smooth: 0.35f) },
            { "Krampus", new Entry("#3A2F29", texture: "hide", tile: 0.4f, smooth: 0.15f) },
            { "Wendigo", new Entry("#A39C94", texture: "hide", tile: 0.6f, smooth: 0.3f) },
            { "HayFur", new Entry("#7A5636", texture: "hide", tile: 0.4f, smooth: 0.15f) },
            { "Lurch", new Entry("#5C5A60", texture: "hide", tile: 0.5f, smooth: 0.6f) },
            { "Wyrm", new Entry("#CDBDB4", texture: "hide", tile: 0.6f, smooth: 0.5f) },
            { "WardenStone", new Entry("#2B2636", texture: "rock", tile: 1.1f, smooth: 0.5f) },
            { "AetherBark", new Entry("#CFC7E6", texture: "bark", tile: 1.0f) },
            { "AetherLeaf", new Entry("#5B7BFF", smooth: 0.3f, glow: 0.35f) },
            { "AetherGrass", new Entry("#6E5BD6", texture: "grass", tile: 1.6f) },
            { "MoonLight", new Entry("#FFE98A", smooth: 0.3f, glow: 0.9f) },
            { "Bread", new Entry("#C98A45", smooth: 0.1f) },
            { "Steel", new Entry("#8D949C", texture: "scratches", tile: 0.6f, smooth: 0.55f) },
            { "LampLight", new Entry("#FFD27A", smooth: 0.3f, glow: 1.4f) },
            { "DarkWood", new Entry("#7A4A2E", texture: "darkwood", tile: 0.8f, smooth: 0.35f) },
            { "Grey", new Entry("#70757B", smooth: 0.25f) },
            { "RedRock", new Entry("#B4623A", texture: "sand", tile: 0.12f, smooth: 0.05f) },
            { "PaleRock", new Entry("#D9A877", texture: "sand", tile: 0.12f, smooth: 0.05f) },
            { "Coal", new Entry("#1B1B20", smooth: 0.55f) },
            { "StarOre", new Entry("#FFE9A0", smooth: 0.8f, glow: 1.1f) },
            { "AetherGlow", new Entry("#8E5CFF", smooth: 0.5f, glow: 1.2f) },
            { "LakeIce", new Entry("#BFE3F5D8", Kind.Clear, smooth: 0.95f) },
            { "ClearIce", new Entry("#A9DCF570", Kind.Clear, smooth: 0.95f) },
            { "Lava", new Entry("#FF5A12", smooth: 0.2f, glow: 1.25f) },
            { "LavaCrust", new Entry("#3A2622", texture: "rock", tile: 1.4f, smooth: 0.15f, glow: 0.05f) },
            { "Basalt", new Entry("#4B4648", texture: "rock", tile: 1.6f, smooth: 0.2f) },
            { "Tin", new Entry("#C9D3CE", texture: "scratches", tile: 0.5f, smooth: 0.7f) },
            { "Jade", new Entry("#3FB07A", smooth: 0.8f, glow: 0.18f) },
            { "Emerald", new Entry("#12D06A", smooth: 0.95f, glow: 0.4f) },
            { "Silver", new Entry("#E8EEF4", texture: "scratches", tile: 0.5f, smooth: 0.9f) },
            { "Sapphire", new Entry("#2A62FF", smooth: 0.95f, glow: 0.45f) },
            { "Obsidian", new Entry("#17131F", smooth: 0.97f) },
            { "Ruby", new Entry("#FF1F3D", smooth: 0.95f, glow: 0.45f) },

            // UI
            { "Board", new Entry("#1D2430", smooth: 0.3f) },
            { "Button", new Entry("#3B7DD8", smooth: 0.4f) },
            { "ButtonOn", new Entry("#3FCB6A", smooth: 0.4f) },
            { "ButtonOff", new Entry("#5E636B", smooth: 0.4f) },
            { "ButtonRed", new Entry("#D8443B", smooth: 0.4f) },
            { "Highlight", new Entry("#FFD34D", Kind.Unlit) },
            { "Rat", new Entry("#5A4A42", texture: "fur", tile: 0.12f, smooth: 0.1f) },
            { "Beige", new Entry("#E8E3D6", smooth: 0.35f) }, // plastic that used to be white
            { "BeigeDark", new Entry("#C4BCAA", smooth: 0.3f) },
            { "Lens", new Entry("#0A1830", smooth: 1f) },
            { "Screen", new Entry("#0E1A22", Kind.Unlit) },

            // Gore
            { "Blood", new Entry("#6E0508", smooth: 0.85f) },
            { "BloodFresh", new Entry("#9B0B10", smooth: 0.9f) },
            { "Flesh", new Entry("#B4474A", smooth: 0.5f) },
            { "Whaleskin", new Entry("#3A4754", texture: "hide", tile: 2.5f, smooth: 0.75f) },
            { "Bone", new Entry("#EDE6D0", smooth: 0.3f) },
            { "Marrow", new Entry("#7E2422", smooth: 0.6f) },
            { "Nerve", new Entry("#E9C9A6", smooth: 0.75f) },
            { "Vein", new Entry("#5A1230", smooth: 0.85f) },
            { "Fat", new Entry("#E2C07C", smooth: 0.55f) },
            { "Guts", new Entry("#CF8D86", smooth: 0.8f) },
            { "Organ", new Entry("#5E1A1C", smooth: 0.8f) },
            { "Skin", new Entry("#A87A66", smooth: 0.3f) }, // painted over with whatever its owner is covered in
            { "Features", new Entry("#FFFFFF", smooth: 0.6f) }, // eyes, lids, brows, mouth: painted into the mesh (Face.cs)
            { "Meat", new Entry("#FFFFFF", smooth: 0.8f) }, // the colours are painted into the mesh (Gore.Merged)
            { "NeonRed", new Entry("#FF3B3B", Kind.Unlit) },
            { "NeonPurple", new Entry("#A05BFF", Kind.Unlit) },
            { "NeonSkin", new Entry("#F0A890", Kind.Unlit) },
            { "NeonBrown", new Entry("#9A5A2D", Kind.Unlit) },
            { "MuzzleHot", new Entry("#FFF4C4", Kind.Unlit) },
            { "MuzzleRed", new Entry("#FF9A34", Kind.Unlit) },
            { "BlastCore", new Entry("#FFF3C8", Kind.Unlit) },
            { "Blast", new Entry("#FFA62B", Kind.Unlit) },
            { "Ember", new Entry("#D8400E", Kind.Unlit) },
            { "Smoke", new Entry("#3A3633", smooth: 0f) },
            { "Rgb0", new Entry("#FF4040", Kind.Unlit) },
            { "Rgb1", new Entry("#FFD940", Kind.Unlit) },
            { "Rgb2", new Entry("#50FF60", Kind.Unlit) },
            { "Rgb3", new Entry("#40F0FF", Kind.Unlit) },
            { "Rgb4", new Entry("#5868FF", Kind.Unlit) },
            { "Rgb5", new Entry("#FF48E0", Kind.Unlit) },
            { "SeatGrey", new Entry("#A9A7A1", texture: "hide", tile: 0.3f, smooth: 0.03f) },
            { "RgbDim", new Entry("#3D3A12", Kind.Unlit) },
            { "Cardboard", new Entry("#B08858", texture: "hide", tile: 0.6f, smooth: 0.05f) },
            { "BoxBlue", new Entry("#6E8FD8", smooth: 0.3f) },
            { "BoxLilac", new Entry("#A792D6", smooth: 0.3f) },
            { "BoxGreen", new Entry("#8FBF6A", smooth: 0.3f) },
            { "Sock", new Entry("#121214", smooth: 0.02f) },
            { "Coat", new Entry("#0C0C0E", smooth: 0.02f) },
            { "ScarfBlue", new Entry("#1B2F8F", smooth: 0.03f) },
            { "Vapour0", new Entry("#EEF2F666", Kind.Clear, smooth: 0f) },
            { "Vapour1", new Entry("#EEF2F648", Kind.Clear, smooth: 0f) },
            { "Vapour2", new Entry("#EEF2F62C", Kind.Clear, smooth: 0f) },
            { "Vapour3", new Entry("#EEF2F614", Kind.Clear, smooth: 0f) },
            { "SmokeDark", new Entry("#1B1918", smooth: 0f) },
            { "Scorch", new Entry("#0B0A09", smooth: 0.05f) },
            { "Shock", new Entry("#FFE6B455", Kind.Clear, smooth: 0f) },
            { "Pulp", new Entry("#9DB56A", smooth: 0.7f) },
            { "Sap", new Entry("#B7C43A", smooth: 0.9f) },

            // Iron Boscis and the liquid tank
            { "SuitRed", new Entry("#B0141B", smooth: 0.85f) },
            { "SuitGold", new Entry("#E2A93A", smooth: 0.88f) },
            { "Reactor", new Entry("#BFF3FF", Kind.Unlit) },
            { "Laser", new Entry("#FF5A3C", Kind.Unlit) },
            { "Flame", new Entry("#FFB13B", Kind.Unlit) },
            { "FlameCore", new Entry("#E8F6FF", Kind.Unlit) },
            { "VatGlass", new Entry("#BFF6E630", Kind.Clear, smooth: 0.95f) },
            { "VatLiquid", new Entry("#3BFFB23C", Kind.Clear, smooth: 0.4f) },
            // The big wide world
            { "RedSandstone", new Entry("#9E5B45", texture: "stone", tile: 2.2f) },
            { "BlondSandstone", new Entry("#C9B184", texture: "stone", tile: 2.2f) },
            { "Soot", new Entry("#6B5F55", texture: "stone", tile: 2.2f) },
            { "Limestone", new Entry("#E2D6BC", texture: "stone", tile: 2.6f) },
            { "Slate", new Entry("#4C525C", texture: "shingles", tile: 2.2f, smooth: 0.25f) },
            { "Zinc", new Entry("#7E8A96", texture: "paintedmetal", tile: 2.4f, smooth: 0.45f) },
            { "Pane", new Entry("#22303C", smooth: 0.95f) },
            { "PaneBlue", new Entry("#3A6A8C", smooth: 0.95f) },
            { "TowerIron", new Entry("#7A5B42", texture: "paintedmetal", tile: 2f, smooth: 0.35f) },
            { "PyramidStone", new Entry("#D3B073", texture: "stone", tile: 3f, smooth: 0.02f) },
            { "Wafer", new Entry("#D9A25C", smooth: 0.1f) },
            { "Vanilla", new Entry("#FFF0C4", smooth: 0.45f) },
            { "Strawberry", new Entry("#F792A8", smooth: 0.45f) },
            { "Mint", new Entry("#A4E6C4", smooth: 0.45f) },
            { "Turquoise", new Entry("#3FB6B2", smooth: 0.4f) },
            { "Snow", new Entry("#F2F6FC", texture: "moondust", tile: 6f, smooth: 0.12f) },
            { "Ice", new Entry("#A9D6EC", smooth: 0.9f) },
            { "Pine", new Entry("#1F4A34", smooth: 0.05f) },
            { "Turf", new Entry("#3F8F38", texture: "grass", tile: 1.6f, smooth: 0.02f) },
            { "TurfLight", new Entry("#57A845", texture: "grass", tile: 1.6f, smooth: 0.02f) },
            { "Gravel", new Entry("#CBB994", texture: "dirt", tile: 1.6f, smooth: 0.02f) },
            { "Kerb", new Entry("#8F8C86", texture: "concrete", tile: 2f) },
            { "Curtain", new Entry("#14161C", smooth: 0.7f) },
            { "Net", new Entry("#F4F4F4B0", Kind.Clear, smooth: 0f) },
            { "Dust", new Entry("#D8CFC0", smooth: 0.05f) },
        };

        public const string ResourceFolder = "Materials";
        public const string LitShader = "Boscis/Surface";
        public const string UnlitShader = "Universal Render Pipeline/Unlit";

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Material> Plain = new Dictionary<string, Material>();

        public static string ShaderFor(Kind kind) => kind == Kind.Unlit ? UnlitShader : LitShader;

        /// <summary>Everything about a material except its texture. Used by the build script and as a fallback at runtime.</summary>
        public static void Setup(Material m, Entry e)
        {
            m.SetColor("_BaseColor", e.Color);
            if (e.Kind == Kind.Unlit) return;
            bool clear = e.Kind == Kind.Clear || e.Kind == Kind.Water;
            m.SetFloat("_Baked", e.Kind == Kind.Baked ? 1f : 0f);
            m.SetFloat("_Smoothness", e.Smooth);
            if (e.Glow > 0f) m.SetFloat("_Emission", e.Glow);
            m.SetFloat("_Rim", clear ? 0f : 0.35f);
            m.SetFloat("_Metal", IsMetal(m.name) ? 1f : 0f);
            m.SetFloat("_Water", e.Kind == Kind.Water ? 1f : 0f);
            m.SetFloat("_SrcBlend", clear ? 5f : 1f);   // SrcAlpha / One
            m.SetFloat("_DstBlend", clear ? 10f : 0f);  // OneMinusSrcAlpha / Zero
            m.SetFloat("_ZWrite", clear ? 0f : 1f);
            m.renderQueue = clear ? 3000 : 2000;
            m.SetShaderPassEnabled("ShadowCaster", !clear);
        }

        static readonly string[] Metals = { "Metal", "Gunmetal", "Gold", "Chrome", "Steel", "Silver", "Brass", "Copper", "Iron", "BrushedMetal", "Aluminium" };
        static bool IsMetal(string name) { foreach (var k in Metals) if (name == k || name.StartsWith(k + " ") || name.StartsWith(k + "(")) return true; return false; }

        public static Material Mat(string name)
        {
            Material m;
            if (Cache.TryGetValue(name, out m) && m != null) return m;
            Entry e;
            if (!Entries.TryGetValue(name, out e))
            {
                Debug.LogWarning("[Boscis] no material called " + name);
                Entries.TryGetValue("White", out e);
            }
            m = Load(name, e);
            Dress(m, e, e.Kind == Kind.Baked);
            Cache[name] = m;
            Tint(name, m);
            return m;
        }

        /// <summary>
        /// Puts the texture and its bumps on. Pictures are evened out to half brightness (tools/textures) and turned up again here, so the
        /// material's colour stays about what it says above. <paramref name="around"/>: for meshes without uv (models, the cave), laid on from three sides.
        /// </summary>
        /// <summary>Ground there's a lot of: its own picture again, twelve times as big, so that a field isn't one colour from far away.</summary>
        static readonly Dictionary<string, float> Vast = new Dictionary<string, float> { { "grass", 0.7f }, { "dirt", 0.4f }, { "sand", 0.9f }, { "moondust", 0.6f }, { "tarmac", 0.5f }, { "asphalt", 0.35f }, { "rock", 0.4f } };

        static void Dress(Material m, Entry e, bool around)
        {
            if (string.IsNullOrEmpty(e.Texture)) { if (e.Kind == Kind.Lit) Worn(m); return; }
            var tex = Resources.Load<Texture2D>("Textures/" + e.Texture);
            var bumps = Resources.Load<Texture2D>("Textures/" + e.Texture + "_n");
            // The models from the library have their own uv, and their picture has its real colours.
            bool own = e.Texture.StartsWith("Kit");
            if (own) around = false;
            if (tex == null) { Debug.LogWarning("[Boscis] no texture called " + e.Texture); return; }
            float s = 1f / Mathf.Max(0.05f, e.Tile);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", new Vector2(s, s));
            m.SetFloat("_Gain", own ? 1f : around ? 1.9f : 1.6f);
            m.SetFloat("_Tri", around ? s : 0f);
            float far;
            if (Vast.TryGetValue(e.Texture, out far)) m.SetFloat("_Macro", far);
            if (bumps == null) return;
            m.SetTexture("_BumpMap", bumps);
            m.SetFloat("_Bump", 1f);
        }

        /// <summary>Nothing is just a colour: what has no picture of its own gets one of what it's made of.</summary>
        static readonly Dictionary<string, KeyValuePair<string, float>> Made = Stuff();
        static Dictionary<string, KeyValuePair<string, float>> Stuff()
        {
            var d = new Dictionary<string, KeyValuePair<string, float>>();
            System.Action<string, string, float> add = (tex, names, tile) => { foreach (var n in names.Split(' ')) d[n] = new KeyValuePair<string, float>(tex, tile); };
            add("hide", "Face Nose Shark Mouth GnashMouth Turtle Flesh Meat Skin Organ Fat Guts Muscle ClownFace Banana Pulp Coral", 0.22f);
            add("cloth", "Petal Canvas Camo Banner Mat Curtain Coat Sock ScarfBlue RoyalRed Cloth Flag SuitCloth", 0.2f);
            add("leaf", "Kelp Jungle Leaf Moss Planter Pine AetherLeaf SporeCap", 0.4f);
            add("scratches", "Gold OldGold Brass Chrome TurtleShell Claw Tooth Teeth Bone SuitRed SuitGold StarOre Stealth Olive Paint PaintYellow PaintBlue PaintWhite Trim BoxBlue BoxLilac BoxGreen", 0.5f);
            add("plastic", "KitchenDoor ArcadeWall Shadow Purple PieceLight PieceDark Piece Red Blue Green Black White Yellow Orange Rubber Grey Beige BeigeDark Board Button Foam Wire Coal Turquoise", 0.35f);
            add("grain", "Wafer Bread", 0.2f);
            return d;
        }

        static void Worn(Material m)
        {
            KeyValuePair<string, float> k;
            if (!Made.TryGetValue(m.name, out k)) return;
            var tex = Resources.Load<Texture2D>("Textures/" + k.Key);
            if (tex == null) return;
            float s = 1f / k.Value;
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", new Vector2(s, s));
            m.SetFloat("_Gain", 1.9f);
            m.SetFloat("_Tri", s);
            var bumps = Resources.Load<Texture2D>("Textures/" + k.Key + "_n");
            if (bumps == null) return;
            m.SetTexture("_BumpMap", bumps);
            m.SetFloat("_Bump", k.Key == "scratches" || k.Key == "plastic" ? 0.5f : 0.8f);
        }

        // ---- cheese: everybody bleeds melted cheddar

        static readonly Dictionary<string, Color> Cheddar = new Dictionary<string, Color>
        {
            { "Blood", new Color(0.91f, 0.59f, 0.08f) }, { "BloodFresh", new Color(1f, 0.74f, 0.17f) }, { "Flesh", new Color(0.96f, 0.72f, 0.22f) }, { "Bone", new Color(0.86f, 0.62f, 0.34f) }, { "Marrow", new Color(0.72f, 0.45f, 0.18f) },
            { "Nerve", new Color(1f, 0.86f, 0.42f) }, { "Vein", new Color(0.94f, 0.62f, 0.1f) }, { "Fat", new Color(1f, 0.94f, 0.7f) }, { "Guts", new Color(1f, 0.8f, 0.36f) }, { "Organ", new Color(0.88f, 0.46f, 0.12f) },
        };
        static bool _cheese;

        /// <summary>A material's colour as it is now.</summary>
        public static Color Hue(string name)
        {
            Color c;
            Entry e;
            return _cheese && Cheddar.TryGetValue(name, out c) ? c : Entries.TryGetValue(name, out e) ? e.Color : Color.white;
        }

        public static void Cook(bool cheese)
        {
            if (cheese == _cheese) return;
            _cheese = cheese;
            foreach (var name in Cheddar.Keys)
            {
                Material m;
                if (Cache.TryGetValue(name, out m) && m != null) m.SetColor("_BaseColor", Hue(name));
                if (Plain.TryGetValue(name, out m) && m != null) m.SetColor("_BaseColor", Hue(name));
            }
            Gore.Fresh();
        }

        // ---- lights out: things that glow by themselves have to go dark along with the lamps

        static float _glow = 1f, _paint = 1f;
        static readonly HashSet<string> Glowing = new HashSet<string> { "Light", "Window", "NightGlow", "NeonPink", "NeonBlue", "NeonGreen", "NeonOrange", "NeonRed", "NeonPurple", "Crystal", "Reactor", "Flame", "FlameCore" };
        static readonly HashSet<string> Painted = new HashSet<string> { "LineWhite", "LineYellow" };

        /// <summary><paramref name="glow"/>: lamps, windows and neon. <paramref name="paint"/>: bright paint that's really lit by its surroundings.</summary>
        public static void Dim(float glow, float paint)
        {
            _glow = glow;
            _paint = paint;
            foreach (var kv in Cache) if (kv.Value != null) Tint(kv.Key, kv.Value);
        }

        static void Tint(string name, Material m)
        {
            if (_cheese && Cheddar.ContainsKey(name)) m.SetColor("_BaseColor", Hue(name));
            float k = Glowing.Contains(name) ? _glow : Painted.Contains(name) ? _paint : -1f;
            if (k < 0f) return;
            Color c = Entries[name].Color;
            m.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a));
        }

        static Material Load(string name, Entry e)
        {
            var asset = Resources.Load<Material>(ResourceFolder + "/" + name);
            if (asset != null) return new Material(asset) { name = name };
            var shader = e.Kind == Kind.Unlit ? Shader.Find(UnlitShader) : Resources.Load<Shader>("Shaders/Surface");
            var m = new Material(shader) { name = name, enableInstancing = true };
            Setup(m, e);
            return m;
        }

        /// <summary>For sculpted models: they have no uv, so the texture goes on from three sides.</summary>
        public static Material ModelMat(string name)
        {
            Entry e;
            if (!Entries.TryGetValue(name, out e) || string.IsNullOrEmpty(e.Texture)) return Mat(name);
            Material m;
            if (Plain.TryGetValue(name, out m) && m != null) return m;
            m = Load(name, e);
            Dress(m, e, true);
            Plain[name] = m;
            return m;
        }

        static readonly HashSet<string> Wooden = new HashSet<string> { "planks", "deck", "woodfloor", "grain", "darkwood", "bark" }, Metallic = new HashSet<string> { "scratches", "paintedmetal", "panels", "rust" },
            Yielding = new HashSet<string> { "grass", "dirt", "sand", "carpet", "moondust", "fur", "hide" };
        /// <summary>What something sounds like when you slap it: hard, wood, metal or soft.</summary>
        public static string Feel(Collider c)
        {
            var r = c != null ? c.GetComponentInChildren<Renderer>() : null;
            var tex = r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap") ? r.sharedMaterial.GetTexture("_BaseMap") : null;
            string n = tex != null ? tex.name : "";
            return Wooden.Contains(n) ? "wood" : Metallic.Contains(n) ? "metal" : Yielding.Contains(n) ? "soft" : "hard";
        }

        static readonly Dictionary<Collider, bool> Lawns = new Dictionary<Collider, bool>();
        /// <summary>Is this ground made of grass? (Meadow.cs)</summary>
        public static bool Grassy(Collider c)
        {
            bool is_;
            if (Lawns.TryGetValue(c, out is_)) return is_;
            if (Lawns.Count > 400) Lawns.Clear();
            var r = c.GetComponent<Renderer>();
            if (r == null) r = c.GetComponentInChildren<Renderer>(true);
            var tex = r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap") ? r.sharedMaterial.GetTexture("_BaseMap") : null;
            return Lawns[c] = tex != null && tex.name == "grass";
        }

        static readonly Dictionary<Material, Material> Stilled = new Dictionary<Material, Material>();
        /// <summary>The same material for a piece of the map with its lamplight painted in and its own uv (<see cref="Stills"/>).</summary>
        public static Material Still(Material m)
        {
            Material s;
            if (Stilled.TryGetValue(m, out s) && s != null) return s;
            s = new Material(m);
            s.SetFloat("_Still", 1f);
            s.SetFloat("_Tri", 0f);
            return Stilled[m] = s;
        }

        /// <summary>A private copy of a material with a different colour (player fur, cars...).</summary>
        public static Material Tinted(string baseName, Color color)
        {
            var m = new Material(ModelMat(baseName));
            m.SetColor("_BaseColor", color);
            return m;
        }
    }
}
