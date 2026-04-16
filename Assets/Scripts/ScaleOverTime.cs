using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScaleOverTime : MonoBehaviour
{
    public Vector3 targetScale = new Vector3(1, 1, 1);
    public float duration = 0.5f;
    public float delay = 0.25f;
    private Vector3 initialScale = new Vector3(0, 0, 0);
    public void ScaleStart()
    {
        initialScale = transform.localScale;
        StartCoroutine(ScaleStartWithDelay());
    }
    IEnumerator ScaleStartWithDelay()
    {
        yield return new WaitForSeconds(delay);
        float elapsedTime = 0;
        while (elapsedTime < duration)
        {
            transform.localScale = Vector3.Lerp(initialScale, targetScale, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        transform.localScale = targetScale;
    }
}
