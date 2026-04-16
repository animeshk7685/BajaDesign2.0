using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
[System.Serializable]
public class HelpStep
{
    public string title;
    public string description;
    public GameObject targetObject;
}
public class HelpManager : MonoBehaviour
{
    public GameObject helpPanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public Image pointerImage;
    public Button nextButton;
    public Button prevButton;
    public List<HelpStep> helpSteps = new List<HelpStep>();
    private int currentStep = 0;
    void Start()
    {
        helpPanel.SetActive(false);
    }
    public void ShowHelp()
    {
        helpPanel.SetActive(true);
        currentStep = 0;
        DisplayStep();
    }
    public void HideHelp()
    {
        helpPanel.SetActive(false);
    }
    public void NextStep()
    {
        currentStep++;
        if (currentStep >= helpSteps.Count) currentStep = helpSteps.Count - 1;
        DisplayStep();
    }
    public void PrevStep()
    {
        currentStep--;
        if (currentStep < 0) currentStep = 0;
        DisplayStep();
    }
    void DisplayStep()
    {
        var step = helpSteps[currentStep];
        titleText.text = step.title;
        descriptionText.text = step.description;
        // Position pointer on target UI element
        pointerImage.transform.position = step.targetObject.transform.position;
        // Add animation or outline here if you want
    }
}