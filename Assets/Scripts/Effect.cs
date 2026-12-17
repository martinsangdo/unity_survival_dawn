using UnityEngine;
namespace Torchlight
{
    public class Effect : MonoBehaviour
    {
        public EnemyController target;
        [System.NonSerialized] public Sprite[][] sequence;
        public int life;
        public float time, damage;
        public void Tick(GameManager g, float dt)
        {
            time -= dt;
            if (sequence != null)
            {
                int width = sequence[0].Length;
                int frame = Mathf.Clamp(sequence.Length * width - Mathf.CeilToInt(time * 14), 0, sequence.Length * width - 1);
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
                        if (g.perk == 2) target.burn = 2;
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
