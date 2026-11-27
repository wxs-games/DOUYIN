using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Header("Douyin Rewarded Video")]
        [Tooltip("Use real rewarded videos in the Douyin WebGL build. Unity Play Mode always uses the local demo.")]
        [SerializeField] private bool useDouyinRewardedAds;
        [Tooltip("Rewarded video adUnitId from the same Douyin app configured in TTSDK Build Tool.")]
        [SerializeField] private string douyinRewardedAdUnitId = "";

        private RewardAd failedDouyinAd;
        private bool douyinAdShowing;
        private bool DouyinAdFailed => failedDouyinAd != RewardAd.None;
        private float douyinAdLoadTimeLeft;

#if UNITY_WEBGL && !UNITY_EDITOR
        private TTRewardedVideoAd douyinAd;
        private bool douyinSdkReady;
        private int douyinAdRequest;
#endif

        private bool UseLiveAds => useDouyinRewardedAds && !Application.isEditor;

        private void StartDouyinAd()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(douyinRewardedAdUnitId))
            {
                FailDouyinAd("No rewarded ad unit ID configured.");
                return;
            }

            int request = ++douyinAdRequest;
            douyinAdLoadTimeLeft = 15f;
            try
            {
                if (douyinSdkReady)
                {
                    LoadDouyinAd(request);
                    return;
                }

                TT.InitSDK((code, environment) =>
                {
                    if (request != douyinAdRequest || rewardAd == RewardAd.None)
                        return;

                    if (code != 0)
                    {
                        FailDouyinAd($"TTSDK initialization callback returned {code}.");
                        return;
                    }

                    douyinSdkReady = true;
                    LoadDouyinAd(request);
                });
            }
            catch (System.Exception exception)
            {
                FailDouyinAd(exception.Message);
            }
#else
            FailDouyinAd("Real ads require the Douyin Unity WebGL player.");
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void LoadDouyinAd(int request)
        {
            try
            {
                var ad = TT.CreateRewardedVideoAd(new CreateRewardedVideoAdParam
                {
                    AdUnitId = douyinRewardedAdUnitId.Trim()
                });
                if (ad == null)
                {
                    FailDouyinAd("TTSDK did not create a rewarded ad.");
                    return;
                }

                douyinAd = ad;
                bool showRequested = false;
                ad.OnLoad += () =>
                {
                    if (request != douyinAdRequest || showRequested)
                        return;

                    showRequested = true;
                    douyinAdLoadTimeLeft = 0f;
                    douyinAdShowing = true;
                    try
                    {
                        ad.Show();
                    }
                    catch (System.Exception exception)
                    {
                        FailDouyinAd(exception.Message);
                    }
                };
                ad.OnError += (code, message) =>
                {
                    if (request == douyinAdRequest)
                        FailDouyinAd($"TTSDK rewarded ad error {code}: {message}");
                };
                ad.OnClose += (ended, count) =>
                {
                    if (request != douyinAdRequest)
                        return;

                    FinishDouyinAd(ended);
                };
                ad.Load();
            }
            catch (System.Exception exception)
            {
                FailDouyinAd(exception.Message);
            }
        }
#endif

        private void AdvanceDouyinAd(float delta)
        {
            if (douyinAdLoadTimeLeft <= 0f)
                return;

            douyinAdLoadTimeLeft -= delta;
            if (douyinAdLoadTimeLeft <= 0f)
                FailDouyinAd("TTSDK rewarded ad timed out.");
        }

        private void FailDouyinAd(string detail)
        {
            Debug.LogWarning($"Douyin rewarded video: {detail}", this);
            failedDouyinAd = rewardAd;
            CancelDouyinAd();
        }

        private void RetryDouyinAd()
        {
            RewardAd placement = failedDouyinAd;
            DismissDouyinAdError();
            if (placement != RewardAd.None)
                OpenAd(placement);
        }

        private void DismissDouyinAdError()
        {
            failedDouyinAd = RewardAd.None;
        }

        private void FinishDouyinAd(bool fullyWatched)
        {
            if (fullyWatched)
                GrantAdReward();
            else
                CancelAd();

            ReleaseDouyinAd();
        }

        private void CancelDouyinAd()
        {
            CancelAd();
            ReleaseDouyinAd();
        }

        private void ReleaseDouyinAd()
        {
            douyinAdLoadTimeLeft = 0f;
            douyinAdShowing = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            douyinAdRequest++;
            var ad = douyinAd;
            douyinAd = null;
            try
            {
                ad?.Destroy();
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"TTSDK could not release the rewarded video: {exception.Message}", this);
            }
#endif
        }
    }
}
