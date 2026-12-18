using UnityEngine;
namespace Torchlight
{
    using UnityEngine.Events;
    public partial class AdManager : MonoBehaviour
    {
        public const string IosRewardedUnit = "ca-app-pub-8762959223087619/8904417480";
        public static readonly string PrivacyPolicyUrl = "https://www.freeprivacypolicy.com/live/0dbb6ea7-6fa5-4f44-b4f2-c07a2d98c761";

        public UnityEvent flare = new(), caravan = new(), revive = new(), interstitial = new();
        public static bool IsRewardMilestone(int level) => level > 0 && level % 6 == 0;

        public void ShowRewarded_ScoutFlare() => flare.Invoke();
        public void ShowRewarded_RescueCaravan() => caravan.Invoke();
        public void ShowRewarded_FirstLight() => revive.Invoke();
#if UNITY_EDITOR
        public System.Action<System.Action> SimulateAd;
#endif
        public bool RequiresAd(int level)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            return IsRewardMilestone(level);
#elif UNITY_EDITOR
            return SimulateAd != null && IsRewardMilestone(level);
#else
            return false;
#endif
        }

        public string OfferLabel
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                if (showing != null) return "Ad in progress";
                if (busy) return "Loading ad…";
                if (ready == null || Time.realtimeSinceStartup >= expires) return "Ad unavailable • Retry";
#endif
                return "Watch ad to double embers";
            }
        }

        public void ShowRewarded_DoubleEmbers()
        {
            var game = GetComponent<GameManager>();
            if (game.state != GameManager.State.Victory || game.doubled) return;
            int attempt = game.Attempt;
            void Grant() => game.DoubleEmbers(attempt);
            if (!RequiresAd(game.number)) { Grant(); return; }
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Play(Grant);
#elif UNITY_EDITOR
            SimulateAd(Grant);
#endif
        }
        public void ShowInterstitial_GameOver() => interstitial.Invoke();
    }
}
