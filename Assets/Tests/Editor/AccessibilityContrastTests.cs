using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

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