using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

using Unity.Scripting.LifecycleManagement;
using TMPro;
using UnityEngine.EventSystems;
[AutoStaticsCleanup]
public partial class InputManager : MonoBehaviour
{
    public static InputManager instance;
    private GameInputAction input;

    public event Action ToggleExperiment;
    public event Action ToggleInventory;
    public event Action ToggleJournal;
    public event Action SkipTutorial;
    public event Action TogglePause;
    public event Action ToggleShop;
    public event Action SnapToFarm;
    public event Action ToggleGoal;
    public event Action ToggleMap;
    public event Action Close;
    public event Action<int> SelectHotbarSlot;
    public Vector2 Movemenent => input.Player.Move.ReadValue<Vector2>();
    public bool IsSkippingTutorial => input.Player.SkipTutorial.IsPressed();
    public bool IsSprinting => input.Player.Sprint.IsPressed();
    private InputActionRebindingExtensions.RebindingOperation rebindingOperation;
    private bool isTyping;

    void Awake()
    {
        instance = this;
        input = new GameInputAction();

        string savedBindings = PlayerPrefs.GetString("InputBindings", "");

        if (!string.IsNullOrEmpty(savedBindings))
            input.asset.LoadBindingOverridesFromJson(savedBindings);
    }
    void Update()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        bool typing = selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;

        if (typing == isTyping) return;
        isTyping = typing;

