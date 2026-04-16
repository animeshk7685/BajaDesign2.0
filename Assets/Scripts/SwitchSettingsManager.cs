using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using TMPro;
using System.Collections;
using UnityEngine.Networking;
using Kakera;
using System;
using UnityEngine.SceneManagement;
using startechplus.ble.examples;

public class SwitchSettingsManager : MonoBehaviour
{

    [Header("OtherGameObject")]
    public GameObject settingsPanel;
    public GameObject colorBG;
    public GameObject SettingPanelButton;

    [Header("InputField")]
    public InputField nameInput;
    public InputField nameInput1;
    public InputField nameInput2;

    [Header("Toggle/Slider/Button")]
    public Toggle dimmableToggle, momentaryToggle, strobToggle, flashToggle, switchIcon;
    public Slider redSlider, greenSlider, blueSlider;
    public List<Button> allSwitchButtons;
    public Button slectIconBtn;

    [Header("String/Int/Text")]
    public TMP_Text switchTitleText;
    public TMP_Text switchTitleText1;
    public TMP_Text switchTitleText2;
    public Dictionary<int, SwitchSettings> allSwitchSettings = new Dictionary<int, SwitchSettings>();
    private int currentSwitchIndex = -1;
    private string savePath;

    [Header("Bool")]
    public bool isSwitchSettingOn;

    [SerializeField]
    private Unimgpicker imagePicker;

    [SerializeField]
    public Image switchIconImage;
    public Sprite defaultIcon;

    public static SwitchSettingsManager switchSettingsManagerRef;
    private int[] sizes = { 1024, 256, 16 };


    private void Start()
    {
        savePath = Path.Combine(Application.persistentDataPath, "switch_settings.json");
        LoadSettingsFromFile();
        for (int i = 0; i < allSwitchButtons.Count; i++)
        {
            if (!allSwitchSettings.ContainsKey(i))
                allSwitchSettings[i] = new SwitchSettings();
            // Load image into button
            string imgData = allSwitchSettings[i].imageData;
            if (!string.IsNullOrEmpty(imgData))
            {
                Sprite spr = DecodeSprite(imgData);
                if (spr != null)
                {
                    allSwitchButtons[i].transform.Find("SwitchIcon").gameObject.SetActive(true);
                    allSwitchButtons[i].transform.Find("SwitchIcon").GetComponentInChildren<Image>().sprite = spr;
                }
            }
            // Load name
            allSwitchButtons[i].transform.Find("SwitchNumber").GetComponentInChildren<TMP_Text>().text =
                string.IsNullOrEmpty(allSwitchSettings[i].switchName) ? $"Switch {i + 1}" : allSwitchSettings[i].switchName;

            allSwitchButtons[i].transform.Find("SwitchNumber1").GetComponentInChildren<TMP_Text>().text =
                string.IsNullOrEmpty(allSwitchSettings[i].switchName1) ? $"Switch {i + 1}" : allSwitchSettings[i].switchName1;

            allSwitchButtons[i].transform.Find("SwitchNumber2").GetComponentInChildren<TMP_Text>().text =
                string.IsNullOrEmpty(allSwitchSettings[i].switchName2) ? $"Switch {i + 1}" : allSwitchSettings[i].switchName2;

            if (!allSwitchSettings[i].iconColor.Equals(Color.clear))
                allSwitchButtons[i].GetComponent<Image>().color = allSwitchSettings[i].iconColor;
            else
                allSwitchButtons[i].GetComponent<Image>().color = Color.white;

        }
        settingsPanel.SetActive(false);
        slectIconBtn.onClick.AddListener(() => OnPressShowPicker());

    }

