using UnityEngine;
namespace Torchlight
{
    public class TorchBeacon : LightPulse
    {
        public float hp;
        public void Tick(float dt)
        {
            if (hp > 0) { Set(radius); return; }
            Set(Mathf.Max(0, radius - dt * 6));
            if (radius == 0) gameObject.SetActive(false);
        }
    }
}
