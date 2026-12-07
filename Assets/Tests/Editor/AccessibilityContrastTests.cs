using System;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class AccessibilityContrastTests
{
    private const float NormalTextMinContrast = 4.5f;
    private const float LargeTextOrUiMinContrast = 3.0f;

    [Test]
    public void HighContrastPalette_MeetsWcagContrastThresholds()
    {
        Color panelBackground = new Color(0.06f, 0.06f, 0.08f, 1.0f);
        Color primaryText = new Color(1.0f, 1.0f, 0.2f, 1.0f);
        Color secondaryText = new Color(0.95f, 0.95f, 0.95f, 1.0f);
        Color accentBorder = new Color(0.2f, 0.85f, 1.0f, 1.0f);

        float primaryRatio = CalculateContrastRatio(primaryText, panelBackground);
        float secondaryRatio = CalculateContrastRatio(secondaryText, panelBackground);
        float borderRatio = CalculateContrastRatio(accentBorder, panelBackground);

        Assert.GreaterOrEqual(primaryRatio, NormalTextMinContrast, $"Primary text contrast {primaryRatio:F2}:1 below {NormalTextMinContrast}:1.");
        Assert.GreaterOrEqual(secondaryRatio, NormalTextMinContrast, $"Secondary text contrast {secondaryRatio:F2}:1 below {NormalTextMinContrast}:1.");
        Assert.GreaterOrEqual(borderRatio, LargeTextOrUiMinContrast, $"UI border contrast {borderRatio:F2}:1 below {LargeTextOrUiMinContrast}:1.");
    }

    [Test]
    public void UiPrefabs_TmpTextHasSufficientContrastAgainstParentGraphic()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        Assert.IsNotNull(prefabGuids);

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefabRoot == null)
            {
                continue;
            }

            TMP_Text[] texts = prefabRoot.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text label in texts)
            {
                Graphic backing = FindNearestBackingGraphic(label.transform);
                if (backing == null)
                {
                    continue;
                }

                Color foreground = FlattenOverColor(label.color, backing.color);
                Color background = FlattenOverColor(backing.color, Color.black);
                float ratio = CalculateContrastRatio(foreground, background);
                float required = IsLargeText(label) ? LargeTextOrUiMinContrast : NormalTextMinContrast;

                Assert.GreaterOrEqual(
                    ratio,
                    required,
                    $"Prefab '{path}' -> '{label.name}' contrast {ratio:F2}:1 is below {required:F1}:1 against '{backing.name}'.");
            }
        }
    }

    [Test]
    public void AxeCoreReport_HasNoViolationsWhenPresent()
    {
        string reportPath = Path.Combine(Application.dataPath, "..", "Logs", "axe-report.json");
        if (!File.Exists(reportPath))
        {
            Assert.Pass("No axe-report.json found; skipping DOM violation assertion.");
        }

        string json = File.ReadAllText(reportPath);
        AxeReport report = JsonUtility.FromJson<AxeReport>(json);
        int violationCount = report != null && report.violations != null ? report.violations.Length : 0;

        Assert.AreEqual(0, violationCount, $"Axe-core reported {violationCount} accessibility violation(s) in '{reportPath}'.");
    }

    private static Graphic FindNearestBackingGraphic(Transform current)
    {
        Transform parent = current.parent;
        while (parent != null)
        {
            Graphic graphic = parent.GetComponent<Graphic>();
            if (graphic != null && graphic.color.a > 0.01f)
            {
                return graphic;
            }

            parent = parent.parent;
        }

        return null;
    }

    private static bool IsLargeText(TMP_Text text)
    {
        bool isBold = (text.fontStyle & FontStyles.Bold) != 0;
        return text.fontSize >= 24f || (isBold && text.fontSize >= 18.66f);
    }

    private static Color FlattenOverColor(Color top, Color bottom)
    {
        float a = Mathf.Clamp01(top.a);
        return new Color(
            top.r * a + bottom.r * (1f - a),
            top.g * a + bottom.g * (1f - a),
            top.b * a + bottom.b * (1f - a),
            1f);
    }

    public static float CalculateContrastRatio(Color colorA, Color colorB)
    {
        float lumA = GetRelativeLuminance(colorA);
        float lumB = GetRelativeLuminance(colorB);
        float lighter = Mathf.Max(lumA, lumB);
        float darker = Mathf.Min(lumA, lumB);
        return (lighter + 0.05f) / (darker + 0.05f);
    }

    private static float GetRelativeLuminance(Color c)
    {
        float r = ToLinearChannel(c.r);
        float g = ToLinearChannel(c.g);
        float b = ToLinearChannel(c.b);
        return 0.2126f * r + 0.7152f * g + 0.0722f * b;
    }

    private static float ToLinearChannel(float channel)
    {
        float clamped = Mathf.Clamp01(channel);
        return clamped <= 0.03928f
            ? clamped / 12.92f
            : Mathf.Pow((clamped + 0.055f) / 1.055f, 2.4f);
    }

    [Serializable]
    private sealed class AxeReport
    {
        public AxeViolation[] violations;
    }

    [Serializable]
    private sealed class AxeViolation
    {
        public string id;
        public string impact;
    }
}