    //updating switch setting panel...
    public void OnSwitchClicked(int switchIndex)
    {
        currentSwitchIndex = switchIndex;
        switchIcon.isOn = false;
        SwitchSettings s = allSwitchSettings[switchIndex];

        dimmableToggle.isOn = s.isDimmable;
        momentaryToggle.isOn = s.isMomentary;
        strobToggle.isOn = s.isStrob;
        flashToggle.isOn = s.isFlash;
        redSlider.value = s.red;
        greenSlider.value = s.green;
        blueSlider.value = s.blue;
        SettingPanelButton.GetComponent<Image>().color = s.iconColor;
        //switchIconImage.sprite = !string.IsNullOrEmpty(s.imageData) ? DecodeSprite(s.imageData) : null;
        // Only show image in setting panel if imageData exists
        if (!string.IsNullOrEmpty(s.imageData))
        {
            Sprite decodedSprite = DecodeSprite(s.imageData);
            if (decodedSprite != null)
                switchIconImage.sprite = decodedSprite;
            switchIconImage.gameObject.SetActive(true);
            switchIconImage.rectTransform.anchoredPosition = new Vector2(0, 0);

        }
        //else
        //{
        //    switchIconImage.sprite = null;
        //    switchIconImage.gameObject.SetActive(false);
        //}
        Image switchBtnImage = allSwitchButtons[switchIndex].transform.Find("SwitchIcon").GetComponentInChildren<Image>();
        switchIconImage.sprite = switchBtnImage.sprite;

        string nameToShow = string.IsNullOrEmpty(allSwitchSettings[currentSwitchIndex].switchName)
            ? $"Switch {currentSwitchIndex + 1}"
            : allSwitchSettings[currentSwitchIndex].switchName;
        switchTitleText.text = nameToShow;
        string nameToShow1 = string.IsNullOrEmpty(allSwitchSettings[currentSwitchIndex].switchName1)
            ? $"Switch {currentSwitchIndex + 1}"
            : allSwitchSettings[currentSwitchIndex].switchName1;
        switchTitleText1.text = nameToShow;
        string nameToShow2 = string.IsNullOrEmpty(allSwitchSettings[currentSwitchIndex].switchName2)
            ? $"Switch {currentSwitchIndex + 1}"
            : allSwitchSettings[currentSwitchIndex].switchName2;
        switchTitleText2.text = nameToShow;

        nameInput1.text = nameToShow1;

        if (s.switchName == string.Empty || s.switchName1 == string.Empty || s.switchName2 == string.Empty)
        {
            nameInput.text = allSwitchSettings[currentSwitchIndex].switchName;
            nameInput1.text = allSwitchSettings[currentSwitchIndex].switchName1;
            nameInput2.text = allSwitchSettings[currentSwitchIndex].switchName2;
        }
        else
        {
            nameInput.text = s.switchName;
            nameInput1.text = s.switchName1;
            nameInput2.text = s.switchName2;
        }

        allSwitchButtons[currentSwitchIndex].GetComponent<Image>().color = s.iconColor;

        settingsPanel.SetActive(true);
        isSwitchSettingOn = true;
    }

