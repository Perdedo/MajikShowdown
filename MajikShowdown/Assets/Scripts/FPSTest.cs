using TMPro;
using UnityEngine;

public class FPSTest : MonoBehaviour
{
    public TextMeshProUGUI txt;

    private int frameCount;
    private float elapsedTime;

    private void Update()
    {
        frameCount++;
        elapsedTime += Time.unscaledDeltaTime;

        if (elapsedTime >= 1f)
        {
            float fps = frameCount / elapsedTime;

            if (txt != null)
            {
                txt.text = "FPS: " + Mathf.RoundToInt(fps);
            }

            frameCount = 0;
            elapsedTime = 0f;
        }
    }
}
