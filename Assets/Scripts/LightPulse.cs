using UnityEngine;
namespace Torchlight
{
    public class LightPulse : MonoBehaviour
    {
        SpriteMask mask;
        SpriteRenderer view;
        Sprite[] frames;
        public float radius;
        public void Init(Sprite sprite)
        {
            view = GetComponent<SpriteRenderer>();
            frames = this is TorchBeacon ? Art.Torches : Art.Flames;
            mask = new GameObject("Light").AddComponent<SpriteMask>();
            mask.transform.SetParent(transform, false);
            mask.sprite = sprite;
            mask.alphaCutoff = .5f;
        }
        public void Set(float r)
        {
            view.sprite = frames[(int)(Time.time * 9) % frames.Length];
            radius = r;
            mask.transform.localScale = Vector3.one * (2 * r * (1 + .012f * Mathf.Sin(Time.time * 8)));
        }
        public bool Contains(Vector2 p) => radius > 0 && (p - (Vector2)transform.position).sqrMagnitude <= radius * radius;
    }
}