    bool isDemoBtnClicked;
    //DemoCode for showing the button click will use this methode for swithch comunication with device later...
    public void OnSwitchButtonDemoClicked(int switchIndex)
    {
        if (!isDemoBtnClicked && !isSwitchSettingOn)
        {
            Debug.Log($"Switch {switchIndex + 1} clicked On!");
            allSwitchButtons[switchIndex].transform.Find("SwitchNumber").GetComponentInChildren<TMP_Text>().color = Color.green;
            allSwitchButtons[switchIndex].transform.Find("SwitchNumber1").GetComponentInChildren<TMP_Text>().color = Color.green;
            allSwitchButtons[switchIndex].transform.Find("SwitchNumber2").GetComponentInChildren<TMP_Text>().color = Color.green;
            isDemoBtnClicked = true;
            SpodBleClient.Instance.ToggleSwitch(isDemoBtnClicked, switchIndex);
        }
        else
        {
            if (!isSwitchSettingOn)
            {
                Debug.Log($"Switch {switchIndex + 1} clicked Off!");
                allSwitchButtons[switchIndex].transform.Find("SwitchNumber").GetComponentInChildren<TMP_Text>().color = Color.gray;
                allSwitchButtons[switchIndex].transform.Find("SwitchNumber1").GetComponentInChildren<TMP_Text>().color = Color.gray;
                allSwitchButtons[switchIndex].transform.Find("SwitchNumber2").GetComponentInChildren<TMP_Text>().color = Color.gray;
                isDemoBtnClicked = false;
                SpodBleClient.Instance.ToggleSwitch(isDemoBtnClicked, switchIndex);
            }
        }
    }
    //Appling and saving all the switch setting...
    public void OnApplySettings()
    {
        if (currentSwitchIndex == -1) return;
        SwitchSettings s = allSwitchSettings[currentSwitchIndex];
        s.switchName = nameInput.text;
        s.switchName1 = nameInput1.text;
        s.switchName2 = nameInput2.text;
        s.isDimmable = dimmableToggle.isOn;
        s.isMomentary = momentaryToggle.isOn;
        s.red = redSlider.value;
        s.green = greenSlider.value;
        s.blue = blueSlider.value;
        // Name assign
        allSwitchButtons[currentSwitchIndex].transform.Find("SwitchNumber").GetComponentInChildren<TMP_Text>().text = string.IsNullOrEmpty(s.switchName)
            ? $""
            : s.switchName;
        allSwitchButtons[currentSwitchIndex].transform.Find("SwitchNumber1").GetComponentInChildren<TMP_Text>().text = string.IsNullOrEmpty(s.switchName1)
            ? $""
            : s.switchName1;
        allSwitchButtons[currentSwitchIndex].transform.Find("SwitchNumber2").GetComponentInChildren<TMP_Text>().text = string.IsNullOrEmpty(s.switchName2)
            ? $""
            : s.switchName2;
        // Save image

        if (switchIconImage.sprite != null && switchIconImage.sprite.texture != null && switchIcon.isOn)
        {
            s.imageData = EncodeSprite(switchIconImage.sprite);
            allSwitchButtons[currentSwitchIndex].transform.Find("SwitchIcon").GetComponentInChildren<Image>().sprite = switchIconImage.sprite;
            allSwitchButtons[currentSwitchIndex].transform.Find("SwitchIcon").gameObject.SetActive(true);
        }
        else
        {
            s.imageData = ""; // Clear image if nothing is selected
        }
        s.iconColor = SettingPanelButton.GetComponent<Image>().color;
        allSwitchButtons[currentSwitchIndex].GetComponent<Image>().color = s.iconColor;
        SaveSettingsToFile();
        settingsPanel.SetActive(false);
        colorBG.SetActive(false);
        isSwitchSettingOn = false;
        SPODSwitchPanel.sPODSwitchPanelRef.TextSize(currentSwitchIndex);
        // TextSizeController(currentSwitchIndex);
    }
    //saving switch data...
    private void SaveSettingsToFile()
    {
        SwitchSettingsWrapper wrapper = new SwitchSettingsWrapper();
        foreach (var kv in allSwitchSettings)
        {
            wrapper.keys.Add(kv.Key);
            wrapper.values.Add(kv.Value);
        }
        File.WriteAllText(savePath, JsonUtility.ToJson(wrapper));
    }

    //loding switch data from json...
    private void LoadSettingsFromFile()
    {
        if (!File.Exists(savePath)) return;
        string json = File.ReadAllText(savePath);
        var wrapper = JsonUtility.FromJson<SwitchSettingsWrapper>(json);
        for (int i = 0; i < wrapper.keys.Count; i++)
        {
            allSwitchSettings[wrapper.keys[i]] = wrapper.values[i];
            //TextSizeController(i);
        }
    }


    public string EncodeSprite(Sprite sprite)
    {
        if (sprite == null || sprite.texture == null) return "";
        Texture2D src = sprite.texture;
        Rect rect = sprite.rect;
        // Create a new uncompressed texture
        Texture2D readableTex = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
        readableTex.SetPixels(src.GetPixels(
            (int)rect.x,
            (int)rect.y,
            (int)rect.width,
            (int)rect.height
        ));
        readableTex.Apply();
        byte[] imageBytes = readableTex.EncodeToPNG();
        return System.Convert.ToBase64String(imageBytes);
    }


    private Sprite DecodeSprite(string base64)
    {
        try
        {
            byte[] bytes = Convert.FromBase64String(base64);
            Texture2D tex = new Texture2D(2, 2);
            if (tex.LoadImage(bytes))
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Decode failed: " + e.Message);
        }
        return null;
    }
    public void SetGalleryImage(Texture2D tex)
    {
        if (tex == null) return;
        switchIconImage.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }



