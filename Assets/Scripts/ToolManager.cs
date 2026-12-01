using UnityEngine;

public enum ToolType { Glacage, Decoration }

public class ToolManager : MonoBehaviour
{
    public static ToolManager Instance;

    public ToolType currentTool = ToolType.Glacage;
    public GameObject currentDecorationPrefab;
    public Color currentFrostingColor = Color.white;

    [Header("UI")]
    public GameObject palettePanel;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SelectDecoration(GameObject prefab)
    {
        currentDecorationPrefab = prefab;
        currentTool = ToolType.Decoration;
        if (palettePanel != null)
        {
            palettePanel.SetActive(false);
        }
    }

    public void SelectGlacage()
    {
        currentTool = ToolType.Glacage;
        currentDecorationPrefab = null;
    }

    public void SelectFrostingColor(Color newColor)
    {
        currentFrostingColor = newColor;
        SelectGlacage();
    }

    public void TogglePalette()
    {
        if (palettePanel != null)
        {
            palettePanel.SetActive(!palettePanel.activeSelf);
        }
    }
}