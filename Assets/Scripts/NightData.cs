using UnityEngine;
namespace Torchlight
{
    [CreateAssetMenu(menuName = "Relay/Campaign")]
    public class NightData : ScriptableObject
    {
        // Keep the first six serialized values stable.
        public enum Terrain
        {
            Original, Frozen, Desert, Volcanic, Kingdom, Darkness,
            BambooGrove, CrystalCaves, MistfallCreek, PirateCoast, OtterbankBluffs, ProspectorsBend,
            LanternMine, CopperdeepCaverns, DrownedQuarry, HauntedCemetery, WitchlightBog, SkullgatePass,
            IronwatchKeep, HowlingRidge, FrostpineVale, ShatteredGlacier, SaltwindCanyon, SunbleachedFlats,
            MirageBasin, BlackglassDunes, CinderGorge, AshfallCrater, EmberstoneBridge, FallenRamparts,
            HollowCathedral, CrownlessCourt, TombofKings, FloatingIslands, MoonlessAbyss, TheLastLantern,
        }
        public const int NightsPerMap = 3;
        public int Count => nights.Length;
        public static int MapIndex(int night) => (night - 1) / NightsPerMap;
        public static int BossIndex(int night) => maps[MapIndex(night)].boss;
        static readonly (string name, Terrain terrain, int boss)[] maps =
        {
            ("Whispering Woods", Terrain.Original, 0),
            ("Bamboo Grove", Terrain.BambooGrove, 10),
            ("Crystal Caves", Terrain.CrystalCaves, 11),
            ("Mistfall Creek", Terrain.MistfallCreek, 12),
            ("River Crossing", Terrain.Original, 1),
            ("Pirate Coast", Terrain.PirateCoast, 13),
            ("Otterbank Bluffs", Terrain.OtterbankBluffs, 14),
            ("Prospector's Bend", Terrain.ProspectorsBend, 15),
            ("Gold Hollows", Terrain.Original, 2),
            ("Lantern Mine", Terrain.LanternMine, 16),
            ("Copperdeep Caverns", Terrain.CopperdeepCaverns, 17),
            ("Drowned Quarry", Terrain.DrownedQuarry, 18),
            ("Marsh of Shadows", Terrain.Original, 3),
            ("Haunted Cemetery", Terrain.HauntedCemetery, 19),
            ("Witchlight Bog", Terrain.WitchlightBog, 20),
            ("Skullgate Pass", Terrain.SkullgatePass, 21),
            ("Goblin Stronghold", Terrain.Original, 4),
            ("Ironwatch Keep", Terrain.IronwatchKeep, 22),
            ("Howling Ridge", Terrain.HowlingRidge, 23),
            ("Frostpine Vale", Terrain.FrostpineVale, 24),
            ("Frozen Highlands", Terrain.Frozen, 5),
            ("Shattered Glacier", Terrain.ShatteredGlacier, 25),
            ("Saltwind Canyon", Terrain.SaltwindCanyon, 26),
            ("Sunbleached Flats", Terrain.SunbleachedFlats, 27),
            ("Scorched Desert", Terrain.Desert, 6),
            ("Mirage Basin", Terrain.MirageBasin, 28),
            ("Blackglass Dunes", Terrain.BlackglassDunes, 29),
            ("Cinder Gorge", Terrain.CinderGorge, 30),
            ("Volcanic Rift", Terrain.Volcanic, 7),
            ("Ashfall Crater", Terrain.AshfallCrater, 31),
            ("Emberstone Bridge", Terrain.EmberstoneBridge, 32),
            ("Fallen Ramparts", Terrain.FallenRamparts, 33),
            ("Forgotten Kingdom", Terrain.Kingdom, 8),
            ("Hollow Cathedral", Terrain.HollowCathedral, 34),
            ("Crownless Court", Terrain.CrownlessCourt, 35),
            ("Tomb of Kings", Terrain.TombofKings, 36),
            ("Floating Islands", Terrain.FloatingIslands, 37),
            ("Moonless Abyss", Terrain.MoonlessAbyss, 38),
            ("The Last Lantern", Terrain.TheLastLantern, 39),
            ("Eternal Darkness", Terrain.Darkness, 9),
        };

        [System.Serializable]
        public struct Night
        {
            public string biome;
            public Terrain terrain;
            public int size, seconds, types, trees, burst;
            public float interval, wind, visibility;
            public bool river, cliffs, towers, finale;
        }
        public Night[] nights = System.Array.Empty<Night>();
        public int refuel = 10, beacon = 18, pawn = 15, archer = 20, knight = 30, upgradeCost = 10;
        public float burn = 1.2f, refill = 22, hearthCapacity = 10, hearthSavings = .04f, hearthRadius = .25f,
        chopBonus = .25f, oilRadius = .35f, rangeBonus = .4f;
        public int carryBonus = 2, oilHealth = 15, arrowDamage = 4, plateHealth = 25, swordDamage = 5, supplies = 5;
        public void Generate()
        {
            int[] lateTrees = { 84, 72, 80, 88, 76 };
            nights = new Night[maps.Length * NightsPerMap];
            for (int i = 0; i < nights.Length; i++)
            {
                var map = maps[MapIndex(i + 1)];
                // Retain the original difficulty curve and unlock schedule across four maps per region.
                int region = i / (4 * NightsPerMap);
                int stage = i % (4 * NightsPerMap);
                bool late = region >= 5;
                nights[i] = new Night
                {
                    biome = map.name, terrain = map.terrain,
                    size = map.terrain != Terrain.Original || region == 4 ? 40 : 35,
                    seconds = late ? 180 + 30 * stage / 11 : 120 + 90 * i / 59,
                    types = Mathf.Min(3, region + 1),
                    trees = late ? lateTrees[region - 5] : 120 - region * 12,
                    burst = late ? 4 : 2 + i / 20,
                    interval = late ? 9 - .15f * (region - 5) - .08f * stage : 15 - i * .11f,
                    wind = region == 3 && i % 2 == 1 ? 1.25f : 1,
                    visibility = region == 3 ? .7f : region == 9 ? .75f : 1,
                    river = region == 1 && map.terrain == Terrain.Original,
                    cliffs = region == 2,
                    towers = region == 4,
                    finale = (i + 1) % NightsPerMap == 0
                };
            }
        }
    }
    [System.Serializable]
    public class Profile
    {
        public int unlocked = 1, gold, embers;
        public int[] levels = new int[6];
    }
}
