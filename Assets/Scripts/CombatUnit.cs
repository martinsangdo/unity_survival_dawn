using UnityEngine;
namespace Torchlight
{
    public class CombatUnit : UnitController
    {
        public bool bow;
        public float Range => bow ? 4.8f + g.Level(3) * g.data.rangeBonus : 2.5f;
        public const float Reach = .95f;
        public Vector2 post;
        public bool Moving { get; private set; }
        public void Assign(Vector2 p, bool ordered = true) { post = p; Moving = ordered; }
        protected override void Act(float dt)
        {
            cooldown -= dt;
            // A beacon may be beyond the camp radius. Only abandon it if its light expires.
            if (bow && !g.PermanentLight(post)) Assign(Vector2.ClampMagnitude(post, g.fire.radius * .75f));
            Vector2 home = post;
            if (Moving && Vector2.Distance(P, home) > .05f) { Walk(home, 2, dt); return; }
            Moving = false;
            var enemy = g.NearestEnemy(P, Range);
            if (!enemy || (bow && !g.Lit(P)))
            {
                Walk(home, 2, dt); return;
            }
            if (!bow && Vector2.Distance(P, enemy.P) > Reach) { Walk(enemy.P, 2.7f, dt); return; }
            if (!Strike(enemy.P - P, bow ? 1.1f : .75f)) return;
            if (bow) g.Shoot(P, enemy, 15 + g.Level(3) * g.data.arrowDamage);
            else enemy.Hurt(22 + g.Level(4) * g.data.swordDamage);
        }
    }
}
