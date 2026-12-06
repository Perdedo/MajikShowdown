
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class GameFeaturesController : MonoBehaviour
{
    [Serializable]
    public struct FeatureCategory
    {
        public Button button;
        public GameObject panel;
    }

    [Header("Feature Categories")]
    [SerializeField] private FeatureCategory[] categories;
    [SerializeField] private int initialCategoryIndex = 0;

    [Header("Button Colors")]
    [SerializeField] private Color32 selectedColor = new Color32(255, 255, 255, 255);
    [SerializeField] private Color32 unselectedColor = new Color32(140, 140, 140, 255);


    private int currentCategoryIndex = -1;

    private void Awake()
    {
        for (int i = 0; i < categories.Length; i++)
        {
            int categoryIndex = i;

            if (categories[i].button != null)
                categories[i].button.onClick.AddListener(() => ShowCategory(categoryIndex));
        }
    }

    private void Start()
    {
        if (categories.Length > 0)
            ShowCategory(Mathf.Clamp(initialCategoryIndex, 0, categories.Length - 1));
    }

    public void ShowCategory(int index)
    {
        if (index < 0 || index >= categories.Length)
            return;

        currentCategoryIndex = index;

        for (int i = 0; i < categories.Length; i++)
        {
            if (categories[i].panel != null)
                categories[i].panel.SetActive(i == index);

            if (categories[i].button != null && categories[i].button.targetGraphic != null)
                categories[i].button.targetGraphic.color = i == index ? selectedColor : unselectedColor;
        }
    }

    private void OnDestroy()
    {
        foreach (FeatureCategory category in categories)
        {
            if (category.button != null)
                category.button.onClick.RemoveAllListeners();
        }
    }

    public void ChangeScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}
