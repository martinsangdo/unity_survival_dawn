using UnityEngine;
namespace Torchlight
{
    public class Effect : MonoBehaviour
    {
        public UnitController target;
        public Vector2 origin;
        public float pierceRange;
        [System.NonSerialized] public Sprite[][] sequence;
        public int life;
        public float time, damage, sequenceFps;
        public void Tick(GameManager g, float dt)
        {
            time -= dt;
            if (sequence != null)
            {
                int width = sequence[0].Length;
                int frame = Mathf.Clamp(sequence.Length * width - Mathf.CeilToInt(time * sequenceFps), 0, sequence.Length * width - 1);
                GetComponent<SpriteRenderer>().sprite = sequence[frame / width][frame % width];
            }
            else if (target)
            {
                if (target.life != life || !target.gameObject.activeSelf) time = 0;
                else
                {
                    Vector2 delta = target.P - (Vector2)transform.position;
                    transform.right = delta.normalized;
                    if (delta.magnitude <= dt * 10)
                    {
                        if (target is EnemyController hit && g.perk == 2) hit.burn = 2;
                        if (pierceRange > 0)
                        {
                            Vector2 line = target.P - origin;
                            Vector2 axis = line.normalized;
                            foreach (var other in g.enemies.items)
                            {
                                if (other == target || !other.gameObject.activeSelf) continue;
                                Vector2 offset = other.P - origin;
                                float along = Vector2.Dot(offset, axis);
                                if (along < line.magnitude || along > pierceRange || (offset - axis * along).sqrMagnitude > .36f) continue;
                                if (g.perk == 2) other.burn = 2;
                                other.Hurt(damage * .7f);
                            }
                        }
                        target.Hurt(damage); time = 0;
                    }
                    else transform.position += transform.right * dt * 10;
                }
            }
            else transform.position += Vector3.up * dt;
            if (time <= 0) gameObject.SetActive(false);
        }
    }
}
