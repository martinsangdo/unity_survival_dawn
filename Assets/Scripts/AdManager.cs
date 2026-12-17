using UnityEngine;
namespace Torchlight
{
    using UnityEngine.Events;
    public class AdManager : MonoBehaviour
    {
        public UnityEvent flare = new(), caravan = new(), revive = new(), reward = new(), interstitial = new();
        public void ShowRewarded_ScoutFlare() => flare.Invoke();
        public void ShowRewarded_RescueCaravan() => caravan.Invoke();
        public void ShowRewarded_FirstLight() => revive.Invoke();
        public void ShowRewarded_DoubleEmbers() => reward.Invoke();
        public void ShowInterstitial_GameOver() => interstitial.Invoke();
    }
}
