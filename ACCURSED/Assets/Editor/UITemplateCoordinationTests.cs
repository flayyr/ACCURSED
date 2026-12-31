#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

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

    [Test]
    public void SettingsTakesFocusAndRestoresItsParent()
    {
        float originalTimeScale = Time.timeScale;
        GlobalUIController previous = GlobalUIController.Instance;
        GameObject manager = new GameObject("UI coordination test");
        GameObject parent = new GameObject("Parent screen");
        GameObject spawnerObject = new GameObject("Settings spawner");
        GameObject prefab = new GameObject("Settings prefab", typeof(Canvas), typeof(SettingsMenuNavigator));
        GameObject spawned = null;
        try
        {
            GlobalUIController coordinator = manager.AddComponent<GlobalUIController>();
            typeof(GlobalUIController).GetField("coordinateUI", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(coordinator, true);
            typeof(GlobalUIController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { coordinator });

            SettingsPrefabSpawner spawner = spawnerObject.AddComponent<SettingsPrefabSpawner>();
            spawner.settingsPrefab = prefab;
            spawner.destroyOnClose = false;
            coordinator.Open(parent, null, false, false, parent);
            Time.timeScale = 0.5f;

            spawner.OpenSettings();
            spawned = (GameObject)typeof(SettingsPrefabSpawner)
                .GetField("settingsInstance", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spawner);
            Assert.IsTrue(coordinator.HasFocus(spawner));
            Assert.IsTrue(coordinator.ContainsFocus(spawned.transform));
            Assert.IsFalse(parent.GetComponent<CanvasGroup>().interactable);
            Assert.AreEqual(0f, Time.timeScale);

            typeof(SettingsPrefabSpawner).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(spawner, null);
            Assert.AreEqual(0f, Time.timeScale);
            spawner.CloseSettings();
            Assert.IsTrue(coordinator.HasFocus(parent));
            Assert.IsTrue(parent.GetComponent<CanvasGroup>().interactable);
            Assert.AreEqual(0.5f, Time.timeScale);

            typeof(SettingsPrefabSpawner).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(spawner, null);
            Assert.AreEqual(0.5f, Time.timeScale);
        }
        finally
        {
            if (spawned != null)
                Object.DestroyImmediate(spawned);
            Object.DestroyImmediate(spawnerObject);
            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(parent);
            Object.DestroyImmediate(manager);
            typeof(GlobalUIController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { previous });
            Time.timeScale = originalTimeScale;
        }
    }

    [Test]
    public void HeldDpadContinuesToRequestNavigation()
    {
        Gamepad previous = Gamepad.current;
        Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
        try
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.DpadDown));
            InputSystem.Update();
            MethodInfo down = typeof(EscMenuNavigation).Assembly.GetType("UINavigationInput")
                .GetMethod("Down", BindingFlags.Public | BindingFlags.Static);
            Assert.IsTrue((bool)down.Invoke(null, null));
            InputSystem.Update();
            Assert.IsFalse(gamepad.dpad.down.wasPressedThisFrame);
            Assert.IsTrue((bool)down.Invoke(null, null));
        }
        finally
        {
            InputSystem.RemoveDevice(gamepad);
            if (previous != null)
                previous.MakeCurrent();
        }
    }

    [Test]
    public void EastCancelsScreensButDoesNotOpenMenuByDefault()
    {
        Gamepad previousGamepad = Gamepad.current;
        GlobalUIController previousCoordinator = GlobalUIController.Instance;
        GameObject manager = new GameObject("UI coordination test");
        GameObject screen = new GameObject("Screen");
        Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
        try
        {
            if (SettingsControllerBindingManager.GetRuntimeControl(SettingsKeybindAction.Menu) == gamepad.buttonEast ||
                SettingsControllerBindingManager.GetRuntimeControl(SettingsKeybindAction.Interact) == gamepad.buttonEast)
                Assert.Ignore("The saved controller bindings assign East to Menu or Interact.");

            GlobalUIController coordinator = manager.AddComponent<GlobalUIController>();
            typeof(GlobalUIController).GetField("coordinateUI", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(coordinator, true);
            typeof(GlobalUIController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { coordinator });

            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.East));
            InputSystem.Update();
            Assert.IsFalse(GlobalUIController.BackPressed());
            coordinator.Open(screen, null, false, false, screen);
            Assert.IsTrue(GlobalUIController.BackPressed());
        }
        finally
        {
            InputSystem.RemoveDevice(gamepad);
            if (previousGamepad != null)
                previousGamepad.MakeCurrent();
            Object.DestroyImmediate(screen);
            Object.DestroyImmediate(manager);
            typeof(GlobalUIController).GetProperty("Instance").GetSetMethod(true)
                .Invoke(null, new object[] { previousCoordinator });
        }
    }
}
#endif
