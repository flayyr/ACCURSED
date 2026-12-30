#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using UnityEngine;

public class UITemplateCoordinationTests
{
    [Test]
    public void OverlappingScreensKeepPauseAndRestoreFocus()
    {
        float originalTimeScale = Time.timeScale;
        GameObject manager = new GameObject("UI coordination test");
        GameObject first = new GameObject("First screen");
        GameObject second = new GameObject("Second screen");
        try
        {
            GlobalUIController coordinator = manager.AddComponent<GlobalUIController>();
            second.transform.SetParent(first.transform);
            Time.timeScale = 0.5f;

            coordinator.Open(first, null, false, true, first);
            coordinator.Open(second, null, false, true, second);

            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(first.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.IsTrue(second.GetComponent<CanvasGroup>().ignoreParentGroups);
            Assert.IsTrue(coordinator.HasFocus(second));

            coordinator.Close(first);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(coordinator.HasFocus(second));

            coordinator.Close(second);
            Assert.AreEqual(0.5f, Time.timeScale);
            Assert.IsTrue(first.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.IsFalse(second.GetComponent<CanvasGroup>().ignoreParentGroups);

            coordinator.Open(first, null, false, true, first);
            coordinator.SetGamePaused(true);
            coordinator.Close(first);
            Assert.AreEqual(0f, Time.timeScale);

            coordinator.Open(first, null, false, true, first);
            coordinator.SetGamePaused(false);
            Assert.AreEqual(0f, Time.timeScale);
            coordinator.Close(first);
            Assert.AreEqual(1f, Time.timeScale);
        }
        finally
        {
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(manager);
            Time.timeScale = originalTimeScale;
        }
    }

    [Test]
    public void UIControlBlockPreservesExternalControlRequests()
    {
        GameObject player = new GameObject("UI control test");
        try
        {
            PlayerData data = player.AddComponent<PlayerData>();
            data.SetUIControlBlocked(true);
            data.SetControlEnabled(true);
            Assert.IsFalse(data.controlEnabled);

            data.SetControlEnabled(false);
            data.SetUIControlBlocked(false);
            Assert.IsFalse(data.controlEnabled);

            data.SetControlEnabled(true);
            Assert.IsTrue(data.controlEnabled);
        }
        finally
        {
            Object.DestroyImmediate(player);
        }
    }
}
#endif
