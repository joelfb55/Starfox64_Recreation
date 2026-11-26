using System;
using UnityEngine;
using UnityEngine.UI;

public class SoundMenuUI : SubMenuBase{
    [Header("Referencias")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider seSlider;

    [Space]
    [SerializeField] private SoundData sliderTickSFX;
    [SerializeField] private SoundData speakerTestSFX;


    protected override void Awake(){
        base.Awake();

        if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        if (seSlider != null) seSlider.onValueChanged.AddListener(OnSESliderChanged);
    }
    public override void Open(){
        base.Open();

        // Loas Sliders
        float savedMusic = PlayerPrefs.GetFloat("SF64_VolMusic", 10f);
        float savedSE = PlayerPrefs.GetFloat("SF64_VolSE", 10f);

        if (musicSlider != null) musicSlider.SetValueWithoutNotify(savedMusic);
        if (seSlider != null) seSlider.SetValueWithoutNotify(savedSE);

        GameInput.Instance.OnMenuSoundTestAction += GameInput_OnSoundTest;
    }
    public override void Close(){
        GameInput.Instance.OnMenuSoundTestAction -= GameInput_OnSoundTest;

        PlayerPrefs.Save();
        base.Close();
    }


    private void OnMusicSliderChanged(float value){
        if (SoundManager.Instance != null) {
            SoundManager.Instance.SetMusicVolume(value / 10f);
            if (sliderTickSFX != null) SoundManager.Instance.PlaySFX(sliderTickSFX);
        }
        PlayerPrefs.SetFloat("SF64_VolMusic", value);
    }
    private void OnSESliderChanged(float value){
        if (SoundManager.Instance != null) {
            SoundManager.Instance.SetSFXVolume(value / 10f);
            if (sliderTickSFX != null) SoundManager.Instance.PlaySFX(sliderTickSFX);
        }
        PlayerPrefs.SetFloat("SF64_VolSE", value);
    }


    private void GameInput_OnSoundTest(object sender, EventArgs e){
        if (SoundManager.Instance != null && speakerTestSFX != null){
            SoundManager.Instance.PlaySFX(speakerTestSFX);
        }
    }
}