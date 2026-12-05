using Mirror;
using NUnit.Framework.Interfaces;
using Steamworks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Jobs;
using Unity.Multiplayer.PlayMode;
//using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public class UIController : MonoBehaviour
{
    [Header("Game Title")]
    public GameObject gameTitle;

    [Header("Steam Error Panel")]
    public GameObject steamUnavailablePanel;

    [Header("Menu Buttons")]
    public GameObject menuHostGameButton;
    public GameObject menuJoinGameButton;
    public GameObject menuOptionsButton;
    public GameObject menuCreditsButton;
    public GameObject menuTutorialButton;
    public GameObject menuFeaturesButton;
    public GameObject menuQuitGameButton;

    [Header("Menu Panels")]
    public GameObject menuJoinGamePanel;
    public GameObject menuOptionsPanel;
    public GameObject menuCreditsPanel;
    public GameObject menuTutorialPanel;
    public GameObject menuQuitGamePanel;

    [Header("Room Texts")]
    public TextMeshProUGUI roomName;
    public TextMeshProUGUI waiting;
    public TextMeshProUGUI playersReady;

    [Header("Room Buttons")]
    public GameObject gameRulesButton;
    public GameObject optionsButton;
    public GameObject readyButton;
    public TextMeshProUGUI readyButtonText;
    public GameObject leaveRoomButton;
    public GameObject startGameButton;
    public GameObject inviteButton;

    [Header("Room Panels")]
    public GameObject gameRulesPanel;
    public GameObject optionsPanel;
    public GameObject leaveRoomPanel;
    public GameObject playerList;
    public GameObject playerCardPrefab;
    public List<RoomPlayerCard> playerCards;

    [Header("Join Game Panel Objects")]
    public GameObject enterRoomCodeInputField;
    public GameObject errorMessage;
    public GameObject leaveJoinGamePanel;

    [Header("Options Panel Objects")]
    public Slider _masterVolumeSlider;
    public Slider _musicSlider;
    public Slider _sfxSlider; 
    public Toggle vsyncToggle;
    public Image vsyncToggleImage; 
    public Sprite toggleConfirm;
    public Sprite toggleDeny; 
    Resolution[] allRes;
    List<Resolution> selectedResList = new List<Resolution>();
    public TMP_Dropdown resDropdown;
    public TMP_Dropdown screenModeDropdown;
    public TMP_Dropdown antiAliasingDropdown;
    public Toggle inGameFPSToggle;
    public Image inGameFPSToggleImage;
    public Slider cameraSensitivitySlider;

    [Header("Credits Panel Objects")]
    public GameObject creditsScrollView;
    public GameObject leaveCreditsPanel;

    [Header("Quit Game Panel Objects")]
    public GameObject confirmQuitGame;
    public GameObject leaveQuitGamePanel;

    [Header("GameRules Panel Objects")]
    public GameObject leaveGameRulesPanel;

    [Header("Leave Room Panel Objects")]
    public GameObject confirmLeaveRoom;
    public GameObject returnLeaveRoomPanel;

    /*[Header("Test Panels")]
    public GameObject spellPanel;
    public GameObject createSpellPanel;
    public GameObject editSpellPanel;
    public Spell spellToEquip;
    public Button[] equipSlotButtons;
    public TMP_Text[] equipSlotTexts;
    public SpellCaster caster;
    public TMP_InputField spellNameInput;
    public TextMeshProUGUI spellNameText;
    public TextMeshProUGUI spellCooldownText;
    public GameObject spellPage;
    public GameObject runePage;
    public GameObject spellsInventoryPageButton;
    public GameObject runesInventoryPageButton;*/

    [HideInInspector]
    public ConfigData data;
    public PlayerUI playerUI;
    public GameObject sharedUI;
    /*public HexGrid activeGrid;
    public SpellNodeDescription spellNodeDescription;
    Spell activeSpell;
    public SpellNodeInterface selectedNode;*/
    bool loaded;
    void Awake()
    {
        UiMenuSetup();
    }

    void Start()
    {
        GameManager.Instance.uiController = this;
        ResolutionDropdown();
        ScreenModeDropdown();
        AntiAliasingDropdown();
        // sempre deixar comentado, só usar se quiser apagar o save, depois comente denovo
        //File.Delete(Application.persistentDataPath + "/configSave.json");


        /*if (File.Exists(Application.persistentDataPath + "/configSave.json"))
        {
            SaveManager.LoadConfig();
        }
        else
        {
            data = new ConfigData(0, 0, 0f, -15f, -15f, false);
            SaveManager.SaveConfig();
        }*/
        loaded = false;
        data = SaveManager.LoadConfig(ref loaded);
        if (!loaded)
        {
            SaveManager.SaveConfig(data);
        }
        if (cameraSensitivitySlider != null)
        {
            cameraSensitivitySlider.minValue = 0.5f;
            cameraSensitivitySlider.maxValue = 2f;
        }
        ConfigUpdate();
        if (vsyncToggle != null)
        {
            vsyncToggle.onValueChanged.RemoveAllListeners();
            vsyncToggle.onValueChanged.AddListener(ChangeVsyncToggle);
        }
        if (inGameFPSToggle != null)
        {
            inGameFPSToggle.onValueChanged.RemoveAllListeners();
            inGameFPSToggle.onValueChanged.AddListener(ChangeInGameFPSToggle);
        }

        if (cameraSensitivitySlider != null)
        {
            cameraSensitivitySlider.onValueChanged.RemoveAllListeners();
            cameraSensitivitySlider.onValueChanged.AddListener(ChangeCameraSensitivity);
        }
        if (!AudioController.instance.musicSource.isPlaying)
        {
            AudioController.instance.StartMusic();
        }
    }

    /*public void Update()
    {
        if(Input.GetKeyDown(KeyCode.Tab))
        {
            if(spellPanel.activeSelf)
            {
                if(editSpellPanel.activeSelf)
                {
                    CloseEditSpellHUD();
                }
                else
                {
                    ClosePanel(spellPanel);
                }
            }
            else
            {
                OpenPanel(spellPanel);
                ActivateSpellsInventoryPage();
            }
        }
    }*/
    public void UiMenuSetup()
    {
        if (gameTitle != null)
        {
            gameTitle.SetActive(true);
        }
        if (steamUnavailablePanel != null)
        {
            steamUnavailablePanel.SetActive(false);
        }
        if (menuHostGameButton != null)
        {
            menuHostGameButton.SetActive(true);
        }
        if (menuJoinGameButton != null)
        {
            menuJoinGameButton.SetActive(true);
        }
        if (menuOptionsButton != null)
        {
            menuOptionsButton.SetActive(true);
        }
        if (menuCreditsButton != null)
        {
            menuCreditsButton.SetActive(true);
        }
        if (menuTutorialButton != null)
        {
            menuTutorialButton.SetActive(true);
        }
        if (menuFeaturesButton != null)
        {
            menuFeaturesButton.SetActive(true);
        }
        if (menuQuitGameButton != null)
        {
            menuQuitGameButton.SetActive(true);
        }
        if (menuJoinGamePanel != null)
        {
            menuJoinGamePanel.SetActive(false);
        }
        if (menuOptionsPanel != null)
        {
            menuOptionsPanel.SetActive(false);
        }
        if (menuCreditsPanel != null)
        {
            menuCreditsPanel.SetActive(false);
        }
        if (menuTutorialPanel != null)
        {
            menuTutorialPanel.SetActive(false);
        }
        if (menuQuitGamePanel != null)
        {
            menuQuitGamePanel.SetActive(false);
        }
        if (roomName != null)
        {
            roomName.gameObject.SetActive(true);
            roomObjectsVisible = true;
        }
        if (waiting != null)
        {
            waiting.gameObject.SetActive(true);
        }
        if (playersReady != null)
        {
            playersReady.gameObject.SetActive(true);
        }
        if (gameRulesButton != null)
        {
            gameRulesButton.SetActive(true);
        }
        if (optionsButton != null)
        {
            optionsButton.SetActive(true);
        }
        if (readyButton != null)
        {
            readyButton.SetActive(true);
        }
        if (leaveRoomButton != null)
        {
            leaveRoomButton.SetActive(true);
        }
        if (startGameButton != null)
        {
            startGameButton.SetActive(false);
            /*if(NetworkServer.active)
            {
                startGameButton.GetComponent<SyncedUIElement>().ShowOnlyForHost(false);
            }*/
        }
        if (gameRulesPanel != null)
        {
            gameRulesPanel.SetActive(false);
        }
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        /*if (spellPanel != null)
        {
            spellPanel.SetActive(false);
        }*/
        if(inviteButton != null)
        {
            inviteButton.SetActive(true);
        }
        if(playerList != null)
        {
            playerList.SetActive(true);
            foreach(RoomPlayerCard pc in playerCards)
            {
                pc.gameObject.SetActive(false);
            }
        }
        if(sharedUI != null)
        {
            sharedUI.gameObject.SetActive(true);
        }
    }

    public void ChangeScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void OpenPanel(GameObject panel)
    {
        if (panel.TryGetComponent(out PanelTween panelTween))
        {
            panelTween.Show();
        }
        else
        {
            panel.SetActive(true);
        }
        if (SceneManager.GetActiveScene().name == "Menu")
        {
            IsMenuObjectsVisible(false);
        }
        else if (SceneManager.GetActiveScene().name == "Room")
        {
            IsRoomObjectsVisible(false);
        }
    }

    public void ClosePanel(GameObject panel)
    {
        if (panel.TryGetComponent(out PanelTween panelTween))
        {
            panelTween.Hide(() => OnPanelClosed(panel));
        }
        else
        {
            panel.SetActive(false);
            OnPanelClosed(panel);
        }
    }

    private void OnPanelClosed(GameObject panel)
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName == "Menu")
        {
            if (panel == menuOptionsPanel)
            {
                SaveManager.SaveConfig(data);
            }
            IsMenuObjectsVisible(true);
        }
        else if (sceneName == "Room")
        {
            if (panel == optionsPanel)
            {
                SaveManager.SaveConfig(data);
            }
            IsRoomObjectsVisible(true);
        }
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void IsMenuObjectsVisible(bool state)
    {
        if (gameTitle != null) gameTitle.SetActive(state);
        if (menuHostGameButton != null) menuHostGameButton.SetActive(state);
        if (menuJoinGameButton != null) menuJoinGameButton.SetActive(state);
        if (menuOptionsButton != null) menuOptionsButton.SetActive(state);
        if (menuCreditsButton != null) menuCreditsButton.SetActive(state);
        if (menuTutorialButton != null) menuTutorialButton.SetActive(state);
        if (menuFeaturesButton != null) menuFeaturesButton.SetActive(state);
        if (menuQuitGameButton != null) menuQuitGameButton.SetActive(state);
    }

    public bool roomObjectsVisible;
    public void IsRoomObjectsVisible(bool state)
    {
        roomObjectsVisible = state;
        roomName.gameObject.SetActive(state);
        playersReady.gameObject.SetActive(state);
        gameRulesButton.SetActive(state);
        optionsButton.SetActive(state);
        readyButton.SetActive(state);
        leaveRoomButton.SetActive(state);
        playerList.SetActive(state);
        //startGameButton.SetActive(state);
        //waiting.gameObject.SetActive(state);
        if(state)
        {
            inviteButton.GetComponent<SyncedUIElement>().ShowOnlyForHost(NetworkManager.singleton.GetComponent<RoomManager>().playerList.Count < NetworkManager.singleton.GetComponent<RoomManager>().maxConnections);
            if(NetworkManager.singleton.GetComponent<RoomManager>().allPlayersReady)
            {
                waiting.GetComponent<SyncedUIElement>().ShowOnlyForClients(false);
                startGameButton.GetComponent<SyncedUIElement>().ShowOnlyForHost(true);
            }
            else
            {
                waiting.GetComponent<SyncedUIElement>().ShowForAll(false);
                startGameButton.GetComponent<SyncedUIElement>().HideForAll();
            }
        }
        else
        {
            startGameButton.GetComponent<SyncedUIElement>().HideForAll();
            waiting.GetComponent<SyncedUIElement>().HideForAll();
            inviteButton.GetComponent<SyncedUIElement>().HideForAll();
        }
    }

    public void ChangeMasterVolume()
    {
        float value = _masterVolumeSlider.value;
        float dB = (value == 0f) ? -80f : Mathf.Lerp(-30f, 0f, value / 30f);
        data.master = dB;
        AudioController.instance.ChangeMasterVol(dB);
    }

    public void ChangeMusicVolume()
    {
        float value = _musicSlider.value;
        float dB = (value == 0f) ? -80f : Mathf.Lerp(-30f, 0f, value / 30f); 
        data.music = dB;
        AudioController.instance.ChangeMusicVol(dB);
    }

    public void ChangeSFXVolume()
    {
        float value = _sfxSlider.value;
        float dB = (value == 0f) ? -80f : Mathf.Lerp(-30f, 0f, value / 30f);
        data.sfx = dB;
        AudioController.instance.ChangeSFXVol(dB);
    }

    public void ResolutionDropdown()
    {
        allRes = Screen.resolutions;
        Array.Sort(allRes, (a, b) =>
        {
            int widthComparison = b.width.CompareTo(a.width);
            return widthComparison == 0 ? b.height.CompareTo(a.height) : widthComparison;
        });
        string newRes;
        List<string> resStringList = new List<string>();
        foreach (Resolution res in allRes)
        {
            float aspectRatio = (float)res.width / res.height;
            if (Math.Abs(aspectRatio - 16f / 9f) < 0.01f)
            {
                if (res.width >= 800)
                {
                    newRes = res.width.ToString() + "x" + res.height.ToString();
                    if (!resStringList.Contains(newRes))
                    {
                        resStringList.Add(newRes);
                        selectedResList.Add(res);
                    }
                }
            }
        }
        if (resDropdown != null)
        {
            resDropdown.ClearOptions();
            resDropdown.AddOptions(resStringList);
        }
    }

    public void ChangeRes()
    {
        data.selectedRes = resDropdown.value;
        Screen.SetResolution(selectedResList[data.selectedRes].width, selectedResList[data.selectedRes].height, Screen.fullScreenMode);
    }

    public void ScreenModeDropdown()
    {
        List<string> screenModes = new List<string> { "Fullscreen Mode", "Borderless Mode", "Window Mode" };
        if (screenModeDropdown != null)
        {
            screenModeDropdown.ClearOptions();
            screenModeDropdown.AddOptions(screenModes);
            screenModeDropdown.onValueChanged.AddListener((int index) =>
            {
                if (index == 0)
                {
                    data.screenMode = 0;
                    Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
                }
                else if (index == 1)
                {
                    data.screenMode = 1;
                    Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                }
                else if (index == 2)
                {
                    data.screenMode = 2;
                    Screen.fullScreenMode = FullScreenMode.Windowed;
                }
            });
        }
    }

    public void UpdateVsyncToggleImages(bool isOn)
    {
        vsyncToggleImage.gameObject.SetActive(isOn);
        vsyncToggleImage.sprite = toggleConfirm;
    }

    public void ChangeVsyncToggle(bool isOn)
    {
        QualitySettings.vSyncCount = isOn ? 1 : 0;
        data.vsyncEnabled = isOn;
        UpdateVsyncToggleImages(isOn);
    }

    public void UpdateInGameFPSToggleImages(bool isOn)
    {
        if (inGameFPSToggleImage == null) return;

        inGameFPSToggleImage.gameObject.SetActive(isOn);
        inGameFPSToggleImage.sprite = toggleConfirm;
    }

    public void ChangeInGameFPSToggle(bool isOn)
    {
        data.showFPS = isOn;
        UpdateInGameFPSToggleImages(isOn);
    }

    public void ChangeCameraSensitivity(float value)
    {
        data.cameraSensitivityMultiplier = Mathf.Clamp(value, 0.5f, 2f);
    }

    public void ConfigUpdate()
    {
        if (resDropdown != null)
        {
            resDropdown.value = data.selectedRes;
        }
        if (screenModeDropdown != null)
        {
            screenModeDropdown.value = data.screenMode;
        }
        if (antiAliasingDropdown != null)
        {
            antiAliasingDropdown.SetValueWithoutNotify(data.antiAliasing);
        }
        ApplyAntiAliasing(data.antiAliasing);
        AudioController.instance.ChangeMasterVol(data.master);
        if (_masterVolumeSlider != null)
        {
            _masterVolumeSlider.value = Mathf.InverseLerp(-30f, 0f, data.master) * 30f;
        }
        AudioController.instance.ChangeMusicVol(data.music);
        if (_musicSlider != null)
        {
            _musicSlider.value = Mathf.InverseLerp(-30f, 0f, data.music) * 30f;
        }
        AudioController.instance.ChangeSFXVol(data.sfx);
        if (_sfxSlider != null)
        {
            _sfxSlider.value = Mathf.InverseLerp(-30f, 0f, data.sfx) * 30f;
        }
        if (vsyncToggle != null)
        {
            vsyncToggle.isOn = data.vsyncEnabled;
            QualitySettings.vSyncCount = data.vsyncEnabled ? 1 : 0;
            UpdateVsyncToggleImages(data.vsyncEnabled);
        }
        if (inGameFPSToggle != null)
        {
            inGameFPSToggle.SetIsOnWithoutNotify(data.showFPS);
            UpdateInGameFPSToggleImages(data.showFPS);
        }
        if (cameraSensitivitySlider != null)
        {
            cameraSensitivitySlider.minValue = 0.5f;
            cameraSensitivitySlider.maxValue = 2f;
            cameraSensitivitySlider.SetValueWithoutNotify(data.cameraSensitivityMultiplier);
        }
    }

    public void StartGame()
    {
        NetworkManager.singleton.GetComponent<RoomManager>().GoToGameScene();
    }

    public void CreateRoom()
    {
        if (!SteamManager.Initialized)
        {
            ShowSteamUnavailableMessage();
            return;
        }
        if (SteamLobby.instance == null) return;
        SteamLobby.instance.HostLobby();
    }

    public void LeaveRoom()
    {
        SteamLobby.instance.LeaveLobby();
    }

    /*public void EnterRoomCode(string roomCode)
    {
        NetworkManager.singleton.networkAddress = roomCode;
        NetworkManager.singleton.StartClient();
    }*/

    public void ReadyOrNotButton()
    {
        foreach(NetworkRoomPlayer rp in NetworkManager.singleton.GetComponent<NetworkRoomManager>().roomSlots)
        {
            if(rp.isOwned && rp.isLocalPlayer)
            {
                if(!rp.readyToBegin)
                {
                    readyButtonText.text = "Cancel";
                }
                else
                {
                    readyButtonText.text = "Ready";
                }
                rp.CmdChangeReadyState(!rp.readyToBegin);
            }
        }
    }

    bool playerCardCreated = false;
    public void UpdatePlayerList()
    {
        if(SceneManager.GetActiveScene().name != "Room")
        {
            return;
        }
        if(!playerCardCreated)
        {
            CreateHostPlayerCard();
        }
        if(playerCards.Count < NetworkManager.singleton.GetComponent<RoomManager>().playerList.Count)
        {
            CreateClientPlayerCard();
        }
        else if (playerCards.Count > NetworkManager.singleton.GetComponent<RoomManager>().playerList.Count)
        {
            if (Utils.IsSceneActive(NetworkManager.singleton.GetComponent<RoomManager>().RoomScene))
            {
                RemovePlayerCard();
            }
        }
        else
        {
            UpdatePlayerCard();
        }
    }
    public void CreateHostPlayerCard()
    {
        foreach (RoomPlayer rp in NetworkManager.singleton.GetComponent<RoomManager>().playerList)
        {
            RoomPlayerCard pc = Instantiate(playerCardPrefab, playerList.transform).GetComponent<RoomPlayerCard>();
            pc.playerName = rp.playerName;
            pc.connectionID = rp.connectionID;
            pc.playerSteamID = rp.playerSteamID;
            pc.SetPlayerValues();
            playerCards.Add(pc);
        }
        playerCardCreated = true;
    }
    public void CreateClientPlayerCard()
    {
        foreach (RoomPlayer rp in NetworkManager.singleton.GetComponent<RoomManager>().playerList)
        {
            if(!playerCards.Any(b => b.connectionID == rp.connectionID))
            {
                RoomPlayerCard pc = Instantiate(playerCardPrefab, playerList.transform).GetComponent<RoomPlayerCard>();
                pc.playerName = rp.playerName;
                pc.connectionID = rp.connectionID;
                pc.playerSteamID = rp.playerSteamID;
                pc.SetPlayerValues();
                playerCards.Add(pc);
            }
        }
    }

    public void RemovePlayerCard()
    {
        List<RoomPlayerCard> playerCardsToRemove = new List<RoomPlayerCard>();
        foreach (RoomPlayerCard pc in playerCards)
        {
            if (!NetworkManager.singleton.GetComponent<RoomManager>().playerList.Any(b => b.connectionID == pc.connectionID))
            {
                playerCardsToRemove.Add(pc);
            }
        }
        if(playerCardsToRemove.Count > 0)
        {
            foreach(RoomPlayerCard pc in playerCardsToRemove)
            {
                playerCards.Remove(pc);
                Destroy(pc.gameObject);
            }
        }
    }

    public void UpdatePlayerCard()
    {
        foreach (RoomPlayer rp in NetworkManager.singleton.GetComponent<RoomManager>().playerList)
        {
            foreach(RoomPlayerCard pc in playerCards)
            {
                if(rp.connectionID == pc.connectionID)
                {
                    pc.playerName = rp.playerName;
                    pc.SetPlayerValues();
                    pc.SwitchReadyIcon(rp.readyToBegin);
                }
            }
        }
    }

    public void OpenSteamFriendsList()
    {
        if(SteamManager.Initialized)
        {
            SteamFriends.ActivateGameOverlay("friends");
        }
    }

    public void AntiAliasingDropdown()
    {
        if (antiAliasingDropdown == null) return;

        List<string> antiAliasingOptions = new List<string>{"No Anti-aliasing", "FXAA", "SMAA", "TAA"};
        antiAliasingDropdown.ClearOptions();
        antiAliasingDropdown.AddOptions(antiAliasingOptions);
        antiAliasingDropdown.onValueChanged.RemoveAllListeners();
        antiAliasingDropdown.onValueChanged.AddListener(ChangeAntiAliasing);
    }

    private void ApplyAntiAliasing(int index)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null) return;

        UniversalAdditionalCameraData cameraData = mainCamera.GetUniversalAdditionalCameraData();

        cameraData.antialiasing = index switch
        {
            0 => AntialiasingMode.None,
            1 => AntialiasingMode.FastApproximateAntialiasing,
            2 => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            3 => AntialiasingMode.TemporalAntiAliasing,
            _ => AntialiasingMode.None
        };
    }

    public void ChangeAntiAliasing(int index)
    {
        data.antiAliasing = index;
        ApplyAntiAliasing(index);
    }

    public void ShowSteamUnavailableMessage()
    {
        if (steamUnavailablePanel != null)
        {
            steamUnavailablePanel.SetActive(true);
        }
    }

    public void CloseSteamUnavailableMessage()
    {
        if (steamUnavailablePanel != null)
        {
            steamUnavailablePanel.SetActive(false);
        }
    }

    /* public void OpenEditSpellHUD(Spell spell)
     {
         createSpellPanel.gameObject.SetActive(false);
         editSpellPanel.gameObject.SetActive(true);

         if (activeGrid != null)
         {
             activeGrid.gameObject.SetActive(false);
         }

         activeGrid = spell.grid;
         activeGrid.gameObject.SetActive(true);

         SetActiveSpell(spell);
     }

     void SetActiveSpell(Spell spell)
     {
         if (activeSpell != null)
         {
             activeSpell.OnSpellUpdated -= RefreshSpellInfo;
         }
         activeSpell = spell;
         if (activeSpell == null) return;
         spellNameInput.onValueChanged.RemoveAllListeners();
         spellNameInput.text = activeSpell.spellName;
         spellNameInput.onValueChanged.AddListener(OnSpellNameChanged);
         RefreshSpellInfo();
         activeSpell.OnSpellUpdated += RefreshSpellInfo;
     }

     void OnSpellNameChanged(string newName)
     {
         if (activeSpell == null) return;
         if (string.IsNullOrWhiteSpace(newName)) return;

         activeSpell.spellName = newName;
         activeSpell.OnSpellUpdated?.Invoke();
         for (int i = 0; i < caster.equippedSpells.Length; i++)
         {
             if (caster.equippedSpells[i] == activeSpell)
             {
                 equipSlotTexts[i].text = newName;
                 break;
             }
         }
     }

     void UpdateAllEquippedSlots()
     {
         if (caster == null) return;

         for (int i = 0; i < equipSlotTexts.Length; i++)
         {
             equipSlotTexts[i].text = caster.IsSlotValid(i)
                 ? caster.equippedSpells[i].spellName
                 : "Spell Slot " + (i + 1);
         }
     }

     void RefreshSpellInfo()
     {
         if (activeSpell == null) return;
         spellCooldownText.text = "Cooldown: " + activeSpell.SpellCooldown.ToString("0.0") + "s";
     }

     public void CloseEditSpellHUD()
     {
         editSpellPanel.gameObject.SetActive(false);
         spellNameInput.onValueChanged.RemoveAllListeners();
         spellNodeDescription.HideDescription();

         if (activeSpell != null)
             activeSpell.OnSpellUpdated -= RefreshSpellInfo;

         activeSpell = null;
         selectedNode = null;

         createSpellPanel.gameObject.SetActive(true);
         UpdateAllEquippedSlots();
     }

     public void StartEquipSpell(Spell spell)
     {
         spellToEquip = spell;
     }

     public void EquipSpellToSlot(int index)
     {
         if (spellToEquip == null) return;
         if (caster.equippedSpells[index] == spellToEquip)
         {
             spellToEquip = null;
             return;
         }

         for (int i = 0; i < caster.equippedSpells.Length; i++)
         {
             if (caster.equippedSpells[i] == spellToEquip)
             {
                 caster.equippedSpells[i] = null;
                 equipSlotTexts[i].text = "Spell Slot " + (i + 1);
             }
         }

         caster.equippedSpells[index] = spellToEquip;
         equipSlotTexts[index].text = spellToEquip.spellName;

         spellToEquip = null;

         var inventory = FindFirstObjectByType<SpellInventoryUI>();
         if (inventory != null)
         {
             inventory.DeselectAllCards();
         }
     }

     public void OnSpellNameInputSelected(string currentText)
     {
         if (string.IsNullOrEmpty(currentText))
         {
             if (spellNameInput.placeholder != null)
             {
                 spellNameInput.placeholder.gameObject.SetActive(false);
             }
         }
     }

     public void OnSpellNameInputDeselected(string currentText)
     {
         if (string.IsNullOrEmpty(currentText))
         {
             if (spellNameInput.placeholder != null)
             {
                 spellNameInput.placeholder.gameObject.SetActive(true);
             }
         }
     }

     public void ActivateRunesInventoryPage()
     {
         spellsInventoryPageButton.GetComponent<Image>().color = Color.grey;
         spellPage.SetActive(false);

         runesInventoryPageButton.GetComponent<Image>().color = Color.white;
         runePage.SetActive(true);
     }

     public void ActivateSpellsInventoryPage()
     {
         runesInventoryPageButton.GetComponent<Image>().color = Color.grey;
         runePage.SetActive(false);

         spellsInventoryPageButton.GetComponent<Image>().color = Color.white;
         spellPage.SetActive(true);
     }*/
}
