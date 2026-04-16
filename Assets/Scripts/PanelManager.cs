using System.Collections.Generic;
using UnityEngine;

public class PanelManager : MonoBehaviour
{
    [Header("Configuration")]
    public GameObject homePanel; // The default main menu or home screen

    private Stack<GameObject> panelHistory = new Stack<GameObject>();
    private GameObject currentPanel;

    void Start()
    {
        if (homePanel != null)
        {
           //OpenPanel(homePanel);
        }
    }

    // --- NAVIGATION METHODS ---

    // Use for "Next" or "Forward" buttons
    public void OpenPanel(GameObject nextPanel)
    {
        if (currentPanel != null)
        {
            currentPanel.SetActive(false);
            panelHistory.Push(currentPanel); // Save current panel to history
        }

        currentPanel = nextPanel;
        currentPanel.SetActive(true);
    }

    // Use for "Back" buttons
    public void GoBack()
    {
        if (panelHistory.Count > 0)
        {
            currentPanel.SetActive(false);
            currentPanel = panelHistory.Pop(); // Retrieve the previous panel
            currentPanel.SetActive(true);
        }
    }

    // Use for "Home" buttons
    public void GoHome()
    {
        if (homePanel == null || currentPanel == homePanel) return;

        currentPanel.SetActive(false);
        panelHistory.Clear(); // Clear history when returning to base
        currentPanel = homePanel;
        currentPanel.SetActive(true);
    }

    // --- DATA METHODS ---

    // Use for "Save" buttons
    public void SaveProgress()
    {
        // Add your saving logic here (e.g., PlayerPrefs or JSON writing)
        PlayerPrefs.Save();
        Debug.Log("Game Progress Saved!");
    }

    // Hardware back button support for Android/iOS
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GoBack();
        }
    }
}
