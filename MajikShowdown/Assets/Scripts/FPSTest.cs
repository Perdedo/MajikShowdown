using TMPro;
using UnityEngine;

public class FPSTest : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI txt;
    private int frameCount;
    private float elapsedTime;
    private bool isVisible;

    private void Awake()
    {
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        isVisible = visible;

        if (txt != null)
        {
            txt.enabled = visible;
        }

        if (!visible)
        {
            frameCount = 0;
            elapsedTime = 0f;
        }
    }

    private void Update()
    {
        if (!isVisible || txt == null) return;

        frameCount++;
        elapsedTime += Time.unscaledDeltaTime;

        if (elapsedTime >= 1f)
        {
            float fps = frameCount / elapsedTime;
            txt.text = "FPS: " + Mathf.RoundToInt(fps);

            frameCount = 0;
            elapsedTime = 0f;
        }
    }
}