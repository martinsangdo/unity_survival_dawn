using UnityEngine;
namespace Torchlight
{
    public abstract class UnitController : MonoBehaviour
    {
        protected GameManager g;
        protected SpriteRenderer view;
        protected float cooldown;
        public float hp;
        public float MaxHealth { get; private set; }
        public int life;
        public Vector2 P => transform.position;
        Sprite[][] clips;
        string role;
        int row, request, swing;
        float elapsed, rate;
        bool attacking, contacted;
        public void Init(GameManager game, string icon, Vector2 pos, float health)
        {
            life++; g = game; hp = MaxHealth = health; cooldown = 0;
            transform.position = pos; transform.rotation = Quaternion.identity;
            role = icon; clips = CharacterArt.Get(icon);
            view = GetComponent<SpriteRenderer>(); view.color = Color.white;
            view.flipX = false; view.sprite = clips[0][0];
            row = request = swing = 0; elapsed = 0; attacking = contacted = false;
        }
        public void Hurt(float amount)
        {
            if (!gameObject.activeSelf) return;
            g.Number(P, amount); hp -= amount;
            if (hp > 0) return;
            if (this is EnemyController) { g.gold += 2; g.hud.Gain(P, 2, true); }
            g.Removed(this);
            g.Finish(P, false, transform.localScale.x);
            gameObject.SetActive(false);
        }
        protected void Face(Vector2 delta)
        {
            if (Mathf.Abs(delta.x) > .001f) view.flipX = delta.x < 0;
        }
        protected void Walk(Vector2 dest, float speed, float dt)
        {
            Vector2 next = g.board.Step(P, dest);
            if ((next - P).sqrMagnitude < .000001f) return;
            Face(next - P);
            transform.position = Vector2.MoveTowards(P, next, speed * dt);
            Pose(1, 10 * speed / 2);
        }
        protected void Pose(int clip, float fps) { request = clip; rate = fps; }

        // A hit is committed only while a target is still in reach. Recovery can finish
        // after a kill, but chasing a new target interrupts the old swing.
        protected bool Strike(Vector2 delta, float interval)
        {
            Face(delta);
            if (!attacking)
            {
                if (cooldown > 0) return false;
                float angle = Mathf.Atan2(delta.y, Mathf.Abs(delta.x)) * Mathf.Rad2Deg;
                int direction = angle > 45 ? 2 : angle < -45 ? 1 : 0;
                if (role == "archer") row = 4 - Mathf.RoundToInt(angle / 45);
                else if (role == "knight") row = 2 + direction * 2 + (swing++ % 2);
                else row = role == "sapper" ? 2 : 2 + direction;
                elapsed = 0; attacking = true; contacted = false;
                rate = role == "archer" ? 12 : 14;
            }
            request = row;
            int contact = role == "sapper" ? 7 : role == "archer" ? 4 : 3;
            if (contacted || elapsed * rate < contact) return false;
            contacted = true;
            cooldown = interval - contact / rate;
            return true;
        }
        public void Tick(float dt)
        {
            elapsed += dt;
            if (attacking && contacted && elapsed * rate >= clips[row].Length) attacking = false;
            request = 0;
            if (!attacking) rate = 7;
            Act(dt);
            if (!gameObject.activeSelf) return;
            if (attacking && request == 0 && contacted) request = row;
            if (request != row)
            {
                attacking = false; row = request; elapsed = 0;
                if (row == 0) rate = 7;
            }
            var sequence = clips[row];
            int frame = (int)(elapsed * rate);
            view.sprite = sequence[attacking ? Mathf.Min(frame, sequence.Length - 1) : frame % sequence.Length];
            view.sortingOrder = 200 - Mathf.RoundToInt(P.y * 10);
            AfterPose(frame);
        }
        protected virtual void AfterPose(int frame) { }
        protected abstract void Act(float dt);
    }
}
