using UnityEngine;
namespace Torchlight
{
    public class PawnGatherer : UnitController
    {
        public SpriteRenderer tree, order, load;
        public int cargo;
        protected override void AfterPose(int frame)
        {
            if (cargo <= 0) return;
            float lift = frame % 3 == 1 ? .34f : .38f;
            load.transform.localPosition = Vector3.up * lift;
        }
        protected override void Act(float dt)
        {

            if (cargo > 0)
            {
                Walk(Vector2.zero, 2.25f, dt);
                Pose(5, 11);
                if (P.magnitude < .65f)
                {
                    g.audioPlayer.Play(Cue.Delivery);
                    g.hud.Gain(P, cargo, false); g.wood += cargo; cargo = 0; load.enabled = false; Pose(0, 7);
                }
                return;
            }
            if (!tree || !tree.enabled)
            {
                cooldown = 0; tree = order; order = null;
                if (!tree || !tree.enabled) tree = g.ClosestTree(P);
                if (!tree) return;
            }
            Vector2 dest = tree.transform.position;
            if (Vector2.Distance(P, dest) > .6f) { Walk(dest, 2.25f, dt); return; }
            float speed = 1 + g.Level(1) * g.data.chopBonus + (g.perk == 1 ? 1 : 0);
            // One contact halfway through each six-frame swing at 12 base fps.
            int swing = Mathf.FloorToInt(cooldown * speed * 2 + .5f);
            cooldown += dt;
            if (Mathf.FloorToInt(cooldown * speed * 2 + .5f) > swing) g.audioPlayer.Play(Cue.Chop);
            Face(dest - P);
            Pose(2, 12 * speed);
            if (cooldown * speed < 3) return;
            tree.enabled = false; tree = null;
            cargo = 8 + g.Level(1) * g.data.carryBonus; load.enabled = true; Pose(5, 11);
        }
    }
}
