using System;
using System.Collections.Generic;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine.SceneManagement;

public class GoogleAdmobManager : MonoBehaviour
{
    string currentSceneName;
    public float adCounter = 0;
    private BannerView bannerView;
    private InterstitialAd interstitial;
    private RewardedAd rewardedAd;

    public static GoogleAdmobManager Instance;
    void Start()
    {
        if (Instance == null) Instance = this; else Destroy(this);
        //Google Mobile Ads SDK'y� ba�lat ve tamamland���nda HandleInitCompleteAction �a��r
        MobileAds.Initialize(HandleInitCompleteAction);
    }

    private void HandleInitCompleteAction(InitializationStatus initStatus)
    {
        Debug.Log("Google Mobile Ads ba�lat�ld�.");

        // Test cihazlar� ayarla
        List<string> deviceIds = new List<string>() { AdRequest.TestDeviceSimulator };
        RequestConfiguration requestConfiguration =
            new RequestConfiguration.Builder()
            .SetTagForChildDirectedTreatment(TagForChildDirectedTreatment.Unspecified)
            .SetTestDeviceIds(deviceIds)
            .build();
        MobileAds.SetRequestConfiguration(requestConfiguration);

        // Uygulama durumu dinleyicisini ekle
        AppStateEventNotifier.AppStateChanged += OnAppStateChanged;

        // Reklamlar� y�kle
        RequestBanner();
        RequestInterstitial();
        RequestRewarded();
    }

    private void OnAppStateChanged(AppState state)
    {
        Debug.Log("Uygulama durumu de�i�ti: " + state);
    }

    private void RequestBanner()
    {
        currentSceneName = SceneManager.GetActiveScene().name;
        if (currentSceneName != "AMainMenu")
        {
            string adUnitId = "";
            bannerView = new BannerView(adUnitId, AdSize.Banner, AdPosition.Top);
            AdRequest request = new AdRequest.Builder().Build();
            bannerView.LoadAd(request);
        }
    }

    private void RequestInterstitial()
    {
        string adUnitId = "";

        interstitial = new InterstitialAd(adUnitId);

        // EVENT BAĞLA
        interstitial.OnAdClosed += HandleOnAdClosed;

        AdRequest request = new AdRequest.Builder().Build();
        interstitial.LoadAd(request);
    }


    public void DisplayInterstitialAd()
    {
        if (interstitial != null && interstitial.IsLoaded())
        {
            interstitial.Show();
        }
        else
        {
            Debug.Log("Interstitial hazır değil.");
        }
    }


    public void HandleOnAdClosed(object sender, EventArgs args)
    {
        interstitial.Destroy();
        RequestInterstitial(); // YENİ REKLAMI YÜKLE
    }


    // REWARDED

    private void RequestRewarded()
    {
        string adUnitId = "ca-app-pub-5398339005079750/9878433987";
        rewardedAd = new RewardedAd(adUnitId);
        rewardedAd.OnUserEarnedReward += HandleUserEarnedReward;
        AdRequest request = new AdRequest.Builder().Build();
        rewardedAd.LoadAd(request);
    }

    public void DisplayRewardedAd()
    {
        if (rewardedAd.IsLoaded())
        {
            rewardedAd.Show();
        }

    }

    public void HandleUserEarnedReward(object sender, EventArgs args)
    {
        //When earned reward, do something here
    }

    public void HandleRewardedAdClosed(object sender, EventArgs args)
    {
        RequestRewarded();
    }
}