    //load image...
    void Awake()
    {
        switchSettingsManagerRef = this;
        imagePicker.Completed += (string path) =>
        {
            StartCoroutine(LoadImage(path));
            //StartCoroutine(_LoadImage(path, imageRenderer));
        };
    }

    //calling image picker from here...
    public void OnPressShowPicker()
    {
        imagePicker.Show("Select Image", "unimgpicker");
    }

    //loading image from here...
    private IEnumerator LoadImage(string path)
    {
        var url = "file://" + path;
        var unityWebRequestTexture = UnityWebRequestTexture.GetTexture(url);
        yield return unityWebRequestTexture.SendWebRequest();

        var texture = ((DownloadHandlerTexture)unityWebRequestTexture.downloadHandler).texture;
        if (texture == null)
        {
            Debug.LogError("Failed to load texture url:" + url);
        }
        // output.material.mainTexture = texture;

        switchIconImage.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(1.0f, 1.0f));//new Sprite();
        Debug.Log("Image Data : " + texture.width + " : ; : " + texture.height);
        switchIconImage.gameObject.SetActive(true);
        switchIcon.isOn = true;
    }

    public void OnSwitchNameChange()
    {
        switchTitleText.text = nameInput.text;
        switchTitleText1.text = nameInput1.text;
        switchTitleText2.text = nameInput2.text;
        if (nameInput.text != string.Empty)
        {
            switchTitleText.gameObject.SetActive(true);
        }
        else
        {
            switchTitleText.gameObject.SetActive(false);
        }

        if (nameInput1.text != string.Empty)
            switchTitleText1.gameObject.SetActive(true);
        else
            switchTitleText1.gameObject.SetActive(false);

        if (nameInput2.text != string.Empty)
            switchTitleText2.gameObject.SetActive(true);
        else
            switchTitleText2.gameObject.SetActive(false);

        float yMin1 = 235.0f;
        float yMin3 = 85.0f;
        float yMin1_5 = 225.0f;
        float yMinLast = 90.0f;

        float yMax1 = -65.0f;
        float yMax3 = -230.0f;
        float yMax1_5 = -36.0f;
        float yMaxLast = -70.0f;

        RectTransform td1 = switchTitleText.GetComponent<RectTransform>();
        RectTransform td2 = switchTitleText1.GetComponent<RectTransform>();
        RectTransform td3 = switchTitleText2.GetComponent<RectTransform>();
        //  RectTransform dimIcon = switchButtons[i].transform.Find("SwitchIcon").GetComponent<RectTransform>();



        if (nameInput2.text == string.Empty && nameInput.text != string.Empty)
        {

            if (nameInput1.text == string.Empty)
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, 90);
                td1.offsetMax = new Vector2(td1.offsetMax.x, -70);
            }
            else
            {

                td1.offsetMin = new Vector2(td1.offsetMin.x, yMin1_5);
                td1.offsetMax = new Vector2(td1.offsetMax.x, yMax1_5);
            }
        }

        else
        {

            td1.offsetMin = new Vector2(td1.offsetMin.x, yMin1);
            td1.offsetMax = new Vector2(td1.offsetMax.x, yMax1);

            td3.offsetMin = new Vector2(td1.offsetMin.x, yMin3);
            td3.offsetMax = new Vector2(td1.offsetMax.x, yMax3);
        }
        if (nameInput2.text != string.Empty && nameInput.text == string.Empty)
        {
            if (nameInput1.text == string.Empty)
            {
                td3.offsetMin = new Vector2(td3.offsetMin.x, 90);
                td3.offsetMax = new Vector2(td3.offsetMax.x, -70);
            }
        }
        if (nameInput2.text == string.Empty && nameInput.text == string.Empty)
        {
            td2.offsetMin = new Vector2(td1.offsetMin.x, yMinLast);
            td2.offsetMax = new Vector2(td1.offsetMax.x, yMaxLast);
        }
        if (nameInput2.text != string.Empty && nameInput.text != string.Empty)
        {
            if (nameInput1.text == string.Empty)
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, 200);
                td1.offsetMax = new Vector2(td1.offsetMax.x, -100);

                td3.offsetMin = new Vector2(td1.offsetMin.x, 100);
                td3.offsetMax = new Vector2(td1.offsetMax.x, -200);
            }
        }


    }

    //from here we are resetting switch setting...
    public void ResetSwitchSetting()
    {
        if (!File.Exists(savePath)) return;
        else
        {
            File.Delete(savePath);
            SceneManager.LoadScene(0);
        }
    }
    public void TextSizeController(int switchIndexNumber)
    {
        SwitchSettings s = allSwitchSettings[switchIndexNumber];

        allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text = s.switchName;
        allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text = s.switchName1;
        allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text = s.switchName2;

        float yMin1 = 235.0f;
        float yMin3 = 85.0f;
        float yMin1_5 = 225.0f;
        float yMinLast = 90.0f;

        float yMax1 = -65.0f;
        float yMax3 = -230.0f;
        float yMax1_5 = -36.0f;
        float yMaxLast = -70.0f;

        RectTransform td1 = allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<RectTransform>();
        RectTransform td2 = allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<RectTransform>();
        RectTransform td3 = allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<RectTransform>();
        RectTransform dimIcon = allSwitchButtons[switchIndexNumber].transform.Find("SwitchIcon").GetComponent<RectTransform>();

        RectTransform tb1 = allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<RectTransform>();
        RectTransform tb2 = allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<RectTransform>();
        RectTransform tb3 = allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<RectTransform>();



        if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text == string.Empty && allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text != string.Empty)
        {

            if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, 90);
                td1.offsetMax = new Vector2(td1.offsetMax.x, -70);
            }
            else
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, yMin1_5);
                td1.offsetMax = new Vector2(td1.offsetMax.x, yMax1_5);
            }
            allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").gameObject.SetActive(false);
            allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").gameObject.SetActive(false);
        }

        else
        {

            td1.offsetMin = new Vector2(td1.offsetMin.x, yMin1);
            td1.offsetMax = new Vector2(td1.offsetMax.x, yMax1);

            td3.offsetMin = new Vector2(td1.offsetMin.x, yMin3);
            td3.offsetMax = new Vector2(td1.offsetMax.x, yMax3);
        }
        if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text != string.Empty && allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text == string.Empty)
        {
            if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
            {
                td3.offsetMin = new Vector2(td3.offsetMin.x, 90);
                td3.offsetMax = new Vector2(td3.offsetMax.x, -70);
            }
        }
        if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text == string.Empty && allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text == string.Empty)
        {
            td2.offsetMin = new Vector2(td1.offsetMin.x, yMinLast);
            td2.offsetMax = new Vector2(td1.offsetMax.x, yMaxLast);
            tb2.offsetMin = new Vector2(td1.offsetMin.x, yMinLast);
            tb2.offsetMax = new Vector2(td1.offsetMax.x, yMaxLast);
        }
        if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text != string.Empty && allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text != string.Empty)
        {
            if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
            {
                td1.offsetMin = new Vector2(td1.offsetMin.x, 200);
                td1.offsetMax = new Vector2(td1.offsetMax.x, -100);

                td3.offsetMin = new Vector2(td1.offsetMin.x, 100);
                td3.offsetMax = new Vector2(td1.offsetMax.x, -200);
            }
        }
        if (allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").GetComponent<TMP_Text>().text == string.Empty && allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text == string.Empty
            && allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").GetComponent<TMP_Text>().text == string.Empty)
        {
            allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").GetComponent<TMP_Text>().text = ("Switch ") + switchIndexNumber;
        }
        tb1.offsetMin = new Vector2(tb1.offsetMin.x, td1.offsetMin.y);
        tb1.offsetMax = new Vector2(tb1.offsetMax.x, td1.offsetMax.y);

        tb2.offsetMin = new Vector2(tb2.offsetMin.x, td2.offsetMin.y);
        tb2.offsetMax = new Vector2(tb2.offsetMax.x, td2.offsetMax.y);

        tb3.offsetMin = new Vector2(tb2.offsetMin.x, td3.offsetMin.y);
        tb3.offsetMax = new Vector2(tb2.offsetMax.x, td3.offsetMax.y);
        allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber1").gameObject.SetActive(true);
        allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber").gameObject.SetActive(true);
        allSwitchButtons[switchIndexNumber].transform.Find("SwitchNumber2").gameObject.SetActive(true);
    }
}
