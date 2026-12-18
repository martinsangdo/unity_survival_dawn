using UnityEngine;

namespace Torchlight
{
    // Each character is one compass bearing. A slash starts the next wave.
    public sealed class NightPlan
    {
        public readonly string title;
        public readonly int upper, lower;
        public readonly Vector2Int[] groves;
        public readonly string[] waves;

        NightPlan(string title, int upper, int lower, string woods, string attacks)
        {
            this.title = title;
            this.upper = upper;
            this.lower = -lower;
            waves = attacks.Split('/');
            groves = new Vector2Int[woods.Length];
            for (int i = 0; i < woods.Length; i++)
                groves[i] = Direction(woods[i]) * (i % 2 == 0 ? 8 : 12);
        }

        public static Vector2Int Direction(char side) => side switch
        {
            'N' => Vector2Int.up, 'S' => Vector2Int.down,
            'E' => Vector2Int.right, 'W' => Vector2Int.left,
            _ => throw new System.ArgumentException("Unknown bearing " + side)
        };

        public static NightPlan For(int number) => campaign[number - 1];
        static readonly NightPlan[] campaign =
        {
            // Woods
            new("First Spark", 3,3,"NESW","E/W/N/S"),
            new("Scattered Pines", 4,6,"NSEW","NS/E/W"),
            new("The Clearing", 7,7,"WENS","S/N/EW"),
            new("Twin Groves", 3,5,"EWWE","E/W/EW"),
            new("Northern Threat", 6,2,"NN","N/N/NE"),
            new("The Hollow", 2,4,"WSEN","EW/NS"),
            new("Southern Timber", 5,8,"SS","S/S/SW"),
            new("Crooked Trail", 8,3,"NW","W/N/NW"),
            new("Divided Forest", 6,6,"ESW","ES/W/SE"),
            new("Westwatch", 4,2,"WW","W/W/NS"),
            new("Encircled", 2,7,"SE","NS/EW/NE/SW"),
            new("Heart of the Woods", 5,5,"NEWS","N/ES/WN/SE"),
            // River
            new("First Ford", 4,3,"NS","W/E/W"),
            new("South Ferry", 2,8,"SS","S/E/SW"),
            new("High Water", 8,6,"NN","N/E/NW"),
            new("East Bank", 5,2,"EE","E/NE/SE"),
            new("Twin Islands", 6,6,"EWWE","EW/W/E"),
            new("Split Current", 3,7,"SW","NS/EW/S"),
            new("Reed Landing", 7,4,"NE","N/EN/E"),
            new("West Wharf", 2,5,"WW","W/SW/NW"),
            new("Long Crossing", 8,8,"SN","S/N/NS"),
            new("The Narrows", 2,2,"NWSE","WE/NS/E"),
            new("Floodplain", 6,3,"WN","WN/SE/WE"),
            new("Last Bridge", 4,7,"ESNW","E/W/NS/EW"),
            // Hollows
            new("Copper Pass", 3,4,"WN","W/N/E"),
            new("Sunken Path", 5,7,"SS","S/ES/W"),
            new("East Quarry", 2,6,"EE","E/E/EW"),
            new("High Ridge", 8,2,"NN","N/W/NE"),
            new("Forked Vein", 6,5,"WE","WE/N/S"),
            new("Hammerfall", 4,8,"SW","SW/S/EW"),
            new("North Shaft", 7,3,"NE","N/NS/NE"),
            new("Broken Spur", 3,7,"WS","W/WS/S"),
            new("Granite Gates", 2,2,"SN","NS/WE/NS"),
            new("Prospector's Run", 7,8,"EWS","E/S/WN"),
            new("Cracked Crown", 5,4,"WEN","NW/ES/N"),
            new("Golden Summit", 8,6,"NSEW","NS/EW/NESW"),
            // Marsh
            new("Blue Reeds", 4,4,"NS","S/W/E"),
            new("Blackwater", 7,2,"NW","NW/W/S"),
            new("Lost Causeway", 3,8,"SS","S/W/S"),
            new("Willow Bend", 6,5,"EN","EN/N/E"),
            new("Cold Pools", 2,6,"WE","WE/S/WE"),
            new("Mire's Edge", 8,4,"NN","N/NE/NW"),
            new("Cypress Isle", 5,3,"WW","W/N/WS"),
            new("Drowned Trail", 6,8,"ES","ES/WN/S"),
            new("Fogbound", 2,3,"SNW","NS/W/EW"),
            new("Deep Fen", 8,7,"EWNS","EW/NS/SE"),
            new("Wisp Crossing", 4,6,"NEE","NE/SW/NS"),
            new("Shadow Basin", 3,2,"WESN","S/WE/NESW"),
            // Stronghold
            new("Outer Wall", 5,4,"NS","N/S/WE"),
            new("West Gate", 2,7,"WW","W/WE/W"),
            new("Supply Road", 8,5,"NE","E/N/ES"),
            new("Southern Rampart", 4,8,"SS","S/SW/SE"),
            new("The Barracks", 3,3,"WE","WE/NS/W"),
            new("Iron Teeth", 6,2,"NW","NW/SE/NW"),
            new("East Bastion", 7,6,"EE","E/WE/NS"),
            new("Siege Road", 2,5,"SW","SW/N/EW"),
            new("Twin Keeps", 8,8,"SN","SN/WE/ES"),
            new("War Council", 5,7,"ENW","EW/N/SW"),
            new("Final Approach", 4,2,"NES","NES/WNS/EW"),
            new("Last Stand", 6,6,"NEWS","NESW/SWNE/ENWS"),
            // Frozen Highlands
            new("Snowline", 3,5,"NSWE","N/WE/N/S"),
            new("Icebound Lake", 7,3,"NN","NS/E/N/W"),
            new("Pine Shelter", 4,8,"WN","W/WN/E/S"),
            new("White Ridge", 6,4,"NE","NE/ES/N/W"),
            new("Glacier Fork", 2,7,"WE","EW/NS/E/N"),
            new("Frozen Steps", 8,6,"SS","S/SW/N/E"),
            new("Northwind", 5,2,"NW","N/NW/S/NE"),
            new("Blue Ice", 7,8,"SN","E/W/NS/S"),
            new("Winter Pass", 3,3,"SE","SE/W/NE/S"),
            new("Cold Divide", 5,7,"EW","EW/S/WE/N"),
            new("Frost Ring", 8,2,"EN","EN/WN/S/E"),
            new("Summit Watch", 4,4,"WNES","NS/WE/NE/SW"),

            // Scorched Desert
            new("Sandstone Gate", 6,4,"ES","E/S/ES/W"),
            new("Palm Springs", 2,7,"WW","W/N/W/SE"),
            new("Dune Sea", 8,6,"NN","N/EW/N/S"),
            new("Dry Wells", 5,2,"SS","S/W/S/NE"),
            new("Caravan Bend", 7,8,"SW","SW/NE/E/N"),
            new("Sunken Oasis", 3,3,"EE","E/EN/W/S"),
            new("Red Mesa", 5,7,"NW","NW/S/NS/W"),
            new("Salt Flats", 8,2,"WE","WE/S/E/N"),
            new("Mirage Road", 4,4,"EN","EN/S/W/NS"),
            new("Buried Arch", 3,5,"WN","WN/E/SE/N"),
            new("Sunspire", 7,3,"NS","NS/EW/N/W"),
            new("The Last Well", 4,8,"SNEW","SN/WE/ES/NW"),

            // Volcanic Rift
            new("Ashen Bank", 5,2,"WE","W/E/WE/N"),
            new("Ember Ford", 7,8,"NE","NE/S/N/W"),
            new("Basalt Spine", 3,3,"SN","SN/E/NS/W"),
            new("Cinder Bend", 5,7,"WW","W/WE/N/S"),
            new("Split Fault", 8,2,"NW","NW/SE/N/E"),
            new("Molten Stair", 4,4,"SE","SE/S/NW/W"),
            new("Black Glass", 3,5,"EE","E/W/E/NS"),
            new("Lava Delta", 7,3,"ES","ES/W/N/SE"),
            new("Scorched Span", 4,8,"SW","SW/N/EW/S"),
            new("Firebreak", 6,4,"NS","NS/NE/W/S"),
            new("Caldera Rim", 2,7,"WN","WN/SW/E/N"),
            new("Rift of Flame", 8,6,"NESW","EW/NS/WNES/SE"),

            // Forgotten Kingdom
            new("City Limits", 5,7,"NW","NW/E/N/S"),
            new("Market Square", 8,2,"ES","ES/N/W/E"),
            new("Broken Aqueduct", 4,4,"WN","WN/S/E/W"),
            new("Old Gardens", 3,5,"SN","SN/W/NE/E"),
            new("Temple Row", 7,3,"NE","NE/W/NS/E"),
            new("Castle Ward", 4,8,"EW","EW/NS/W/S"),
            new("Silent Abbey", 6,4,"SS","S/SE/S/W"),
            new("Merchant Lane", 2,7,"WE","WE/NE/S/W"),
            new("Shattered Halls", 8,6,"EN","EN/W/S/NW"),
            new("Palace Steps", 5,2,"NN","N/NW/E/S"),
            new("Crown Court", 7,8,"SW","SW/EN/W/NS"),
            new("Empty Throne", 3,3,"WSNE","WE/SN/ESWN/NW"),

            // Eternal Darkness
            new("Twilight Verge", 3,5,"SN","SN/WE/S/E"),
            new("Violet Shards", 7,3,"EW","EW/N/ES/W"),
            new("Hollow Stars", 4,8,"NN","N/NS/WE/S"),
            new("Silent Crossing", 6,4,"WE","WE/E/S/NW"),
            new("Abyssal Steps", 2,7,"SS","S/EW/NS/N"),
            new("Nightfall", 8,6,"NW","NW/SE/WE/S"),
            new("Broken Halo", 5,2,"ES","ES/WN/NS/E"),
            new("Void Garden", 7,8,"WN","WN/SE/NS/W"),
            new("Fading Light", 3,3,"NE","NE/SW/WE/N"),
            new("Starless Path", 5,7,"SE","SE/NW/SN/E"),
            new("Shadow Crown", 8,2,"WS","WS/NE/ES/WN"),
            new("The Final Dawn", 4,4,"NEWS","NEWS/WSEN/SENW/ENWS"),
        };
    }
}
