using UnityEngine;
namespace Torchlight
{
    public class EnemyWaveSpawner
    {
        float next;
        bool siege;
        public void Reset() { next = 6; siege = false; }
        public void Tick(GameManager g, float dt)
        {
            next -= dt;
            var n = g.night;
            bool special = n.finale && !siege && g.remaining <= 35;
            if (!special && next > 0) return;
            siege |= special; next = n.interval;
            int count = special ? 10 : n.burst;
            int edge = n.size / 2 - 1;
            for (int i = 0; i < count && g.Count < 30; i++)
            {
                var e = g.enemies.Take(); if (!e) return;
                int side = special ? i % 4 : Random.Range(0, 4);
                Vector2 pos = new Vector2(edge, Random.Range(-edge, edge + 1));
                pos = Quaternion.Euler(0, 0, 90 * side) * pos;
                if (!g.board.Open(pos)) pos = new Vector2(edge, 0);
                if (special && n.river) pos = new Vector2(i % 2 == 0 ? edge : -edge, g.board.CrossingRow(i % 4 < 2));
                e.type = special && n.cliffs ? 2 : Random.Range(0, n.types);
                bool boss = special && i == 0;
                e.Init(g, e.type == 0 ? "goblin" : e.type == 1 ? "scout" : "sapper", pos, (boss ? 180 : 32) + g.number * .45f);
                e.transform.localScale = Vector3.one * (boss ? 1.65f : 1);
                e.burn = 0;
            }
        }
    }
}
