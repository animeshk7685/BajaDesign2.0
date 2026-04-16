using DG.Tweening;
using startechplus.ble;
using strange.extensions.mediation.impl;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SPODSwitchPanel : MonoBehaviour
{
    [Header("Bool")]
    public bool onClickSetup;
    public bool onClickHelp;
    public bool onClickAutoTrigger;
    public bool onClickTriggerConfig;
    public bool onClickSettingsHelp;
    public bool isColorBgOn;

    [Header("Int/Flot/String")]
    [SerializeField] private float maxIntensity = 1.4f;
    public string url = "https://www.4x4spod.com/help/frequently-asked-questions/";
    [Range(0, 255)] public int minAlpha = 0;
    [Range(0, 255)] public int maxAlpha = 255;
    [SerializeField] private float pulseDuration = 0.6f;


    [Header("Images")]
    [Header("Alpha Pulse (0–255 range)")]
    private Dictionary<Image, Tween> tweens = new();
    private Dictionary<Image, Color> originalColors = new();

    [Header("Texts")]
    public TMP_Text website;
    public TMP_Text email;

    [Header("Buttons")]
    public Button[] switchButtons; // Assign All buttons in the inspector
    public Button[] switchControlarSettingPanelButtons; // Assign All buttons in the inspector
    public Button setUpBtn;
    public Button settingHelpBtn;
    public Button settingHelpCloseBtn;
    public Button autoTriggerBtn;
    public Button configTriggerBtn;
    public Button helpBtn;
    public Button scanBtn;
    public Button bgOpenBtn;
    public Button[] allButtons;
    public Button[] helpButtons;

    [Header("Toggle")]
    public Toggle[] switchControllerToggle;

    [Header("OtherGameObjects")]
    public GameObject helpSettingPanel;
    public GameObject SwitchControlarSettingPanel;
    public GameObject backLightBgPanel;
    public GameObject autoTriggerPanel;
    public GameObject triggerConfigPanel;
    public GameObject SwitchControlarSettingResetPanel;

    public static SPODSwitchPanel sPODSwitchPanelRef;


    private void Awake()
    {
        sPODSwitchPanelRef = this;
    }
    private void Start()
    {

        GameObject switchID = new GameObject(name);
        Button btn = switchID.AddComponent<Button>();
        for (int switchId = 0; switchId < switchButtons.Length; switchId++)
        {
            int index = switchId;
            switchButtons[switchId].onClick.AddListener(() => SwithSetting(index));
        }
        SetUpButtonClick();
    }

    //Here we are aading listener on buttons...
    void SetUpButtonClick()
    {
        setUpBtn.onClick.AddListener(() => OnClickSetUp());
        website.GetComponent<Button>().onClick.AddListener(() => OnTextClicked(url));
        email.GetComponent<Button>().onClick.AddListener(() => OpenEmailApp());
        settingHelpCloseBtn.onClick.AddListener(() => OnHelpClick());
        settingHelpBtn.onClick.AddListener(() => OnSettingHelpClick());
        autoTriggerBtn.onClick.AddListener(() => OnAutoTriggerClick());
        configTriggerBtn.onClick.AddListener(() => OnTriggerConfigClick());
        //  helpBtn.onClick.AddListener(() => OnHelpClick());
        // helpBtn.onClick.AddListener(() => OnHelpClick());
        bgOpenBtn.onClick.AddListener(() => BacklightColorPanel(isColorBgOn));
        for (int toggleIndex = 0; toggleIndex < switchControllerToggle.Length; toggleIndex++)
        {
            int index = toggleIndex;
            switchControllerToggle[toggleIndex].onValueChanged.AddListener((isOn) => OnToggelClick(index, isOn));
        }
        for (int buttonIndex = 0; buttonIndex < switchControlarSettingPanelButtons.Length; buttonIndex++)
        {
            string buttonName = switchControlarSettingPanelButtons[buttonIndex].name;
            switchControlarSettingPanelButtons[buttonIndex].onClick.AddListener(() => OnClickSwitchControlarSettingPanelButton(buttonName));
        }
        foreach (Button btn in helpButtons)
        {
            Debug.Log("Found object: " + btn.name);
            btn.onClick.AddListener(() => OnHelpClick());

            // You can perform other operations on the object here
        }

    }

    //Getting colorBG...
    public void BacklightColorPanel(bool isBGon)
    {
        if (isBGon)
        {
            isColorBgOn = false;
            backLightBgPanel.SetActive(isColorBgOn);
        }
        else
        {
            isColorBgOn = true;
            backLightBgPanel.SetActive(isColorBgOn);
        }
    }

    //Opening FAQ page...
    public void OnTextClicked(string urlAdd)
    {
        Application.OpenURL(urlAdd);
    }
    public void AsignButtonName()
    {
        for (int i = 0; i < switchButtons.Length; i++)
        {
            switchButtons[i].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text = "Switch " + (i + 1);
        }
    }
    public void SwithSetting(int switchID)
    {
        Debug.Log("Test" + switchID);
        if (onClickSetup)
        {
            SwitchSettingsManager.switchSettingsManagerRef.OnSwitchClicked(switchID);
        }
        else
        {
            Debug.Log("Setup is not active");
            SwitchSettingsManager.switchSettingsManagerRef.OnSwitchButtonDemoClicked(switchID);
        }
    }

    public void OnClickSetUp()
    {
        if (onClickSetup)
        {
            onClickSetup = false;
            OnSetUpClickButtonsSwitch(onClickSetup);
            StopPulse();
            setUpBtn.transform.GetChild(0).GetComponent<TMP_Text>().text = "CONIFG SETUP";
          //  SwipeCanvasGroupController.swipeCanvasGroupControllerRef.AssignSourceID(onClickSetup);

        }
        else
        {
            onClickSetup = true;
            OnSetUpClickButtonsSwitch(onClickSetup);
            OnsetUpSaveColor();
            StartPulse();
            setUpBtn.transform.GetChild(0).GetComponent<TMP_Text>().text = "HOME";
           // SwipeCanvasGroupController.swipeCanvasGroupControllerRef.AssignSourceID(onClickSetup);
        }
    }
    public void OnSetUpClickButtonsSwitch(bool status)
    {
        autoTriggerBtn.gameObject.SetActive(status);
        scanBtn.gameObject.SetActive(status);
        configTriggerBtn.gameObject.SetActive(status);
        helpBtn.gameObject.SetActive(status);
        settingHelpBtn.gameObject.SetActive(!status);
        //SwitchSettingsManager.switchSettingsManagerRef.isSwitchSettingOn = status;
    }


    void OnsetUpSaveColor()
    {
        foreach (var img in switchButtons)
        {
            if (img != null && !originalColors.ContainsKey(img.GetComponent<Image>()))
                originalColors.Add(img.GetComponent<Image>(), img.GetComponent<Image>().color);
        }
    }


    // Calling when setup is on and showing pulse effect...
    public void StartPulse()
    {
        float minA = minAlpha / 255f;
        float maxA = maxAlpha / 255f;
        foreach (var img in switchButtons)
        {
            if (img == null || tweens.ContainsKey(img.GetComponent<Image>())) continue;
            Tween t = img.GetComponent<Image>()
                .DOFade(maxA, pulseDuration)
                .From(minA)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
            tweens.Add(img.GetComponent<Image>(), t);
            //if(onClickSetup)
            //    img.GetComponent<Image>().color = Color.forestGreen;
        }
    }
    // Calling when setup is close and no need to show pulse effect...
    public void StopPulse()
    {
        float maxA = maxAlpha / 255f;
        foreach (var kvp in tweens)
        {
            Image img = kvp.Key;
            kvp.Value.Kill();
            // :lock: Freeze at MAX alpha
            // img.color = originalColors[kvp.Key];
        }
        tweens.Clear();
    }

    //opening email...
    public void OpenEmailApp()
    {
        string toEmail = "sales@4x4s-pod.com";
        string subject = "Support Request";
        string body = "Hello Team,\n\nI need help regarding...";
        string mailto =
            "mailto:" + toEmail +
            "?subject=" + Uri.EscapeDataString(subject) +
            "&body=" + Uri.EscapeDataString(body);
        Application.OpenURL(mailto);
    }
    //to open help panel...
    public void OnHelpClick()
    {
        if (onClickHelp)
        {
            onClickHelp = false;
            helpSettingPanel.SetActive(onClickHelp);
        }
        else
        {
            onClickHelp = true;
            helpSettingPanel.SetActive(onClickHelp);
        }
    }

    //to open AutoTrigger panel...
    public void OnAutoTriggerClick()
    {
        if (onClickAutoTrigger)
        {
            onClickAutoTrigger = false;
            autoTriggerPanel.SetActive(onClickAutoTrigger);
        }
        else
        {
            onClickAutoTrigger = true;
            autoTriggerPanel.SetActive(onClickAutoTrigger);
        }
    }

    //to open TriggerConfig panel...
    public void OnTriggerConfigClick()
    {
        if (onClickTriggerConfig)
        {
            onClickTriggerConfig = false;
            triggerConfigPanel.SetActive(onClickTriggerConfig);
        }
        else
        {
            onClickTriggerConfig = true;
            triggerConfigPanel.SetActive(onClickTriggerConfig);
        }
    }
    //to open SettingHelp panel...
    public void OnSettingHelpClick()
    {
        if (onClickSettingsHelp)
        {
            onClickSettingsHelp = false;
            SwitchControlarSettingPanel.SetActive(onClickSettingsHelp);
        }
        else
        {
            onClickSettingsHelp = true;
            SwitchControlarSettingPanel.SetActive(onClickSettingsHelp);
        }
    }

    //Using to call switchControllerToggle functions...
    public void OnToggelClick(int index, bool isOn)
    {
        if (isOn)
        {
            switchControllerToggle[index].transform.Find("Label").GetComponent<TMP_Text>().text = "OFF";
        }
        else
        {
            switchControllerToggle[index].transform.Find("Label").GetComponent<TMP_Text>().text = "ON";
        }

        string toggleName = switchControllerToggle[index].name;
        switch (toggleName)
        {
            case "BacklightOptionsToggle":
                Debug.Log("BacklightOptionsToggle Click");
                break;
            case "IgnitionControlToggle":
                Debug.Log("IgnitionControlToggle Click");
                break;
            case "LockOutToggle":
                Debug.Log("LockOutToggle Click");
                break;
            case "PasswordToggle":
                Debug.Log("PasswordToggle Click");
                break;
        }
    }

    //Using to call switchControllerBtn functions...
    public void OnClickSwitchControlarSettingPanelButton(string buttonName)
    {
        switch (buttonName)
        {
            case "HelpBtn":
                OnHelpClick();
                break;

            case "Back/HomeBtn":
                OnSettingHelpClick();
                break;

            case "FactoryResetBtn":
                Debug.Log("FactoryResetBtn");
                SwitchControlarSettingResetPanel.SetActive(true);
                break;

            case "StatusBtn":
                Debug.Log("StatusBtn");
                break;

            case "BlePairBtn":
                Debug.Log("BlePairBtn");
                break;

            case "ApplyBtn":
                Debug.Log("ApplyBtn");
                break;
            case "AbortBtn":
                SwitchControlarSettingResetPanel.SetActive(false);
                Debug.Log("AbortBtn");
                break;
            case "ConfirmBtn":
                SwitchControlarSettingResetPanel.SetActive(false);
                //rest to be add later...
                Debug.Log("ConfirmBtn");
                break;
        }
    }

    public void TextSize(int i)
    {
        float yMin1 = 235.0f; 
        float yMin3 = 85.0f;
        float yMin1_5 = 225.0f;
        float yMinLast = 90.0f;

        float yMax1 = -65.0f;
        float yMax3 = -230.0f;
        float yMax1_5 = -36.0f;
        float yMaxLast = -70.0f;

        RectTransform td1 = switchButtons[i].transform.Find("SwitchNumber").GetComponent<RectTransform>();
        RectTransform td2 = switchButtons[i].transform.Find("SwitchNumber1").GetComponent<RectTransform>();
        RectTransform td3 = switchButtons[i].transform.Find("SwitchNumber2").GetComponent<RectTransform>();
        RectTransform dimIcon = switchButtons[i].transform.Find("SwitchIcon").GetComponent<RectTransform>();

        RectTransform tb1 = switchButtons[i].transform.Find("SwitchNumber").GetComponent<RectTransform>();
        RectTransform tb2 = switchButtons[i].transform.Find("SwitchNumber1").GetComponent<RectTransform>();
        RectTransform tb3 = switchButtons[i].transform.Find("SwitchNumber2").GetComponent<RectTransform>();



        if (switchButtons[i].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text == string.Empty && switchButtons[i].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text != string.Empty)
        {

            if (switchButtons[i].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, 90);
                td1.offsetMax = new Vector2(td1.offsetMax.x, -70);
            }
            else
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, yMin1_5);
                td1.offsetMax = new Vector2(td1.offsetMax.x, yMax1_5);
            }
            switchButtons[i].transform.Find("SwitchNumber1").gameObject.SetActive(false);
            switchButtons[i].transform.Find("SwitchNumber2").gameObject.SetActive(false);
        }

        else
        {
            td1.offsetMin = new Vector2(td1.offsetMin.x, yMin1);
            td1.offsetMax = new Vector2(td1.offsetMax.x, yMax1);
            td3.offsetMin = new Vector2(td1.offsetMin.x, yMin3);
            td3.offsetMax = new Vector2(td1.offsetMax.x, yMax3);
        }
        if (switchButtons[i].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text != string.Empty && switchButtons[i].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text == string.Empty)
        {
            if (switchButtons[i].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
            {
                td3.offsetMin = new Vector2(td3.offsetMin.x, 90);
                td3.offsetMax = new Vector2(td3.offsetMax.x, -70);
            }
        }
        if (switchButtons[i].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text == string.Empty && switchButtons[i].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text == string.Empty)
        {
            td2.offsetMin = new Vector2(td1.offsetMin.x, yMinLast);
            td2.offsetMax = new Vector2(td1.offsetMax.x, yMaxLast);
            tb2.offsetMin = new Vector2(td1.offsetMin.x, yMinLast);
            tb2.offsetMax = new Vector2(td1.offsetMax.x, yMaxLast);
        }
        if (switchButtons[i].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text != string.Empty && switchButtons[i].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text != string.Empty)
        {
            if (switchButtons[i].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, 200);
                td1.offsetMax = new Vector2(td1.offsetMax.x, -100);

                td3.offsetMin = new Vector2(td1.offsetMin.x, 100);
                td3.offsetMax = new Vector2(td1.offsetMax.x, -200);
            }
        }
        tb1.offsetMin = new Vector2(tb1.offsetMin.x, td1.offsetMin.y);
        tb1.offsetMax = new Vector2(tb1.offsetMax.x, td1.offsetMax.y);

        tb2.offsetMin = new Vector2(tb2.offsetMin.x, td2.offsetMin.y);
        tb2.offsetMax = new Vector2(tb2.offsetMax.x, td2.offsetMax.y);

        tb3.offsetMin = new Vector2(tb2.offsetMin.x, td3.offsetMin.y);
        tb3.offsetMax = new Vector2(tb2.offsetMax.x, td3.offsetMax.y);
        switchButtons[i].transform.Find("SwitchNumber1").gameObject.SetActive(true);
        switchButtons[i].transform.Find("SwitchNumber").gameObject.SetActive(true);
        switchButtons[i].transform.Find("SwitchNumber2").gameObject.SetActive(true);
    }

    public void CloseSwitchSetUpConfig() 
    {
        SwitchSettingsManager.switchSettingsManagerRef.isSwitchSettingOn = false;
    }

    // New: allow external code to set current text on a switch button
    public void SetSwitchCurrentText(int switchIndex, string text)
    {
        try
        {
            if (switchIndex < 0 || switchIndex >= switchButtons.Length) return;
            var btn = switchButtons[switchIndex];
            if (btn == null) return;
            var t = btn.transform.Find("SwitchNumber2");
            if (t == null) return;
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp == null) return;
            tmp.text = text;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("SetSwitchCurrentText failed: " + ex.Message);
        }
    }
}
