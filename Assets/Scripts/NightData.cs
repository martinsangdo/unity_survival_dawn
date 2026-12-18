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
        static readonly (string name, Terrain terrain)[] maps =
        {
            ("Whispering Woods", Terrain.Original),
            ("Bamboo Grove", Terrain.BambooGrove),
            ("Crystal Caves", Terrain.CrystalCaves),
            ("Mistfall Creek", Terrain.MistfallCreek),
            ("River Crossing", Terrain.Original),
            ("Pirate Coast", Terrain.PirateCoast),
            ("Otterbank Bluffs", Terrain.OtterbankBluffs),
            ("Prospector's Bend", Terrain.ProspectorsBend),
            ("Gold Hollows", Terrain.Original),
            ("Lantern Mine", Terrain.LanternMine),
            ("Copperdeep Caverns", Terrain.CopperdeepCaverns),
            ("Drowned Quarry", Terrain.DrownedQuarry),
            ("Marsh of Shadows", Terrain.Original),
            ("Haunted Cemetery", Terrain.HauntedCemetery),
            ("Witchlight Bog", Terrain.WitchlightBog),
            ("Skullgate Pass", Terrain.SkullgatePass),
            ("Goblin Stronghold", Terrain.Original),
            ("Ironwatch Keep", Terrain.IronwatchKeep),
            ("Howling Ridge", Terrain.HowlingRidge),
            ("Frostpine Vale", Terrain.FrostpineVale),
            ("Frozen Highlands", Terrain.Frozen),
            ("Shattered Glacier", Terrain.ShatteredGlacier),
            ("Saltwind Canyon", Terrain.SaltwindCanyon),
            ("Sunbleached Flats", Terrain.SunbleachedFlats),
            ("Scorched Desert", Terrain.Desert),
            ("Mirage Basin", Terrain.MirageBasin),
            ("Blackglass Dunes", Terrain.BlackglassDunes),
            ("Cinder Gorge", Terrain.CinderGorge),
            ("Volcanic Rift", Terrain.Volcanic),
            ("Ashfall Crater", Terrain.AshfallCrater),
            ("Emberstone Bridge", Terrain.EmberstoneBridge),
            ("Fallen Ramparts", Terrain.FallenRamparts),
            ("Forgotten Kingdom", Terrain.Kingdom),
            ("Hollow Cathedral", Terrain.HollowCathedral),
            ("Crownless Court", Terrain.CrownlessCourt),
            ("Tomb of Kings", Terrain.TombofKings),
            ("Floating Islands", Terrain.FloatingIslands),
            ("Moonless Abyss", Terrain.MoonlessAbyss),
            ("The Last Lantern", Terrain.TheLastLantern),
            ("Eternal Darkness", Terrain.Darkness),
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
