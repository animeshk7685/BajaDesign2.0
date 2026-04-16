using UnityEngine;
using UnityEngine.UI;

public class ColorTest : MonoBehaviour
{
    public GameObject switchboundary;
    public FlexibleColorPicker fcp;

    private void OnEnable()
    {
        fcp.color = switchboundary.GetComponent<Image>().color;
    }
    void Update()
    {
        if (Input.touchCount > 0 && gameObject.name == "ColorBG")
        {
            switchboundary.GetComponent<Image>().color = fcp.color;
        }
        else
            Debug.Log(Input.touchCount);
    }

}
