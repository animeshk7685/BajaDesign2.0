using UnityEngine;
using UnityEngine.UI;
using System.IO;
public class PDFViewer : MonoBehaviour
{
    public GameObject imagePrefab; // Prefab with an Image component
    public Transform contentPanel; // ScrollView Content
    public string pdfImagesFolder = "PDFPages"; // Folder in StreamingAssets

    public void LoadPDFImages()
    {
        string path = Path.Combine(Application.streamingAssetsPath, pdfImagesFolder);
        DirectoryInfo dir = new DirectoryInfo(path);
        FileInfo[] files = dir.GetFiles(); // Assuming images are .png
        foreach (FileInfo file in files)
        {
            GameObject imgObj = Instantiate(imagePrefab, contentPanel);
            Image img = imgObj.GetComponent<Image>();
            byte[] imageBytes = File.ReadAllBytes(file.FullName);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(imageBytes);
            img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
    }

    public void CloseUserManual()
    {
        foreach(Transform child in contentPanel)
        {
            Destroy(child.gameObject);
        }
    }
}