        if (typing)
        {
            input.Player.Disable();
            input.Hotbar.Disable();
        }
        else
        {
            input.Player.Enable();
            input.Hotbar.Enable();
        }
    }
    public void RebindAction(string actionPath, Action<string> onComplete = null, int bindingIndex = -1)
    {
        InputAction action = input.asset.FindAction(actionPath);

        if (action == null)
        {
            Debug.LogError("Not found :(");
            return;
        }

        rebindingOperation?.Cancel();
        action.Disable();

        rebindingOperation = action.PerformInteractiveRebinding(bindingIndex)
        .WithCancelingThrough("<Keyboard>/escape")
        .OnComplete(operation =>
        {
            action.Enable();

            string binding = bindingIndex < 0 ? action.GetBindingDisplayString() : action.GetBindingDisplayString(bindingIndex);

            input.asset.SaveBindingOverridesAsJson();

            PlayerPrefs.SetString(
                "InputBindings",
                input.asset.SaveBindingOverridesAsJson()
            );

            PlayerPrefs.Save();

            operation.Dispose();
            rebindingOperation = null;

            onComplete?.Invoke(binding);
        })
        .OnCancel(operation =>
        {
            action.Enable();
            operation.Dispose();
            rebindingOperation = null;
        });
        rebindingOperation.Start();
    }

    public string GetBinding(string actionPath, int bindingIndex = -1)
    {
        InputAction action = input.asset.FindAction(actionPath);
        return bindingIndex < 0 ? action?.GetBindingDisplayString() : action?.GetBindingDisplayString(bindingIndex);
    }
    public void ResetBinding()
    {
        rebindingOperation?.Cancel();
        input.asset.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey("InputBindings");
        PlayerPrefs.Save();
    }

    void OnEnable()
    {
        input.Player.Enable();
        input.Hotbar.Enable();

        input.Player.ToggleExperiment.performed += OnToggleExperiment;
        input.Player.ToggleInventory.performed += OnToggleInventory;
        input.Player.ToggleJournal.performed += OnToggleJournal;
        input.Player.SkipTutorial.performed += OnSkipTutorial;
        input.Player.TogglePause.performed += OnTogglePause;
        input.Player.ToggleShop.performed += OnToggleShop;
        input.Player.ToggleGoal.performed += OnToggleGoal;
        input.Player.SnapToFarm.performed += OnSnapToFarm;
        input.Player.ToggleMap.performed += OnToggleMap;
        input.Player.Close.performed += OnClose;

        input.Hotbar.Slot1.performed += OnSlot1;
        input.Hotbar.Slot2.performed += OnSlot2;
        input.Hotbar.Slot3.performed += OnSlot3;
        input.Hotbar.Slot4.performed += OnSlot4;
        input.Hotbar.Slot5.performed += OnSlot5;
        input.Hotbar.Slot6.performed += OnSlot6;
        input.Hotbar.Slot7.performed += OnSlot7;
        input.Hotbar.Slot8.performed += OnSlot8;
        input.Hotbar.Slot9.performed += OnSlot9;
        input.Hotbar.Slot0.performed += OnSlot0;
    }
    void OnDisable()
    {
        input.Hotbar.Slot1.performed -= OnSlot1;
        input.Hotbar.Slot2.performed -= OnSlot2;
        input.Hotbar.Slot3.performed -= OnSlot3;
        input.Hotbar.Slot4.performed -= OnSlot4;
        input.Hotbar.Slot5.performed -= OnSlot5;
        input.Hotbar.Slot6.performed -= OnSlot6;
        input.Hotbar.Slot7.performed -= OnSlot7;
        input.Hotbar.Slot8.performed -= OnSlot8;
        input.Hotbar.Slot9.performed -= OnSlot9;
        input.Hotbar.Slot0.performed -= OnSlot0;

        input.Player.Close.performed -= OnClose;
        input.Player.ToggleMap.performed -= OnToggleMap;
        input.Player.ToggleGoal.performed -= OnToggleGoal;
        input.Player.SnapToFarm.performed -= OnSnapToFarm;
        input.Player.ToggleShop.performed -= OnToggleShop;
        input.Player.TogglePause.performed -= OnTogglePause;
        input.Player.SkipTutorial.performed -= OnSkipTutorial;
        input.Player.ToggleJournal.performed -= OnToggleJournal;
        input.Player.ToggleInventory.performed -= OnToggleInventory;
        input.Player.ToggleExperiment.performed -= OnToggleExperiment;


        input.Player.Disable();
        input.Hotbar.Disable();
        rebindingOperation?.Cancel();
    }

    void OnDestroy()
    {
        input.Dispose();
    }
    public IEnumerable<InputAction> Getactions()
    {
        if (input == null) yield break;
        yield return input.Player.Move;
        yield return input.Player.Sprint;
        yield return input.Player.ToggleMap;
        yield return input.Player.ToggleGoal;
        yield return input.Player.SnapToFarm;
        yield return input.Player.ToggleShop;
        yield return input.Player.TogglePause;
        yield return input.Player.SkipTutorial;
        yield return input.Player.ToggleJournal;
        yield return input.Player.ToggleInventory;
        yield return input.Player.ToggleExperiment;
    }
    private void OnToggleExperiment(InputAction.CallbackContext ctx) => ToggleExperiment?.Invoke();
    private void OnToggleInventory(InputAction.CallbackContext ctx) => ToggleInventory?.Invoke();
    private void OnToggleJournal(InputAction.CallbackContext ctx) => ToggleJournal?.Invoke();
    private void OnSkipTutorial(InputAction.CallbackContext ctx) => SkipTutorial?.Invoke();
    private void OnTogglePause(InputAction.CallbackContext ctx) => TogglePause?.Invoke();
    private void OnSlot1(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(1);
    private void OnSlot2(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(2);
    private void OnSlot3(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(3);
    private void OnSlot4(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(4);
    private void OnSlot5(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(5);
    private void OnSlot6(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(6);
    private void OnSlot7(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(7);
    private void OnSlot8(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(8);
    private void OnSlot9(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(9);
    private void OnSlot0(InputAction.CallbackContext ctx) => SelectHotbarSlot?.Invoke(0);
    private void OnToggleShop(InputAction.CallbackContext ctx) => ToggleShop?.Invoke();
    private void OnToggleGoal(InputAction.CallbackContext ctx) => ToggleGoal?.Invoke();
    private void OnSnapToFarm(InputAction.CallbackContext ctx) => SnapToFarm?.Invoke();
    private void OnToggleMap(InputAction.CallbackContext ctx) => ToggleMap?.Invoke();
    private void OnClose(InputAction.CallbackContext ctx) => Close?.Invoke();
}