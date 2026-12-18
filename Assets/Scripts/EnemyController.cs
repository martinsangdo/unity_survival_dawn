using UnityEngine;
namespace Torchlight
{
    public class EnemyController : UnitController
    {
        const float BowRange = 3.5f;
        public int type;
        public float burn;
        protected override void Act(float dt)
        {
            if (burn > 0)
            {
                burn -= dt; hp -= 8 * dt;
                if (hp <= 0) { Hurt(0); return; }
            }
            bool boss = g.IsBoss(this);
            view.color = burn > 0 ? new Color(1, .45f, .15f) : boss ? g.Boss.Tint : Color.white;
            if (g.stun > 0) return;
            cooldown -= dt;
            if (boss)
            {
                g.Boss.Tick(dt);
                if (g.Boss.Casting) { Face(g.Boss.Center - P); return; }
                if (g.Boss.Sprint > 0 && P.magnitude > .8f) { Walk(Vector2.zero, 4, dt); return; }
            }
            if (!boss && role == "shaman" && Support(g.enemies.items, 14)) return;
            bool barrel = role == "barrel", brute = role == "brute";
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
            if (type != 2 && !barrel)
            {
                float range = UsesBow ? BowRange : type == 1 ? 6 : 2;
                foreach (var u in g.allies)
                {
                    if (!u.gameObject.activeSelf) continue;
                    float d = Vector2.Distance(P, u.P);
                    if (type == 1 && u is CombatUnit && (victim is PawnGatherer || d > 1)) continue;
                    if (d >= range && !(type == 1 && u is PawnGatherer && victim is CombatUnit && d < 6)) continue;
                    victim = u; range = d; goal = u.P;
                }
            }
            if (Vector2.Distance(P, goal) > (UsesBow && victim ? BowRange : .8f))
            {
                float speed = barrel ? 2.6f : brute ? .78f : type == 1 ? 2.05f : type == 2 ? 1.5f : 1.12f;
                Walk(goal, boss ? 1.65f : speed, dt);
                return;
            }
            if (!Strike(goal - P, brute ? 2 : 1.4f)) return;
            if (type == 2 || barrel) g.audioPlayer.Play(Cue.Explosion);
            else if (!UsesBow || !victim) g.audioPlayer.Play(Cue.Sword);
            float multiplier = g.perk == 3 ? .5f : 1;
            if (brute)
            {
                AreaDamage(2.2f, 24 * multiplier);
                if (target && !victim) target.hp -= 28;
                else if (!victim) g.fuel -= 9;
                return;
            }
            if (victim)
            {
                if (UsesBow) g.Shoot(P, victim, 9 * multiplier);
                else
                {
                    float damage = victim is CombatUnit c && !c.bow && c.role != "healer" ? 5 : 10;
                    victim.Hurt(multiplier * damage);
                }
            }
            else if (target) target.hp -= type == 2 ? 60 : 12;
            else g.fuel -= barrel ? 16 : type == 2 ? 20 : 4;
            if (type != 2 && !barrel) return;
            AreaDamage(barrel ? 2.6f : 2, barrel ? 28 * multiplier : 20);
            g.Removed(this); g.Finish(P, true, transform.localScale.x); gameObject.SetActive(false);
        }
        void AreaDamage(float radius, float damage)
        {
            foreach (var u in g.allies)
                if (u.gameObject.activeSelf && Vector2.Distance(P, u.P) < radius) u.Hurt(damage);
        }
    }
}
