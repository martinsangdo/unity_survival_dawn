using UnityEngine;
namespace Torchlight
{
    public abstract class UnitController : MonoBehaviour
    {
        protected GameManager g;
        protected SpriteRenderer view;
        protected float cooldown;
        public float hp, slow;
        public float MaxHealth { get; private set; }
        public int life;
        public Vector2 P => transform.position;
        Sprite[][] clips;
        CharacterArt.BossSprites bossArt;
        int verticalFacing; // 1 north, -1 south, 0 side
        public void SetBossArt(CharacterArt.BossSprites frames)
        {
            bossArt = frames;
            view.sprite = frames.side[0, 0];
        }
        public string role { get; private set; }
        int row, request, swing;
        float elapsed, rate, stepDistance;
        bool attacking, contacted;
        public void Init(GameManager game, string icon, Vector2 pos, float health)
        {
            stepDistance = 0;
            life++; slow = 0; g = game; hp = MaxHealth = health; cooldown = 0;
            transform.position = pos; transform.rotation = Quaternion.identity;
            bossArt = null; verticalFacing = 0;
            role = icon; clips = CharacterArt.Get(icon);
            view = GetComponent<SpriteRenderer>(); view.color = Color.white;
            view.flipX = false; view.sprite = clips[0][0];
            row = request = swing = 0; elapsed = 0; attacking = contacted = false;
        }
        public void Hurt(float amount)
        {
            if (!gameObject.activeSelf) return;
            if (g.IsBoss(this)) { if (g.Boss.Shield > 0) amount *= .25f; }
            else if (role == "armored") amount *= .6f;
            if (!(this is EnemyController) && role != "guardian")
                foreach (var ally in g.allies)
                    if (ally.gameObject.activeSelf && ally.role == "guardian" && (ally.P - P).sqrMagnitude <= 6.25f)
                    {
                        float blocked = Mathf.Min(ally.hp, amount * .5f);
                        ally.Hurt(blocked); amount -= blocked;
                        break;
                    }
            g.Number(P, amount); hp -= amount;
            if (hp > 0) return;
            if (this is EnemyController) { g.gold += 2; g.hud.Gain(P, 2, true); }
            g.Removed(this);
            g.Finish(P, false, transform.localScale.x, bossArt?.death);
            gameObject.SetActive(false);
        }
        protected bool Support(UnitController[] team, float amount)
        {
            UnitController patient = null;
            foreach (var u in team)
            {
                if (u == this || !u.gameObject.activeSelf || u.hp >= u.MaxHealth || (u.P - P).sqrMagnitude > 16) continue;
                if (!patient || u.hp / u.MaxHealth < patient.hp / patient.MaxHealth) patient = u;
            }
            if (!patient) return false;
            if (Strike(patient.P - P, 1.6f)) g.Heal(patient, amount);
            return true;
        }
        protected void Face(Vector2 delta)
        {
            if (bossArt != null && delta.sqrMagnitude > .000001f)
            {
                verticalFacing = Mathf.Abs(delta.y) > Mathf.Abs(delta.x) ? (delta.y > 0 ? 1 : -1) : 0;
                view.flipX = verticalFacing == 0 && delta.x < 0;
                return;
            }
            if (Mathf.Abs(delta.x) > .001f) view.flipX = delta.x < 0;
        }
        protected void Walk(Vector2 dest, float speed, float dt)
        {
            Vector2 next = g.board.Step(P, dest);
            if ((next - P).sqrMagnitude < .000001f) return;
            Face(next - P);
            Vector2 from = P;
            transform.position = Vector2.MoveTowards(from, next, speed * dt * (slow > 0 ? .5f : 1));
            stepDistance += Vector2.Distance(from, P);
            if (stepDistance >= .6f)
            {
                stepDistance %= .6f;
                g.audioPlayer.Play(Cue.Step);
            }
            Pose(1, 10 * speed / 2);
        }
        protected void Pose(int clip, float fps) { request = clip; rate = fps; }

        protected bool UsesBow => role == "archer" || role == "ranger" || role == "marksman";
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
                if (UsesBow) row = 4 - Mathf.RoundToInt(angle / 45);
                else if (role == "knight" || role == "guardian" || role == "armored") row = 2 + direction * 2 + (swing++ % 2);
                else row = clips.Length == 3 ? 2 : 2 + direction;
                elapsed = 0; attacking = true; contacted = false;
                rate = UsesBow ? 12 : 14;
            }
            request = row;
            int contact = role == "sapper" || role == "barrel" ? 7 : UsesBow ? 4 : 3;
            if (contacted || elapsed * rate < contact) return false;
            contacted = true;
            cooldown = interval - contact / rate;
            return true;
        }
        public void Tick(float dt)
        {
            slow = Mathf.Max(0, slow - dt);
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
            // Preserve the original role's windup, hit frame and recovery. Only
            // the visible pose changes, including during an interrupted swing.
            if (bossArt != null)
            {
                var boss = g.Boss;
                int action = boss.Casting ? 3 : Mathf.Min(row, 2);
                int pose = frame % 4;
                if (boss.Casting) pose = Mathf.Clamp((int)(boss.CastProgress * 4), 0, 3);
                else if (action == 2)
                {
                    int impact = UsesBow ? 4 : 3;
                    pose = frame < impact ? frame * 2 / impact : frame == impact ? 2 : 3;
                }
                if (verticalFacing == 0) view.sprite = bossArt.side[action, pose];
                else
                {
                    int facingRow = verticalFacing > 0 ? 0 : 1;
                    if (action >= 2) facingRow += 2;
                    view.sprite = bossArt.vertical[facingRow, action == 0 ? 0 : pose];
                }
            }
            view.sortingOrder = 200 - Mathf.RoundToInt(P.y * 10);
            AfterPose(frame);
        }
        protected virtual void AfterPose(int frame) { }
        protected abstract void Act(float dt);
    }
}
