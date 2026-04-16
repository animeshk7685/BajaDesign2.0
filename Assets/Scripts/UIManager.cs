using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    public GameObject deviceListPanel;
    public GameObject passkeyPanel;
    public Text receivedDataText;
    public InputField passkeyInput;
    private string currentDeviceId;
    public GameObject devicePrefab; // Assign prefab in Unity
    public Transform deviceListParent;
    

    void Awake()
    {
        if (Instance == null) Instance = this;
    }
    

    public void SpodFAQ()
    {
        Application.OpenURL("https://www.4x4spod.com/help/frequently-asked-questions/");
    }
}
