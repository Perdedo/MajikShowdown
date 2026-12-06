#if UNITY_EDITOR
using UnityEditor;
#endif

using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public class PlayerUI : NetworkBehaviour
{
    [Header("Shop")]
    [SerializeField] private GameObject shopPanel;
    public bool IsShopOpen => shopPanel != null && shopPanel.activeSelf;

    [Header("Currency")]
    [SerializeField] private TMP_Text moneyText;

    [Header("Horde Timer")]
    [SerializeField] private TMP_Text panelTimerText;

    [Header("Rune Pickup")]
    [SerializeField] private RunePickupUI runePickupUI;

    [Header("Test Panels")]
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
    public GameObject runesInventoryPageButton;
    public TextMeshProUGUI[] spellStats;
    public Slider healthSlider;
    public Image[] cooldownFills;

    [Header("Game State Panels")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;
    public GameObject deathPanel;

    [Header("Pause Panels and Objects")]
    public GameObject pausePanel;
    public GameObject optionsPanel;
    public GameObject confirmLeavePanel;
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
    public FPSTest fpsTest;

    [Header("Spell Customization")]
    public SpellVisualDatabase visualDatabase;
    [SerializeField] private GameObject customizationPanel;
    [SerializeField] private Image previewImage;
    [SerializeField] private Image previewButtonImage;
    [SerializeField] private GameObject[] slotVisuals;
    [SerializeField] private Image[] slotIcons;
    [SerializeField] private Button[] colorButtons;
    [SerializeField] private Image[] iconSlots;
    [SerializeField] private Button[] iconButtons;
    [SerializeField] private Image[] cooldownIcons;
    
    [Header("Trigger Spell Selection")]
    public GameObject triggerSpellSelectionPanel;
    public Transform triggerSpellContent;
    public SpellSelectionEntry spellEntryPrefab;

    [HideInInspector]
    public ConfigData data;
    public HexGrid activeGrid;
    public SpellNodeDescription spellNodeDescription;
    Spell activeSpell;
    public SpellNodeInterface selectedNode;
    public SpellInventoryUI inventory;
    public Player myPlayer;
    public PlayerDamageHandler damageHandler;
    public GameObject crosshair;
    [HideInInspector] public bool inGame = false;
    public PopupManager popupManager;

    [Header("Player Name and Ready")]
    public TextMeshPro playerNameText;
    public Image readyImage;
    public Sprite readySprite;
    public Sprite notReadySprite;

    [Header("Ally Cards")]
    public List<AllyCardUI> allyCards = new List<AllyCardUI>();
    public List<AllyCardUI> usedAllyCards = new List<AllyCardUI>();
    //public Transform allyCardsContainer;

    [Header("Spectator")]
    public GameObject spectatorPanel;
    public TMP_Text spectatorPlayerText;
    public TMP_Text spectatorHintText;

    [Header("Network")]
    public bool network = true;
    bool loaded;

    [HideInInspector] public bool canOpenTutorialSpellPanel = false;
    private void Start()
    {
        if(isLocalPlayer || !network)
        {
            GameManager.Instance.uiController.playerUI = this;
        }
        else
        {
            gameObject.SetActive(false);
        }
        if(spellPanel != null)
        {
            spellPanel.SetActive(false);
        }
        if(pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
        if(optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
        if(confirmLeavePanel != null)
        {
            confirmLeavePanel.SetActive(false);
        }
        if(victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
        if(defeatPanel != null)
        {
            defeatPanel.SetActive(false);
        }
        if(deathPanel != null)
        {
            deathPanel.SetActive(false);
        }
        if (shopPanel != null)
        {
            shopPanel.SetActive(false);
        }
        if (spectatorPanel != null)
        {
            spectatorPanel.SetActive(false);
        }
        ResolutionDropdown();
        ScreenModeDropdown();
        AntiAliasingDropdown();
        loaded = true;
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
        InitializeStatsUI();
        healthSlider.maxValue = damageHandler.MaxHealth;
        healthSlider.value = damageHandler.Health;
        if (myPlayer != null)
        {
            UpdateMoneyUI(myPlayer.Money);
        }
        SetupColors();
        SetupIcons();
        UpdateEquipSlotIcons();
        if (isLocalPlayer || !network)
        {
            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsShowing)
            {
                EnableLoadingState();
                LoadingScreenController.Instance.WaitUntilMinimumTime(NotifyGameplayLoaded);
            }
            else
            {
                if (network)
                {
                    myPlayer.gameplayLoaded = true;
                    if (isServer && GameManager.Instance.hordeController != null)
                    {
                        GameManager.Instance.hordeController.Initialize();
                    }
                }
                ResumeGameplay();

                if (TutorialController.Instance != null)
                {
                    TutorialController.Instance.tutorialMissions[TutorialController.Instance.activeMission].StartMission();
                }
            }
        }
    }

    [TargetRpc]
    public void UpdateReady(bool isReady)
    {
        if (isReady)
        {
            readyImage.sprite = readySprite;
        }
        else
        {
            readyImage.sprite = notReadySprite;
        }
    }
    private void Update()
    {
        if (!isLocalPlayer && network) return;
        //UpdateHealthUI();
        UpdateCooldownFills();
        UpdateCooldownIcon();
    }

    public void OpenPanel(GameObject panel)
    {
        ShowAnimatedPanel(panel);
    }

    public void ClosePanel(GameObject panel)
    {
        HideAnimatedPanel(panel, () =>
        {
            if (panel == optionsPanel)
            {
                SaveManager.SaveConfig(data);
            }
        });
    }

    private void ShowAnimatedPanel(GameObject panel)
    {
        if (panel == null) return;

        if (panel != shopPanel)
        {
            CloseShopIfOpen();
        }

        if (panel.TryGetComponent(out PanelTween panelTween))
        {
            panelTween.Show();
        }
        else
        {
            panel.SetActive(true);
        }
    }

    private void CloseShopIfOpen()
    {
        if (shopPanel == null || !shopPanel.activeSelf) return;

        HideAnimatedPanel(shopPanel);
    }

    private void HideAnimatedPanel(GameObject panel, Action onComplete = null)
    {
        if (panel.TryGetComponent(out PanelTween panelTween))
        {
            panelTween.Hide(onComplete);
        }
        else
        {
            panel.SetActive(false);
            onComplete?.Invoke();
        }
    }

    public void UpdateVsyncToggleImages(bool isOn)
    {
        if (vsyncToggleImage == null) return;

        vsyncToggleImage.gameObject.SetActive(isOn);
        vsyncToggleImage.sprite = toggleConfirm;
    }

    public void ChangeVsyncToggle(bool isOn)
    {
        QualitySettings.vSyncCount = isOn ? 1 : 0;
        data.vsyncEnabled = isOn;
        UpdateVsyncToggleImages(isOn);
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
        float sensitivity = Mathf.Clamp(data.cameraSensitivityMultiplier, 0.5f, 2f);
        data.cameraSensitivityMultiplier = sensitivity;

        if (inGameFPSToggle != null)
        {
            inGameFPSToggle.SetIsOnWithoutNotify(data.showFPS);
            UpdateInGameFPSToggleImages(data.showFPS);
        }

        if (cameraSensitivitySlider != null)
        {
            cameraSensitivitySlider.minValue = 0.5f;
            cameraSensitivitySlider.maxValue = 2f;
            cameraSensitivitySlider.SetValueWithoutNotify(sensitivity);
        }

        if (myPlayer != null)
        {
            myPlayer.SetCameraSensitivityMultiplier(sensitivity);
        }

        UpdateFPSVisibility();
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

    public void AntiAliasingDropdown()
    {
        if (antiAliasingDropdown == null) return;

        List<string> antiAliasingOptions = new List<string> { "No Anti-aliasing", "FXAA", "SMAA", "TAA" };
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
        UpdateFPSVisibility();
    }

    public void ChangeCameraSensitivity(float value)
    {
        data.cameraSensitivityMultiplier = Mathf.Clamp(value, 0.5f, 2f);

        if (myPlayer != null)
        {
            myPlayer.SetCameraSensitivityMultiplier(data.cameraSensitivityMultiplier);
        }
    }

    private void UpdateFPSVisibility()
    {
        if (fpsTest == null) return;

        fpsTest.SetVisible(data != null && data.showFPS && inGame);
    }

    void UpdateCooldownIcon()
    {
        for (int i = 0; i < caster.equippedSpells.Length; i++)
        {
            Spell spell = caster.equippedSpells[i];

            if (spell == null)
            {
                cooldownIcons[i].enabled = false;
                continue;
            }
            cooldownIcons[i].enabled = true;
            cooldownIcons[i].sprite = visualDatabase.icons[spell.symbolIndex];
            cooldownIcons[i].color = visualDatabase.colors[spell.colorIndex];
        }
    }

    void UpdateCooldownFills()
    {
        for (int i = 0; i < caster.equippedSpells.Length; i++)
        {
            Spell spell = caster.equippedSpells[i];
            if (spell == null)
            {
                cooldownFills[i].fillAmount = 0;
                continue;
            }
            if (spell.onCooldown)
            {
                float remaining = spell.SpellCooldown - spell.cooldownTimer.Timestamp;
                remaining = Mathf.Max(remaining, 0);
                cooldownFills[i].fillAmount = remaining / spell.SpellCooldown;
            }
            else
            {
                cooldownFills[i].fillAmount = 0;
            }
        }
    }

    public void UpdateHealthUI(float hp)
    {
        if (damageHandler == null) return;
        healthSlider.maxValue = damageHandler.MaxHealth;
        healthSlider.value = hp;
        //healthSlider.value = damageHandler.Health;
    }

    public void LeavePauseButton()
    {
        if (!isLocalPlayer && network)
        {
            return;
        }
        HideAnimatedPanel(pausePanel, ResumeGameplay);
    }

    private void ResumeGameplay()
    {
        if ((victoryPanel != null && victoryPanel.activeSelf) || (defeatPanel != null && defeatPanel.activeSelf) || (deathPanel != null && deathPanel.activeSelf))
        {
            EnableUICursor();
            return;
        }
        SetGameplayInput(true);
        EnableGameplayCursor();
        caster.canCast = true;
    }

    void InitializeStatsUI()
    {
        float value = 0f;
        for (int i = 0; i < spellStats.Length; i++)
        {
            if (i != 1)
            {
                spellStats[i].text = FormatStat(value);
            }
            else
            {
                spellStats[i].text = FormatStat(value) + "s";
            }
        }
    }

    public void OpenEditSpellHUD(Spell spell)
    {
        if (!isLocalPlayer && network)
        {
            return;
        }
        if (network)
        {
            CMDdisableSpellColliders(spell.instanceIndex);
        }
        else
        {
            DisableSpellColliders(spell.instanceIndex);
        }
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
    public void DisableSpellColliders(int index)
    {
        foreach(SpellCollider col in SpellColliderManager.Instance.activeSpellColliders)
        {
            if(col.OwnerSpell == caster.spells[index])
            {
                col.OnDeath.RemoveAllListeners();
                col.MarkedToDie = true;
            }
        }
    }
    [Command]
    public void CMDdisableSpellColliders(int index)
    {
        foreach(SpellCollider col in SpellColliderManager.Instance.activeSpellColliders)
        {
            if(col.OwnerSpell == caster.spells[index])
            {
                col.OnDeath.RemoveAllListeners();
                col.MarkedToDie = true;
            }
        }
    }

    void SetActiveSpell(Spell spell)
    {
        if (!isLocalPlayer && network)
        {
            return;
        }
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
        RefreshCustomizationPreview();
    }

    void OnSpellNameChanged(string newName)
    {
        if (!isLocalPlayer && network)
        {
            return;
        }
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
        if (!isLocalPlayer && network)
        {
            return;
        }
        if (caster == null) return;

        for (int i = 0; i < equipSlotTexts.Length; i++)
        {
            equipSlotTexts[i].text = caster.IsSlotValid(i)
                ? caster.equippedSpells[i].spellName
                : "Slot " + (i + 1);
        }
    }

    public void UpdateEquipSlotIcons()
    {
        for (int i = 0; i < caster.equippedSpells.Length; i++)
        {
            Spell spell = caster.equippedSpells[i];
            if (spell == null)
            {
                slotVisuals[i].transform.GetChild(2).gameObject.SetActive(false);
                continue;
            }
            slotVisuals[i].transform.GetChild(2).gameObject.SetActive(true);
            slotIcons[i].sprite = visualDatabase.icons[spell.symbolIndex];
            slotIcons[i].color = visualDatabase.colors[spell.colorIndex];
        }
    }

    string FormatStat(float value)
    {
        if (float.IsInfinity(value)) return value > 0 ? "+\u221E" : "-\u221E";
        if (float.IsNaN(value)) return "NaN";
        return value.ToString("F1");
    }

    void RefreshSpellInfo()
    {
        if (!isLocalPlayer && network) return;
        if (activeSpell == null) return;
        spellCooldownText.text = FormatStat(activeSpell.SpellCooldown) + "s";
        if (activeSpell.coreNode == null)
        {
            InitializeStatsUI();
            return;
        }

        var stats = activeSpell.coreNode.FinalStats;
        spellStats[0].text = FormatStat(stats.Speed);
        spellStats[1].text = FormatStat(stats.Duration) + "s";
        spellStats[2].text = FormatStat(stats.Size);
        spellStats[3].text = FormatStat(stats.Damage);
        spellStats[4].text = FormatStat(stats.Piercing);
        spellStats[5].text = FormatStat(stats.Bounce);
        spellStats[6].text = FormatStat(stats.Knockback);
    }

    public void CloseEditSpellHUD()
    {
        if (!isLocalPlayer && network) return;
        CloseCustomizationPanel();
        if (selectedNode != null)
        {
            selectedNode.SetSelectedVisual(false);
            selectedNode = null;
        }
        editSpellPanel.gameObject.SetActive(false);
        spellNameInput.onValueChanged.RemoveAllListeners();
        spellNodeDescription.HideAll();
        if (activeSpell != null) activeSpell.OnSpellUpdated -= RefreshSpellInfo;
        activeSpell = null;
        createSpellPanel.gameObject.SetActive(true);
        UpdateAllEquippedSlots();
    }

    public void StartEquipSpell(Spell spell)
    {
        /*if (!isLocalPlayer && network)
        {
            return;
        }*/
        spellToEquip = spell;
        if(!isServer && network && caster.startingSpellsReady)
        {
            StartCoroutine(WaitStartEquipSpell(spell));
        }
    }

    IEnumerator WaitStartEquipSpell(Spell spell)
    {
        yield return new WaitUntil(() => caster.spells.Exists(s => s.instanceIndex == spell.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready);
        CMDStartEquipSpell(spell.instanceIndex);
    }

    public void UnequipSpell(Spell spell)
    {
        for (int i = 0; i < caster.equippedSpells.Length; i++)
        {
            if (caster.equippedSpells[i] == spell)
            {
                caster.equippedSpells[i] = null;
                equipSlotTexts[i].text = "Slot " + (i + 1);
                UpdateEquipSlotIcons();
            }
        }
    }

    [Command]
    public void CMDStartEquipSpell(int index)
    {
        spellToEquip = caster.spells.Find(s => s.instanceIndex == index);
    }

    public void EquipSpellToSlot(int index)
    {
        /*if (!isLocalPlayer && network)
        {
            return;
        }*/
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
                equipSlotTexts[i].text = "Slot " + (i + 1);
            }
        }
        caster.equippedSpells[index] = spellToEquip;
        equipSlotTexts[index].text = spellToEquip.spellName;
        UpdateEquipSlotIcons();
        if (!isServer && network && caster.startingSpellsReady)
        {
            CMDEquipSpell(index);
        }
        spellToEquip = null;

        if (inventory != null)
        {
            inventory.DeselectAllCards();
        }
    }

    [Command]
    public void CMDEquipSpell(int index)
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
                equipSlotTexts[i].text = "Slot " + (i + 1);
            }
        }

        caster.equippedSpells[index] = spellToEquip;
        equipSlotTexts[index].text = spellToEquip.spellName;
        spellToEquip = null;

        if (inventory != null)
        {
            inventory.DeselectAllCards();
        }
    }

    public void OnSpellNameInputSelected(string currentText)
    {
        if (!isLocalPlayer && network)
        {
            return;
        }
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
        if (!isLocalPlayer && network)
        {
            return;
        }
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
        if (!isLocalPlayer && network)
        {
            return;
        }
        spellsInventoryPageButton.GetComponent<Image>().color = Color.grey;
        spellPage.SetActive(false);

        runesInventoryPageButton.GetComponent<Image>().color = Color.white;
        runePage.SetActive(true);
    }

    public void ActivateSpellsInventoryPage()
    {
        // Clear any node selection before leaving the Rune Inventory.
        if (selectedNode != null)
        {
            selectedNode.SetSelectedVisual(false);

            if (selectedNode.linkedDescription != null)
            {
                selectedNode.linkedDescription.HideAll();
            }
            else if (spellNodeDescription != null)
            {
                spellNodeDescription.HideAll();
            }

            selectedNode = null;
        }

        runesInventoryPageButton.GetComponent<Image>().color = Color.grey;
        runePage.SetActive(false);

        spellsInventoryPageButton.GetComponent<Image>().color = Color.white;
        spellPage.SetActive(true);
    }

    void SetGameplayInput(bool state)
    {
        if (state)
        {
            myPlayer.input.actions["Move"].Enable();
            myPlayer.input.actions["Jump"].Enable();
            myPlayer.input.actions["Dash"].Enable();
            myPlayer.input.actions["CastFirstSpell"].Enable();
            myPlayer.input.actions["CastSecondSpell"].Enable();
            myPlayer.input.actions["CastThirdSpell"].Enable();
            myPlayer.input.actions["CastFourthSpell"].Enable();
        }
        else
        {
            myPlayer.input.actions["Move"].Disable();
            myPlayer.input.actions["Jump"].Disable();
            myPlayer.input.actions["Dash"].Disable();
            myPlayer.input.actions["CastFirstSpell"].Disable();
            myPlayer.input.actions["CastSecondSpell"].Disable();
            myPlayer.input.actions["CastThirdSpell"].Disable();
            myPlayer.input.actions["CastFourthSpell"].Disable();
        }
    }

    public void PauseInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (!context.started || IsLoading()) return;
        if (GameManager.Instance.hordeController != null && !GameManager.Instance.hordeController.running) return;

        HandleEscapeInput();
    }

    public void PauseInputFeaturesScene(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (!context.started || IsLoading()) return;
        if (GameManager.Instance.hordeController != null && !GameManager.Instance.hordeController.running) return;

        HandleEscapeInput();
    }

    private void HandleEscapeInput()
    {
        if (TutorialController.Instance != null && TutorialController.Instance.IsPopupOpen) return;

        // 1. Close first the customization panel or trigger spell selection if they are open.
        if (customizationPanel != null && customizationPanel.activeSelf)
        {
            CloseCustomizationPanel();
            EnableUICursor();
            return;
        }

        if (triggerSpellSelectionPanel != null && triggerSpellSelectionPanel.activeSelf)
        {
            CloseTriggerSpellSelection();
            EnableUICursor();
            return;
        }

        // 2. Return to the spell inventory if the edit spell panel is open.
        if (editSpellPanel != null && editSpellPanel.activeSelf)
        {
            CloseEditSpellHUD();
            EnableUICursor();
            return;
        }

        // 3. Close the spell panel if it's open and not in the pause menu.
        if (spellPanel != null && spellPanel.activeSelf)
        {
            HideAnimatedPanel(spellPanel, FinishClosingSpellPanel);
            return;
        }

        // 4. Close the shop panel if it's open.
        if (IsShopOpen)
        {
            CloseShopPanel();
            return;
        }

        // 5. If Pause is open, check for nested panels and close them first. If none are open, resume gameplay.
        if (pausePanel != null && pausePanel.activeSelf)
        {
            if (confirmLeavePanel != null && confirmLeavePanel.activeSelf)
            {
                ClosePanel(confirmLeavePanel);
                return;
            }

            if (optionsPanel != null && optionsPanel.activeSelf)
            {
                ClosePanel(optionsPanel);
                return;
            }

            HideAnimatedPanel(pausePanel, ResumeGameplay);
            return;
        }

        // 6. Open Pause if none of the above conditions are met.
        ShowAnimatedPanel(pausePanel);
        SetGameplayInput(false);
        caster.canCast = false;
        EnableUICursor();
    }

    public void TutorialSpellPanel()
    {
        canOpenTutorialSpellPanel = true;
    }

    public void OpenSpellPanelInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (!context.started) return;
        if (IsLoading()) return;
        if (myPlayer.dead) return;
        if (GameManager.Instance.hordeController != null && !GameManager.Instance.hordeController.running) return;
        if (TutorialController.Instance != null && TutorialController.Instance.IsPopupOpen) return;
        if (TutorialController.Instance != null && !canOpenTutorialSpellPanel) return;

        if (spellPanel.activeSelf && !pausePanel.activeSelf)
        {
            if (editSpellPanel.activeSelf)
            {
                CloseEditSpellHUD();
            }
            else
            {
                HideAnimatedPanel(spellPanel, FinishClosingSpellPanel);
            }
        }
        else if (!spellPanel.activeSelf && !pausePanel.activeSelf)
        {
            if (GameManager.Instance.uiController.sharedUI != null)
            {
                GameManager.Instance.uiController.sharedUI.SetActive(false);
            }

            ShowAnimatedPanel(spellPanel);
            ActivateSpellsInventoryPage();
            SetGameplayInput(false);
            caster.canCast = false;
            EnableUICursor();
        }
    }

    private void FinishClosingSpellPanel()
    {
        SetGameplayInput(true);

        if (GameManager.Instance.uiController.sharedUI != null)
        {
            GameManager.Instance.uiController.sharedUI.SetActive(true);
        }

        caster.canCast = true;
        EnableGameplayCursor();
    }
    void SetupColors()
    {
        for (int i = 0; i < colorButtons.Length; i++)
        {
            int index = i;
            colorButtons[i].GetComponent<Image>().color = visualDatabase.colors[i];
            colorButtons[i].onClick.RemoveAllListeners();
            colorButtons[i].onClick.AddListener(() =>
            {
                SelectColor(index);
            });
        }
    }

    void SetupIcons()
    {
        int count = Mathf.Min(iconSlots.Length, visualDatabase.icons.Count);
        for (int i = 0; i < count; i++)
        {
            int index = i;
            iconSlots[i].sprite = visualDatabase.icons[i];
            iconButtons[i].onClick.RemoveAllListeners();
            iconButtons[i].onClick.AddListener(() =>
            {
                SelectIcon(index);
            });
        }
    }

    public void SelectColor(int index)
    {
        if (activeSpell == null) return;

        activeSpell.colorIndex = index;
        activeSpell.OnSpellUpdated?.Invoke();
        RefreshCustomizationPreview();
    }

    public void SelectIcon(int index)
    {
        if (activeSpell == null) return;

        activeSpell.symbolIndex = index;
        activeSpell.OnSpellUpdated?.Invoke();
        RefreshCustomizationPreview();
    }

    void RefreshCustomizationPreview()
    {
        if (activeSpell == null) return;

        previewImage.sprite = visualDatabase.icons[activeSpell.symbolIndex];
        previewImage.color = visualDatabase.colors[activeSpell.colorIndex];
        previewButtonImage.sprite = visualDatabase.icons[activeSpell.symbolIndex];
        previewButtonImage.color = visualDatabase.colors[activeSpell.colorIndex];
        UpdateEquipSlotIcons();
    }

    public void OpenCloseCustomizationPanel()
    {
        if (customizationPanel.activeSelf)
        {
            CloseCustomizationPanel();
        }
        else
        {
            OpenCustomizationPanel();
        }
    }

    public void OpenCustomizationPanel()
    {
        customizationPanel.SetActive(true);
        RefreshCustomizationPreview();
    }

    public void CloseCustomizationPanel()
    {
        customizationPanel.SetActive(false);
    }

    public void LeaveGameButton()
    {
        if (AudioController.instance != null)
        {
            AudioController.instance.PlayMusic(MusicType.Menu);
        }
        if (network)
        {
            if(isServer)
            {
                SteamLobby.instance.LeaveLobby();
            }
            else
            {
                HandleClientLeave();
            }
        }
        else
        {
            GameManager.Instance.uiController.ChangeScene("Menu");
        }
        EnableUICursor();
    }

    [Command]
    public void HandleClientLeave()
    {
        foreach(SpellCollider col in SpellColliderManager.Instance.activeSpellColliders)
        {
            if(col.OwnerSpell.Caster == this.caster)
            {
                col.OnDeath.RemoveAllListeners();
                col.MarkedToDie = true;
            }
        }
        GameManager.Instance.RemovePlayer(myPlayer, true);
        FlowFieldManager.instance.UpdateFlowField();
        ClientLeaveGame(this.connectionToClient);
    }

    [TargetRpc]
    public void ClientLeaveGame(NetworkConnection target)
    {
        if (AudioController.instance != null)
        {
            AudioController.instance.PlayMusic(MusicType.Menu);
        }

        SteamLobby.instance.LeaveLobby();
    }

    public void EnableGameplayCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        crosshair.SetActive(true);
        myPlayer.rotateCamera = true;
        inGame = true;
        UpdateFPSVisibility();
    }

    public void EnableUICursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        crosshair.SetActive(false);
        myPlayer.rotateCamera = false;
        inGame = false;
        UpdateFPSVisibility();
    }

    public void TriggerSpellSelection(List<Spell> spells, Action<Spell> callback)
    {
        foreach (Transform child in triggerSpellContent)
        {
            if (child.name == "None") continue;
            Destroy(child.gameObject);
        }

        Transform none = triggerSpellContent.Find("None");
        if (none != null)
        {
            Button noneButton = none.GetComponent<Button>();
            if (noneButton != null)
            {
                noneButton.onClick.RemoveAllListeners();
                noneButton.onClick.AddListener(() => callback?.Invoke(null));
            }
        }

        foreach (Spell spell in spells)
        {
            if (spell == null) continue;
            SpellSelectionEntry entry = Instantiate(spellEntryPrefab, triggerSpellContent);
            entry.Setup(spell, visualDatabase.icons[spell.symbolIndex], visualDatabase.colors[spell.colorIndex], callback);
        }

        triggerSpellSelectionPanel.SetActive(true);
    }

    public void CloseTriggerSpellSelection()
    {
        triggerSpellSelectionPanel.SetActive(false);
    }

    public void UpdateHordeTimerText(string txt)
    {
        if (panelTimerText == null) return;

        panelTimerText.text = txt;
    }

    private void EnableLoadingState()
    {
        SetGameplayInput(false);
        caster.canCast = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        crosshair.SetActive(false);
        myPlayer.rotateCamera = false;
        inGame = false;
    }

    private bool IsLoading()
    {
        return LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsShowing;
    }

    public void FinishLoading()
    {
        if (LoadingScreenController.Instance != null)
        {
            LoadingScreenController.Instance.Hide(ResumeGameplay);
        }
        else
        {
            ResumeGameplay();
        }
    }

    private void NotifyGameplayLoaded()
    {
        if (network)
        {
            myPlayer.CMDSetGameplayLoaded();
        }
        else
        {
            FinishLoading();
        }
    }

    public void OpenShopPanel()
    {
        if (!isLocalPlayer && network) return;
        if (shopPanel == null) return;
        if (IsLoading()) return;
        if (myPlayer != null && myPlayer.dead) return;
        if (pausePanel != null && pausePanel.activeSelf) return;
        if (spellPanel != null && spellPanel.activeSelf) return;

        ShowAnimatedPanel(shopPanel);
        SetGameplayInput(false);
        caster.canCast = false;
        EnableUICursor();
    }

    public void CloseShopPanel()
    {
        if (!isLocalPlayer && network) return;
        if (shopPanel == null || !shopPanel.activeSelf) return;

        HideAnimatedPanel(shopPanel, ResumeGameplay);
    }

    public void UpdateMoneyUI(int amount)
    {
        if (moneyText == null) return;

        moneyText.text = amount.ToString();
    }

    public void ShowSpectatorUI(string playerName)
    {
        if (spectatorPanel == null) return;

        spectatorPanel.SetActive(true);
        UpdateSpectatorUI(playerName);
    }

    public void UpdateSpectatorUI(string playerName)
    {
        if (spectatorPlayerText != null)
        {
            spectatorPlayerText.text = string.IsNullOrEmpty(playerName) ? "No players available to spectate" : "You are watching " + playerName;
        }

        if (spectatorHintText != null)
        {
            spectatorHintText.text = string.IsNullOrEmpty(playerName) ? "" : "Left Click to switch player";
        }
    }

    public void HideSpectatorUI()
    {
        if (spectatorPanel != null)
        {
            spectatorPanel.SetActive(false);
        }
    }

    public void ShowRunePickup(SpellNode node, Vector3 lootboxWorldPosition)
    {
        if (!isLocalPlayer && network) return;
        if (runePickupUI == null) return;

        runePickupUI.ShowRune(node, lootboxWorldPosition);
    }

    public void SaveSpell()
    {
#if UNITY_EDITOR
        if (activeSpell == null)
        {
            Debug.LogWarning("[SaveSpell] No active spell.");
            return;
        }

        if (activeGrid == null)
        {
            Debug.LogWarning("[SaveSpell] No active grid.");
            return;
        }

        if (!activeSpell.validSpell)
        {
            Debug.LogWarning("[SaveSpell] Spell is not valid.");
            return;
        }

        string folderPath = "Assets/Scripts/SpellSystem/SavedSpells";

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets/Scripts/SpellSystem", "SavedSpells");
        }

        SavedSpellAsset savedSpell = ScriptableObject.CreateInstance<SavedSpellAsset>();

        savedSpell.spellName = activeSpell.spellName;
        savedSpell.colorIndex = activeSpell.colorIndex;
        savedSpell.symbolIndex = activeSpell.symbolIndex;

        string safeName = string.IsNullOrWhiteSpace(activeSpell.spellName) ? "UnnamedSpell" : activeSpell.spellName;
        string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{safeName}.asset");

        AssetDatabase.CreateAsset(savedSpell, assetPath);

        for (int i = 0; i < activeGrid.spellNodes.Count; i++)
        {
            SpellNodeInterface nodeInterface = activeGrid.spellNodes[i];

            if (nodeInterface == null || nodeInterface.Node == null)
                continue;

            SpellNode savedNode = Instantiate(nodeInterface.Node);

            savedNode.name = nodeInterface.Node.name;
            savedNode.RandomizeOnStart = false;
            savedNode.Interface = null;
            savedNode.OwnerSpell = null;
            savedNode.IsInUse = false;
            string triggerName = "";
            if(savedNode is SpellTrigger)
            {
                if(((SpellTrigger)savedNode).TriggeredSpell != null)
                {
                    triggerName = ((SpellTrigger)savedNode).TriggeredSpell.spellName;
                }
                ((SpellTrigger)savedNode).TriggeredSpell = null;
            }

            for (int j = 0; j < savedNode.ConectedNodes.Length; j++)
            {
                savedNode.ConectedNodes[j] = null;
            }

            AssetDatabase.AddObjectToAsset(savedNode, savedSpell);

            SavedSpellNode savedNodeData = new SavedSpellNode
            {
                node = savedNode,
                gridIndex = i,
                triggeredSpellName = triggerName
            };

            savedSpell.nodes.Add(savedNodeData);
        }

        EditorUtility.SetDirty(savedSpell);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = savedSpell;
        EditorGUIUtility.PingObject(savedSpell);

        Debug.Log($"[SaveSpell] Spell saved successfully: {assetPath}");
#else
    Debug.LogWarning("[SaveSpell] Saving spell assets is only available in the Unity Editor.");
#endif
    }
}
