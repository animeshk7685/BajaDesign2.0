using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LeftRightController : MonoBehaviour, IDragHandler, IEndDragHandler
{
  
    [Header("Slides inside this panel")]
    public List<GameObject> slides;   // Assign child slides (toggles, UI groups, etc.)
    public int currentIndex = 0;

    [Header("Navigation Buttons")]
    public Button leftButton;
    public Button rightButton;

    [Header("Header Text")]
    public TextMeshProUGUI headerText; // Assign a UI Text element to show "Page X / Total"
    public TextMeshProUGUI headerTextTrigger; // Assign a UI Text element to show "Page X / Total"
    public TextMeshProUGUI headerTextConfigu; // Assign a UI Text element to show "Page X / Total"
    public TextMeshProUGUI headerTextAutoConfig; // Assign a UI Text element to show "Page X / Total"

    [Header("Swipe Settings")]
    public float swipeThreshold = 50f;

    private Vector2 dragStartPos;

    void OnEnable()
    {
        currentIndex = 0;
        UpdateSlideVisibility();

        if (leftButton != null) leftButton.onClick.AddListener(() => Slide(-1));
        if (rightButton != null) rightButton.onClick.AddListener(() => Slide(1));
    }

    void OnDisable()
    {
        if (leftButton != null) leftButton.onClick.RemoveAllListeners();
        if (rightButton != null) rightButton.onClick.RemoveAllListeners();
    }

    public void OnDrag(PointerEventData eventData)
    {
        dragStartPos = eventData.pressPosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        float deltaX = eventData.position.x - dragStartPos.x;
        if (Mathf.Abs(deltaX) > swipeThreshold)
        {
            Slide(deltaX > 0 ? -1 : 1);
        }
    }

    private void Slide(int direction)
    {
        // Looping logic
        currentIndex = (currentIndex + direction + slides.Count) % slides.Count;
        UpdateSlideVisibility();
    }

    private void UpdateSlideVisibility()
    {
        for (int i = 0; i < slides.Count; i++)
        {
            slides[i].SetActive(i == currentIndex);
        }

        
        // Usage
        int val = currentIndex + 1;
        SetText(headerText, $"Auto trigger config: {val} pcm: {val}");
        SetText(headerTextTrigger, $"Auto trigger config: {val}");
        SetText(headerTextConfigu, $"Auto Configuration: {val} pcm: {val}");
        SetText(headerTextAutoConfig, $"pcm: {val}");
    }


    // Helper method
    void SetText(TextMeshProUGUI element, string value)
    {
        if (element != null) element.text = value;
    }

}

   