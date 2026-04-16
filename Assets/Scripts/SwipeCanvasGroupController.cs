using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using TMPro;
public class SwipeCanvasGroupController : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [Header("Slides inside this panel")]
    public List<GameObject> slides;   // Assign child slides (toggles, UI groups, etc.)
    public int currentIndex = 0;

    [Header("Header Text")]
    public List<TMP_Text> headerText; // Assign a UI Text element to show "Page X / Total"
   

    [Header("Swipe Settings")]
    public float swipeThreshold = 50f;

    private Vector2 dragStartPos;

    void OnEnable()
    {
        currentIndex = 0;
        UpdateSlideVisibility();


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
      //  SetText(headerText[val], $"Configuration:{val}");
        
    }

    // Helper method
    void SetText(TMP_Text element, string value)
    {
        if (element != null) element.text = value;
    }
}
