using UnityEngine;
namespace Torchlight
{
    public class EnemyController : UnitController
    {
        public int type;
        public float burn;
        protected override void Act(float dt)
        {
            if (burn > 0)
            {
                burn -= dt; hp -= 8 * dt;
                if (hp <= 0) { Hurt(0); return; }
            }
            view.color = burn > 0 ? new Color(1, .45f, .15f) : Color.white;
            if (g.stun > 0) return;
            cooldown -= dt;
            Vector2 goal = Vector2.zero;
            float distance = P.magnitude;
            TorchBeacon target = null;
            foreach (var b in g.lights.items)
            {
                if (!b.gameObject.activeSelf || b.hp <= 0) continue;
                float d = Vector2.Distance(P, b.transform.position);
                if (d < distance || (type == 2 && !target && d < 7))
                {
                    distance = d; target = b; goal = b.transform.position;
                }
            }
            UnitController victim = null;
            if (type != 2)
            {
                float range = type == 1 ? 6 : 2;
                foreach (var u in g.allies)
                {
                    if (!u.gameObject.activeSelf) continue;
                    float d = Vector2.Distance(P, u.P);
                    if (type == 1 && u is CombatUnit && (victim is PawnGatherer || d > 1)) continue;
                    if (d >= range && !(type == 1 && u is PawnGatherer && victim is CombatUnit && d < 6)) continue;
                    victim = u; range = d; goal = u.P;
                }
            }
            if (Vector2.Distance(P, goal) > .8f) { Walk(goal, type == 1 ? 2.05f : type == 2 ? 1.5f : 1.12f, dt); return; }
            if (!Strike(goal - P, 1.4f)) return;
            if (victim)
            {
                float damage = victim is CombatUnit c && !c.bow ? 5 : 10;
                victim.Hurt(g.perk == 3 ? damage * .5f : damage);
            }
            else if (target) target.hp -= type == 2 ? 60 : 12;
            else g.fuel -= type == 2 ? 20 : 4;
            if (type != 2) return;
            foreach (var u in g.allies) if (u.gameObject.activeSelf && Vector2.Distance(P, u.P) < 2) u.Hurt(20);
            g.Removed(this); g.Finish(P, true, transform.localScale.x); gameObject.SetActive(false);
        }
    }
}
