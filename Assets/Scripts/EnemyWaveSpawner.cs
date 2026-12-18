using UnityEngine;
namespace Torchlight
{
    public class EnemyWaveSpawner
    {
        static readonly string[] roles = { "goblin", "scout", "sapper", "marksman", "armored", "barrel", "shaman", "brute" };
        static readonly int[] health = { 32, 32, 32, 35, 120, 55, 50, 200 };
        static readonly int[] introductions = { 13, 25, 49, 73, 85 };
        float next;
        bool siege;
        int wave;
        public void Reset() { wave = 0; next = 6; siege = false; }
        public void Tick(GameManager g, float dt)
        {
            next -= dt;
            var n = g.night;
            bool special = n.finale && !siege && g.remaining <= BossFight.Arrival;
            if (!special && next > 0) return;
            siege |= special; next = n.interval;
            int count = special ? 10 : n.burst;
            int edge = n.size / 2 - 1;
            var sequence = g.Plan.waves;
            string sides = special ? "ENWS" : sequence[wave % sequence.Length];
            int available = 0;
            while (available < introductions.Length && g.number >= introductions[available]) available++;
            // Alternate specialist and standard waves. Siege waves have their own roster.
            bool specialists = !special && available > 0 && wave % 2 == 0;
            int featured = specialists ? 2 + available - (wave / 2) % available : -1;
            if (!special) wave++;
            Vector2 leader = default;
            // A last-second hire can take the reserved slot. Promote a live enemy
            // without awarding a kill or exceeding the cap.
            if (special && g.Count >= 30)
            {
                foreach (var existing in g.enemies.items)
                    if (existing.gameObject.activeSelf)
                    {
                        g.SpawnBoss(existing, existing.P);
                        return;
                    }
            }
            // Reserve one slot on finale nights, including the smaller enemy pool.
            for (int i = 0; i < count && g.Count < 30; i++)
            {
                if (n.finale && !siege && (g.Count >= 29 || g.Active(g.enemies.items) >= g.enemies.items.Length - 1)) break;
                var e = g.enemies.Take(); if (!e) return;
                Vector2 pos = SpawnPoint(g.board, edge, sides[i % sides.Length]);
                if (special && n.river) pos = new Vector2(i % 2 == 0 ? edge : -edge, g.board.CrossingRow(i % 4 < 2));
                int type = special && n.cliffs ? 2 : Random.Range(0, n.types);
                if (specialists)
                {
                    if (i == 0) type = featured;
                    // Kingdom escorts travel together. Darkness mixes elite pairs.
                    if (i == (sides.Length < count ? sides.Length : 1) && g.number >= 97)
                    {
                        type = g.number >= 109 ? (featured == 4 ? 3 : 4) : (featured == 6 ? 4 : 6);
                        if (sides[i % sides.Length] == sides[0])
                        {
                            Vector2 side = NightPlan.Direction(sides[0]);
                            Vector2 step = new Vector2(-side.y, side.x);
                            Vector2 escort = leader + step;
                            if (escort.sqrMagnitude > 2 * edge * edge) escort = leader - step;
                            if (g.board.Open(escort)) pos = escort;
                        }
                    }
                }
                bool boss = special && i == 0;
                if (i == 0) leader = pos;
                if (boss) g.SpawnBoss(e, pos);
                else Spawn(e, g, type, pos);
            }
        }

        public static void Spawn(EnemyController e, GameManager g, int type, Vector2 pos)
        {
            e.type = type;
            e.Init(g, roles[type], pos, health[type] + g.number * .45f);
            e.transform.localScale = Vector3.one * (type == 7 ? 1.4f : 1);
            e.burn = 0;
        }

        static Vector2 SpawnPoint(Board board, int edge, char side)
        {
            Vector2 forward = NightPlan.Direction(side);
            Vector2 across = new Vector2(-forward.y, forward.x);
            int start = Random.Range(0, 2 * edge + 1);
            for (int i = 0; i <= 2 * edge; i++)
            {
                int offset = (start + i) % (2 * edge + 1) - edge;
                Vector2 point = forward * edge + across * offset;
                if (board.Open(point)) return point;
            }
            throw new System.InvalidOperationException("No open spawn on " + side);
        }
    }
}
