#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Torchlight
{
    public partial class AdManager
    {
#if UNITY_IOS
        static string UnitId => Debug.isDebugBuild
            ? "ca-app-pub-3940256099942544/1712485313"
            : AdManager.IosRewardedUnit;
#else
        static string UnitId => Debug.isDebugBuild
            ? "ca-app-pub-3940256099942544/5224354917"
            : "ca-app-pub-8762959223087619/7167509031";
#endif
        RewardedAd ready, showing;
        bool initialized, busy;
        float expires;
        System.Threading.SynchronizationContext unity;

        void Awake() => unity = System.Threading.SynchronizationContext.Current;
        void Main(System.Action action) => unity.Post(_ => { if (this) action(); }, null);

        void Start() => RequestConsent();

        void RequestConsent()
        {
            busy = true;
            ConsentInformation.Update(new ConsentRequestParameters(), error => Main(() =>
            {
                if (error != null) ConsentFinished(error);
                else ConsentForm.LoadAndShowConsentFormIfRequired(e => Main(() => ConsentFinished(e)));
            }));
        }

        void ConsentFinished(FormError error)
        {
            PrivacyRequired = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            if (error != null) Debug.LogWarning(error.Message);
            busy = false;
            if (!ConsentInformation.CanRequestAds()) return;
            if (initialized) { Load(); return; }
            busy = true;
            MobileAds.Initialize(_ => Main(() =>
            {
                initialized = true;
                busy = false;
                Load();
            }));
        }

        public bool Busy => busy || showing != null;
        public bool PrivacyRequired { get; private set; }
        public void Privacy()
        {
            if (busy || showing != null) return;
            busy = true;
            ready?.Destroy();
            ready = null;
            ConsentForm.ShowPrivacyOptionsForm(e => Main(() => ConsentFinished(e)));
        }

        void Load()
        {
            if (busy || showing != null || !initialized || !ConsentInformation.CanRequestAds()) return;
            busy = true;
            var request = new AdRequest();
#if UNITY_IOS
            request.Extras.Add("npa", "1");
#endif
            RewardedAd.Load(UnitId, request, (ad, error) => unity.Post(_ =>
            {
                if (!this) { ad?.Destroy(); return; }
                busy = false;
                if (error != null || ad == null)
                {
                    ad?.Destroy();
                    Debug.LogWarning($"Rewarded ad unavailable: {error}");
                    return;
                }
                ready = ad;
                expires = Time.realtimeSinceStartup + 3300;
            }, null));
        }

        bool Available => ready != null && Time.realtimeSinceStartup < expires && ready.CanShowAd();

        void Play(System.Action earned)
        {
            if (busy || showing != null) return;
            if (!Available)
            {
                ready?.Destroy();
                ready = null;
                if (initialized && ConsentInformation.CanRequestAds()) Load();
                else RequestConsent();
                return;
            }

            var ad = showing = ready;
            ready = null;
            void Finish()
            {
                if (showing != ad) return;
                showing = null;
                ad.Destroy();
                Load();
            }
            ad.OnAdFullScreenContentClosed += () => Main(Finish);
            ad.OnAdFullScreenContentFailed += error => Main(() =>
            {
                Debug.LogWarning(error);
                Finish();
            });
            // Close and reward can arrive in either order. GameManager validates the win.
            ad.Show(_ => Main(earned));
        }

        void OnDestroy()
        {
            ready?.Destroy();
            showing?.Destroy();
        }
    }
}
#endif
