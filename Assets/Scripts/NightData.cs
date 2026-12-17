using UnityEngine;
namespace Torchlight
{
    [CreateAssetMenu(menuName = "Relay/Campaign")]
    public class NightData : ScriptableObject
    {
        [System.Serializable]
        public struct Night
        {
            public string biome;
            public int size, seconds, types, trees, burst;
            public float interval, wind, visibility;
            public bool river, cliffs, towers, finale;
        }
        public Night[] nights = new Night[60];
        public int refuel = 10, beacon = 18, pawn = 15, archer = 20, knight = 30, upgradeCost = 10;
        public float burn = 1.2f, refill = 22, hearthCapacity = 10, hearthSavings = .04f, hearthRadius = .25f,
        chopBonus = .25f, oilRadius = .35f, rangeBonus = .4f;
        public int carryBonus = 2, oilHealth = 15, arrowDamage = 4, plateHealth = 25, swordDamage = 5, supplies = 5;
        public void Generate()
        {
            string[] names = { "Whispering Woods", "River Crossing", "Gold Hollows", "Marsh of Shadows", "Goblin Stronghold" };
            for (int i = 0; i < 60; i++)
            {
                int act = i / 12;
                nights[i] = new Night
                {
                    biome = names[act],
                    size = act == 4 ? 40 : 35,
                    seconds = 120 + 90 * i / 59,
                    types = Mathf.Min(3, act + 1),
                    trees = 120 - act * 12,
                    burst = 2 + i / 20,
                    interval = 15 - i * .11f,
                    wind = act == 3 && i % 2 == 1 ? 1.25f : 1,
                    visibility = act == 3 ? .7f : 1,
                    river = act == 1,
                    cliffs = act == 2,
                    towers = act == 4,
                    finale = i % 12 == 11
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
