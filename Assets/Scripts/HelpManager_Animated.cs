using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class HelpManager_Animated : MonoBehaviour
{
    [System.Serializable]
    public class HelpStep
    {
        public string title;
        [TextArea(2, 4)] public string description;
        public GameObject targetObject;
    }
    public List<HelpStep> helpSteps;
    public RectTransform helpPanel;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public Button nextButton, prevButton, closeButton;
    public Image pointerImage;
    public Vector3 pointerOffset = new Vector3(0, 0, 0);
    public float pointerBounceHeight = 20f;
    public float pointerBounceSpeed = 2f;
    private int currentStep = 0;
    private Outline currentOutline;
    private Coroutine glowRoutine;
    private void Start()
    {
        helpPanel.gameObject.SetActive(false);
        pointerImage.gameObject.SetActive(false);
        nextButton.onClick.AddListener(NextStep);
        prevButton.onClick.AddListener(PreviousStep);
        closeButton.onClick.AddListener(EndHelp);
    }
    public void StartHelp()
    {
        currentStep = 0;
        helpPanel.gameObject.SetActive(true);
        pointerImage.gameObject.SetActive(true);
        StartCoroutine(SlideInPanel());
        ShowStep();
    }
    void ShowStep()
    {
        var step = helpSteps[currentStep];
        titleText.text = step.title;
        descriptionText.text = step.description;
        if (currentOutline != null) Destroy(currentOutline);
        if (glowRoutine != null) StopCoroutine(glowRoutine);
        if (step.targetObject != null)
        {
            pointerImage.transform.SetParent(step.targetObject.transform);
            pointerImage.transform.localPosition = new Vector3(0, 0, 0);
            // RectTransform trns = pointerImage.rectTransform;
            currentOutline = step.targetObject.AddComponent<Outline>();
            currentOutline.effectColor = Color.yellow;
            currentOutline.effectDistance = new Vector2(3f, 3f);
            glowRoutine = StartCoroutine(AnimateGlow(currentOutline));
            //StartCoroutine(AnimatePointer(true));
            StartCoroutine(AnimatePointerClick(true, step.title));
            Invoke("NextStep", 3.0f);
        }

    }
    IEnumerator AnimatePointer(bool play)
    {
        Vector3 startPos = pointerImage.transform.localPosition;
        while (play)
        {
            pointerImage.transform.localPosition = startPos + new Vector3(0, Mathf.Sin(Time.time * pointerBounceSpeed) * pointerBounceHeight, 0);
            yield return false;
        }
    }

    private IEnumerator AnimatePointerClick(bool play, string description)
    {
        while (play)
        {
            // Reset to original scale
            // pointerImage.transform.localScale = Vector3.one;
            //  yield return new WaitForSeconds(0.5f);
            // Tap animation using LeanTween

            switch (description)
            {
                case ("Color"):
                    {
                        //LeanTween.cancelAll(true);
                        Vector3 startPos = pointerImage.transform.localPosition;
                        while (play)
                        {
                            pointerImage.transform.localPosition = startPos + new Vector3(Mathf.Sin(Time.time * pointerBounceSpeed) * pointerBounceHeight, 0, 0);
                            yield return false;
                        }
                    }

                    break;
                default:
                    //LeanTween.scale(pointerImage.gameObject, Vector3.zero, 0.5f).setEaseInOutSine();
                    //yield return new WaitForSeconds(0.5f);
                    //LeanTween.scale(pointerImage.gameObject, Vector3.one, 0.5f).setEaseInOutSine();
                    //yield return new WaitForSeconds(0.5f);

                    {
                        Vector3 startPos = pointerImage.transform.localPosition;
                        while (play)
                        {
                            pointerImage.transform.localPosition = startPos + new Vector3(0, Mathf.Sin(Time.time * pointerBounceSpeed) * -15, 0);
                            yield return false;
                        }
                    }
                    break;
            }
        }

    }


    IEnumerator AnimateGlow(Outline outline)
    {
        Color baseColor = Color.yellow;
        float speed = 2f;
        while (outline != null)
        {
            float t = (Mathf.Sin(Time.time * speed) + 1) / 2f;
            outline.effectColor = Color.Lerp(baseColor * 0.5f, baseColor, t);
            yield return null;
        }
    }
    IEnumerator SlideInPanel()
    {
        Vector2 hiddenPos = new Vector2(-800, 0);
        Vector2 visiblePos = Vector2.zero;
        helpPanel.anchoredPosition = hiddenPos;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            helpPanel.anchoredPosition = Vector2.Lerp(hiddenPos, visiblePos, t);
            yield return null;
        }
    }
    void NextStep()
    {
        if (currentStep < helpSteps.Count - 1)
        {
            currentStep++;
            ShowStep();
        }
        else
        {
           // Invoke("EndHelp", 3.0f);
        }
    }
    void PreviousStep()
    {
        if (currentStep > 0)
        {
            currentStep--;
            ShowStep();
        }
    }
    void EndHelp()
    {
        LeanTween.cancel(pointerImage.gameObject, true);
        helpPanel.gameObject.SetActive(false);
        pointerImage.gameObject.SetActive(false);
        if (currentOutline != null) Destroy(currentOutline);
        if (glowRoutine != null) StopCoroutine(glowRoutine);
        StartCoroutine(AnimatePointerClick(false,null));
    }

}