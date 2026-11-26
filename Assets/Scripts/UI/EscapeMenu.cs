using SIGGD.Save;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class EscapeMenu : MonoBehaviour
{
    [SerializeField] private Button quitButton;
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Button craftingButton;
    [SerializeField] private Button viewAudioLogsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Canvas canvas;
    private bool isEnabled;

    void Start()
    {
        quitButton.onClick.AddListener(LoadMainMenu);
        inventoryButton.onClick.AddListener(() =>
        {
            ShowInventory(true);
        });
        craftingButton.onClick.AddListener(() =>
        {
            ShowCraftingMenu(true);
        });
        settingsButton.onClick.AddListener(() =>
        {
            ShowSettingsMenu(true);
        });
        //viewAudioLogsButton.onClick.AddListener(() =>
        //{
        //    ShowAudioLogMenu(true);
        //});
        canvas.enabled = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab) && PlayerID.Instance.IsAlive && !TutorialPopup.IsOpen)
        {
            ShowEscapeMenu(!canvas.enabled);
        }
    }

    public void ShowEscapeMenu(bool enable)
    {
        // Hide other menus for both cases
        ShowInventory(false);
        ShowCraftingMenu(false);
        ShowSettingsMenu(false);
        if (enable)
        {
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = true;
            canvas.enabled = true;
            isEnabled = true;
            ObjectPlacer.Instance.ExitPlacementMode();
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            canvas.enabled = false;
            isEnabled = false;
            
        }
        PlayerInput.Instance.DebugToggleInput(enable);
        //Cursor.visible = canvas.enabled = isEnabled = enable;
    }

    public void LoadMainMenu()
    {
        // Leaving a gameplay scene → forced save (req. 5), then go to menu.
        SaveManager.Instance?.SaveGameplay(SaveTrigger.SceneExit);
        SceneManager.LoadScene("Main Menu");
    }

    public void ShowInventory(bool enabled)
    {
        if (Inventory.Instance)
        {
            Inventory.Instance.ShowInventory(enabled);
            if (enabled) 
            {
                canvas.enabled = false; // hide escape menu when displaying inventory
            }
        }   
    }

    public void ShowCraftingMenu(bool enabled)
    {
        if (CraftingMenu.Instance)
        {
            CraftingMenu.Instance.ShowCraftingMenu(enabled);
            if (enabled)
            {
                canvas.enabled = false;
            }
        }
    }

    public void ShowAudioLogMenu(bool enabled)
    {
        if (AudioLogMenu.Instance)
        {
            AudioLogMenu.Instance.ShowAudioLogMenu(enabled);
            if (enabled)
            {
                canvas.enabled = false;
            }
        }
    }

    public void ShowSettingsMenu(bool enabled)
    {
        if (SettingsMenu.Instance)
        {
            SettingsMenu.Instance.Show(enabled);
            if (enabled)
            {
                canvas.enabled = false;
            }
        }
    }
}