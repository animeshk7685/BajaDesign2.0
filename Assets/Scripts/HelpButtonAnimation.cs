using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class HelpButtonAnimation : MonoBehaviour
{
    public GameObject helpPanel;
    public GameObject animatedPointer;
    public Button targetButton;
    public TextMeshProUGUI instructionText;
    private Vector3 originalScale;
    private void Start()
    {
        helpPanel.SetActive(false);
        originalScale = animatedPointer.transform.localScale;
    }
    public void ShowHelp()
    {
        helpPanel.SetActive(true);
        instructionText.text = "Tap this button to enable sound.";
        animatedPointer.transform.position = targetButton.transform.position;
        StartClickAnimation();
    }
    void StartClickAnimation()
    {
        LeanTween.scale(animatedPointer, originalScale * 0.8f, 0.2f)
                 .setEase(LeanTweenType.easeInOutSine)
                 .setLoopPingPong()
                 .setRepeat(-1); // infinite loop
    }
    public void HideHelp()
    {
        LeanTween.cancel(animatedPointer);
        animatedPointer.transform.localScale = originalScale;
        helpPanel.SetActive(false);
    }
}