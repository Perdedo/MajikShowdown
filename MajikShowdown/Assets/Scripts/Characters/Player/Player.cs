using Mirror;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.Mathematics;
#if UNITY_EDITOR
using Unity.VectorGraphics.Editor;
#endif
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
public class Player : Character
{
    [HideInInspector] public RoomPlayer myRoomPlayer;
    [HideInInspector] public bool steamSynced = false;
    [HideInInspector] public bool nameSynced = false;
    [SyncVar(hook = "NameSync")] public string playerName;
    [SyncVar(hook = "SteamSync")] public ulong playerSteamID;
    public PlayerUI myUI;
    //public GameObject mesh;
    public List<SkinnedMeshRenderer> meshes = new List<SkinnedMeshRenderer>();
    public Collider col;
    [Header("Camera Options")]
    public CinemachineCamera playerCamera;
    //CinemachineThirdPersonAim cameraAim;
    public float CameraClampHighAngle = 80;
    public float CameraClampLowAngle = -70;
    public CameraSensitivity cameraSensitivity = new CameraSensitivity { vertical = 50, horizontal = 50 };
    [HideInInspector] public float cameraSensitivityMultiplier = 1f;
    [HideInInspector]public bool rotateCamera = true;
    CameraRotation cameraRotation;
    [Header("Anchors")]
    public Transform directionAnchor;
    public Transform lookAnchor;
    [System.NonSerialized] public Vector2 directionInput;

    [Header("Footstep SFX")]
    [SerializeField] private AudioSource playerSFXSource;
    [SerializeField] private float footstepInterval = 0.45f;
    private float footstepTimer;
    private bool isInsideStoneSurface;

    [Header("Jump Input")]
    [SerializeField] protected float coyoteTime;
    [SerializeField] protected float jumpBuffering;
    bool jumpBuffer;
    [Header("Dash Options")]
    [SerializeField] protected float DashForce;
    [SerializeField] protected float DashCooldown;
    [SerializeField] protected float GravityNegationTime;
    [SerializeField] protected float DashAnimDuration = 0.567f;
    Timer dashTimer = new Timer(false), gravityTimer = new Timer(false);
    [HideInInspector] public bool dashOnCooldown;

    [Header("Push Events")]
    public UnityEvent StartedPushing;
    public UnityEvent StoppedPushing;
    public PushableObject pushing;
    [HideInInspector] public PlayerInput input;
    
    [SyncVar(hook = "GetReady")]public bool readyForHorde = false;
    [SyncVar] public bool gameplayLoaded = false;
    [Header("Network")]
    public bool network = true;

    [Header("Spellcasting")]
    public SpellCaster caster;
    [HideInInspector]public bool Casting;
    [HideInInspector][SyncVar (hook = nameof(OnDeathValueChange))] public bool dead = false;
    public float CastPoseTime = 3f;

    [Header("Currency")]
    [SerializeField] private int startingMoney = 500;

    [SyncVar(hook = nameof(OnMoneyChanged))]
    [SerializeField] private int money;

    public int Money => money;

    public InteractableObject currentInteraction;
    private InteractableObject previousInteraction;

    public Animator animator;
    [SerializeField] float speedChangeRate = 10;
    float xAux = 0, yAux = 0;

    [SyncVar] public Vector2 netInput = Vector2.zero;
    public int TargetCellID;

    public List<AllyCardUI> myCards = new List<AllyCardUI>();

    public GameObject footstepDust;
    public ParticleSystem jumpDust;
    //public PlayerData data;

    [Serializable]
    public struct CameraSensitivity
    {
        public float vertical;
        public float horizontal;
    }
    public struct CameraRotation
    {
        public float x;
        public float y;
    }
    protected override void Awake()
    {
        base.Awake();
        GameManager.Instance.AddPlayer(this);
        //GameManager.Instance.Players.Add(this);
        Fell.AddListener(CoyoteTime);
        HitGround.AddListener(StopCoyoteTime);
        HitGround.AddListener(PeformJumpBuffering);
        input = GetComponent<PlayerInput>();
        DamageHandler = GetComponent<PlayerDamageHandler>();
        canBeKnocked = true;
        cameraRotation = new CameraRotation { x = lookAnchor.localRotation.eulerAngles.x, y = transform.localRotation.eulerAngles.y };
        if(!network)
        {
            myUI.playerNameText.gameObject.SetActive(false);
            money = startingMoney;
        }
        //cameraAim = playerCamera.GetComponent<CinemachineThirdPersonAim>();
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();
        playerCamera.Priority = 2;
        input.enabled = true;
        myUI.playerNameText.gameObject.SetActive(false);
        //readyForHorde = false;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        money = startingMoney;
        if(NetworkManager.singleton.GetComponent<RoomManager>() != null && network)
        {
            myRoomPlayer = NetworkManager.singleton.GetComponent<RoomManager>().playerList.Find(p => p.GetComponent<NetworkIdentity>().connectionToClient == this.GetComponentInParent<NetworkIdentity>(true).connectionToClient);
            playerName = myRoomPlayer.playerName;
            playerSteamID = myRoomPlayer.playerSteamID;
        }
    }

    public void SteamSync(ulong oldVal, ulong newVal)
    {
        steamSynced = true;
    }

    public void NameSync(string oldVal, string newVal)
    {
        nameSynced = true;
    }

    protected override void FixedUpdate()
    {
        if (CvState != CharVerticalState.jumping)
        {
            Float();
        }
        else if (!jumpTimer.timer(jumpTime, Time.fixedDeltaTime, true, false))
        {
            stopJump();
        }
        HandleRotation();
        if (isLocalPlayer || !network)
        {
            UpdateVelocity();
            if (!isServer && network)
            {
                CMDUpdateVelocity();
            }
        }
    }
    private void Update()
    {
        Move(directionAnchor.forward * directionInput.y + directionAnchor.right * directionInput.x, speed);
        UpdateFootstepSFX();
        if (dashOnCooldown)
        {
            if (gravityTimer.timer(GravityNegationTime, Time.deltaTime, false, false))
            {
                gravityPaused = false;
            }
            if (dashTimer.timer(DashCooldown, Time.deltaTime, false, true))
            {
                dashOnCooldown = false;
                gravityPaused = false;
                gravityTimer.SetTimer(0);
            }
            else if(CvState == CharVerticalState.grounded && !footstepDust.activeSelf && dashTimer.Timestamp >= DashAnimDuration)
            {
                footstepDust.SetActive(true);
            }
        }
        if(isLocalPlayer || !network)
        {
            xAux = (float)System.Math.Round(Mathf.MoveTowards(xAux, directionInput.x, Time.deltaTime * speedChangeRate), 2);
            yAux = (float)System.Math.Round(Mathf.MoveTowards(yAux, directionInput.y, Time.deltaTime * speedChangeRate), 2);
        }
        else if(network)
        {
            xAux = (float)System.Math.Round(Mathf.MoveTowards(xAux, netInput.x, Time.deltaTime * speedChangeRate), 2);
            yAux = (float)System.Math.Round(Mathf.MoveTowards(yAux, netInput.y, Time.deltaTime * speedChangeRate), 2);
        }
        animator.SetFloat("InputX", xAux);
        animator.SetFloat("InputY", yAux);

        if(!canBeKnocked)
        {
            if(knockbackTimer.timer(knockbackCooldown, Time.deltaTime, false, false))
            {
                canBeKnocked = true;
                knockbackTimer.Paused = true;
            }
        }
        if (isLocalPlayer || !network)
        {
            UpdateInteractionVisual();
        }
        /*if(isLocalPlayer && GameManager.Instance.hordeController.inPause)
        {
            if(Input.GetKeyDown(KeyCode.R))
            {
                readyForHorde = true;
            }
        }
        /*if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            Dash(directionInput);
        }*/
        if(rotateCamera)
        {
            RotateCamera();
        }
    }

    private void UpdateInteractionVisual()
    {
        if (previousInteraction == currentInteraction)
        {
            return;
        }

        if (previousInteraction != null)
        {
            previousInteraction.HideInteractionIndicator();
        }

        previousInteraction = currentInteraction;

        if (currentInteraction != null)
        {
            currentInteraction.ShowInteractionIndicator(this);
        }
    }

    public void OnDeathValueChange(bool oldVal, bool newVal)
    {
        /*if(input != null && isLocalPlayer)
        {
            input.enabled = !newVal;
        }*/
        /*if(mesh != null)
        {
            mesh.SetActive(!newVal);
        }*/
        if(col != null)
        {
            col.enabled = !newVal;
        }
        directionInput = Vector2.zero;
    }

    public void ReadyInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (!context.started) return;
        if (!GameManager.Instance.hordeController.inPause) return;
        if (!GameManager.Instance.uiController.playerUI.inGame) return;
        //readyForHorde = true;
        CMDReadyInput();
    }

    [Command]
    void CMDReadyInput()
    {
        readyForHorde = true;
        myUI.UpdateReady(true);
        foreach(AllyCardUI card in myCards)
        {
            card.UpdateAllyReady(card.id.connectionToClient, true);
        }
    }

    public void ResetReady()
    {
        myUI.UpdateReady(false);
        readyForHorde = false;
        foreach (AllyCardUI card in myCards)
        {
            card.UpdateAllyReady(card.id.connectionToClient, false);
        }
    }

    [TargetRpc]
    public void SetReadyImageVisibility(bool visible)
    {
        myUI.readyImage.gameObject.SetActive(visible);
    }

    public void GetReady(bool oldVal, bool newVal)
    {
        if(newVal)
        {
            GameManager.Instance.hordeController.CheckReadyPlayers();
        }
    }
    /*void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(playerCamera.GetComponent<CinemachineThirdPersonAim>().AimTarget, 0.5f);
    }*/
    void CoyoteTime()
    {
        StartCoroutine(CoyoteTimer());
    }
    void StopCoyoteTime()
    {
        StopCoroutine(CoyoteTimer());
        canJumpOnAir = false;
    }
    void PeformJumpBuffering()
    {
        if (jumpBuffer)
        {
            Jump(true);
            jumpBuffer = false;
        }
    }

    public void JumpAnim()
    {
        if(network)
        {
            CMDAnimTrigger("Jump");
        }
        else
        {
            animator.ResetTrigger("Jump");
            animator.SetTrigger("Jump");
            footstepDust.SetActive(false);
            jumpDust.Play();
        }
    }

    public void LandAnim()
    {
        if (network)
        {
            CMDAnimTrigger("Land");
        }
        else
        {
            animator.ResetTrigger("Land");
            animator.ResetTrigger("InAir");
            animator.ResetTrigger("Jump");
            animator.SetTrigger("Land");
            footstepDust.SetActive(true);
            jumpDust.Play();
        }
    }

    public void FallAnim()
    {
        if (network)
        {
            CMDAnimTrigger("InAir");
        }
        else
        {
            animator.ResetTrigger("InAir");
            animator.SetTrigger("InAir");
            footstepDust.SetActive(false);
        }
    }

    public void CastAnim()
    {
        if (network)
        {
            RPCAnimTrigger("Casting");
            //CMDAnimTrigger("Casting");
        }
        else
        {
            animator.ResetTrigger("Casting");
            animator.SetTrigger("Casting");
        }
    }

    public void DashAnim()
    {
        if (network)
        {
            CMDAnimTrigger("Dash");
        }
        else
        {
            animator.ResetTrigger("Dash");
            animator.SetTrigger("Dash");
            footstepDust.SetActive(false);
            if(CvState == CharVerticalState.grounded)
            {
                jumpDust.Play();
            }
        }
    }

    public void DownAnim()
    {
        if (network)
        {
            RPCAnimTrigger("Downed");
            //CMDAnimTrigger("Downed");
        }
        else
        {
            animator.ResetTrigger("Downed");
            animator.SetTrigger("Downed");
        }
    }

    public void RevivedAnim()
    {
        if (network)
        {
            RPCAnimTrigger("Revived");
            //CMDAnimTrigger("Revived");
        }
        else
        {
            animator.ResetTrigger("Revived");
            animator.SetTrigger("Revived");
        }
    }

    [Command]
    public void CMDAnimTrigger(string trigger)
    {
        RPCAnimTrigger(trigger);
    }

    [ClientRpc]
    public void RPCAnimTrigger(string trigger)
    {
        if (trigger == "Land")
        {
            animator.ResetTrigger("InAir");
            animator.ResetTrigger("Jump");
            footstepDust.SetActive(true);
            jumpDust.Play();
        }
        else if (trigger == "Jump")
        {
            footstepDust.SetActive(false);
            jumpDust.Play();
        }
        else if (trigger == "Dash")
        {
            footstepDust.SetActive(false);
            if (CvState == CharVerticalState.grounded)
            {
                jumpDust.Play();
            }
        }
        else if (trigger == "InAir")
        {
            footstepDust.SetActive(false);
        }
        animator.ResetTrigger(trigger);
        animator.SetTrigger(trigger);
    }



    public void MoveInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (dead) return;
        if (!GameManager.Instance.uiController.playerUI.inGame) return;

        if (!movePaused)
        {
            directionInput = Vector2.ClampMagnitude(context.ReadValue<Vector2>(), 1);
            if(network)
            {
                if(isServer)
                {
                    netInput = directionInput;
                }
                else
                {
                    CMDNetInput(directionInput);
                }
            }
        }
        else
        {
            directionInput = Vector2.zero;
            if (network)
            {
                if (isServer)
                {
                    netInput = directionInput;
                }
                else
                {
                    CMDNetInput(directionInput);
                }
            }
        }
    }

    [Command]
    public void CMDNetInput(Vector2 dir)
    {
        netInput = dir;
    }


    public void JumpInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (dead) return;
        if (!GameManager.Instance.uiController.playerUI.inGame) return;

        if (context.phase == InputActionPhase.Started)
        {
            if (!movePaused)
            {
                if (vState != VerticalState.grounded && canJumpOnAir == false)
                {
                    StartCoroutine(JumpBuffer());
                }
                Jump(true);
                if (canJumpOnAir == true)
                {
                    canJumpOnAir = false;
                }
            }
        }
        else if (context.phase == InputActionPhase.Canceled)
        {
            Jump(false);
            jumpBuffer = false;
        }
    }
    public void DashInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (dead) return;
        if (!GameManager.Instance.uiController.playerUI.inGame) return;

        if (context.phase == InputActionPhase.Started)
        {
            if (!movePaused)
            {
                Dash(directionInput);
            }
        }
    }
    public void Dash(Vector2 dir)
    {
        if (!dashOnCooldown)
        {
            Vector3 v;
            if (dir.sqrMagnitude != 0)
            {
                v = (directionAnchor.transform.right * dir.x) + (directionAnchor.transform.forward * dir.y);
            }
            else
            {
                v = directionAnchor.transform.forward;
            }
            AddExternalVelocity(v.normalized * DashForce);
            DashAnim();
            dashOnCooldown = true;
            gravityPaused = true;
        }
    }
    public void InteractInput(InputAction.CallbackContext context)
    {
        if (!isLocalPlayer && network) return;
        if (dead) return;
        if (!GameManager.Instance.uiController.playerUI.inGame) return;

        if (context.phase == InputActionPhase.Started)
        {
            Interact();
        }
    }
    public void Interact()
    {
        if (currentInteraction != null)
        {
            currentInteraction.Interact(this);
        }
    }
    Vector2 lookInput;
    public void LookInput(InputAction.CallbackContext context)
    {
        lookInput = context.ReadValue<Vector2>();
        
    }

    public void SetCameraSensitivityMultiplier(float multiplier)
    {
        cameraSensitivityMultiplier = Mathf.Clamp(multiplier, 0.5f, 2f);
    }

    void RotateCamera()
    {
        cameraRotation.x -= lookInput.y * cameraSensitivity.vertical * cameraSensitivityMultiplier * 0.01f;
        cameraRotation.x = Mathf.Clamp(cameraRotation.x, CameraClampLowAngle, CameraClampHighAngle);
        cameraRotation.y += lookInput.x * cameraSensitivity.horizontal * cameraSensitivityMultiplier * 0.01f;
        lookAnchor.localRotation = Quaternion.Euler(cameraRotation.x, cameraRotation.y, 0);
        //transform.localRotation = Quaternion.Euler(0, cameraRotation.y, 0);
        //lookAnchor.Rotate(Vector3.right, -lookInput.y * cameraSensitivity* Time.deltaTime);
        //transform.Rotate(Vector3.up, lookInput.x * cameraSensitivity* Time.deltaTime);
    }
    protected override void HandleRotation()
    {
        /*if (Casting)
        {
            RotateTowards(directionAnchor.forward);
        }
        else
        {
            RotateFoward();
        }*/

        //RotateTowards(directionAnchor.forward);
        transform.eulerAngles = new Vector3(0, lookAnchor.eulerAngles.y, 0);
    }
    IEnumerator CoyoteTimer()
    {
        canJumpOnAir = true;
        yield return new WaitForSeconds(coyoteTime);
        canJumpOnAir = false;
    }
    IEnumerator JumpBuffer()
    {
        jumpBuffer = true;
        yield return new WaitForSeconds(jumpBuffering);
        jumpBuffer = false;
    }

    private void OnDestroy()
    {
        if (previousInteraction != null && (isLocalPlayer || !network))
        {
            previousInteraction.HideInteractionIndicator();
        }

        GameManager.Instance.RemovePlayer(this, false);
    }

    [Command]
    protected void CMDUpdateVelocity()
    {
        localVelocity += acceleration * Time.fixedDeltaTime;

        hDir = new Vector3(localVelocity.x, 0, localVelocity.z).normalized;
        if (hDir != Vector3.zero)
        {
            lastHorizontalDirection = hDir;
            if (movingState != HorizontalState.moving)
            {
                movingState = HorizontalState.moving;
                StartedMoving.Invoke();
            }
        }
        else if (movingState != HorizontalState.idle)
        {
            movingState = HorizontalState.idle;
            StoppedMoving.Invoke();
        }

        if (OnTopOf?.GetComponent<IMovingGround>() != null)
        {
            parentVelocity = OnTopOf.GetComponent<IMovingGround>().GetVelocity();
        }
        else
        {
            parentVelocity = Vector3.zero;
        }
        worldVelocity = parentVelocity + Vector3.ClampMagnitude(localVelocity, maxVelocity);
        Vector3 velocityChange = worldVelocity - rb.linearVelocity;
        rb.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    [Command]
    public void CMDSetGameplayLoaded()
    {
        if (gameplayLoaded) return;

        gameplayLoaded = true;
        if (GameManager.Instance.hordeController != null)
        {
            GameManager.Instance.hordeController.CheckGameplayLoaded();
        }
    }

    //[Server]
    public void AddMoney(int amount)
    {
        if (amount <= 0) return;

        money += amount;
        if (!network)
        {
            GameManager.Instance.uiController.playerUI.UpdateMoneyUI(money);
        }
    }

    //[Server]
    public bool SpendMoney(int amount)
    {
        if (amount <= 0) return false;
        if (money < amount) return false;

        money -= amount;
        if(!network)
        {
            GameManager.Instance.uiController.playerUI.UpdateMoneyUI(money);
        }
        return true;
    }

    private void OnMoneyChanged(int oldMoney, int newMoney)
    {
        if (!isLocalPlayer && network) return;

        if (GameManager.Instance.uiController.playerUI != null)
        {
            GameManager.Instance.uiController.playerUI.UpdateMoneyUI(newMoney);
        }
    }


    public override void Knockback(Vector3 direction, float strenght)
    {
        if (canBeKnocked)
        {
            knockbackTimer.SetTimer(0);
            canBeKnocked = false;
            knockbackTimer.Paused = false;
            AddExternalVelocity(direction * strenght);

            if(!isLocalPlayer && isServer)
            {
                RPCKnockback(direction, strenght);
            }
        }
    }

    [TargetRpc]
    public void RPCKnockback(Vector3 direction, float strenght)
    {
        AddExternalVelocity(direction * strenght);
    }

    private void UpdateFootstepSFX()
    {
        if (network && !isLocalPlayer) return;

        if (dead || movePaused || CvState != CharVerticalState.grounded || movingState != HorizontalState.moving)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;

        if (footstepTimer < footstepInterval) return;

        footstepTimer = 0f;

        PlayerSFXType sfxType = isInsideStoneSurface ? PlayerSFXType.WalkStone : PlayerSFXType.WalkSand;

        if (network)
        {
            if(isServer)
            {
                RPCPlayPlayerSFX(sfxType);
            }
            else
            {
                CMDPlayPlayerSFX(sfxType);
            }
        }
        else
        {
            PlayPlayerSFXLocal(sfxType);
        }
    }

    [Command]
    private void CMDPlayPlayerSFX(PlayerSFXType type)
    {
        RPCPlayPlayerSFX(type);
    }

    [ClientRpc]
    private void RPCPlayPlayerSFX(PlayerSFXType type)
    {
        PlayPlayerSFXLocal(type);
    }

    private void PlayPlayerSFXLocal(PlayerSFXType type)
    {
        if (AudioController.instance == null || playerSFXSource == null) return;

        AudioController.instance.PlayPlayerSFX(playerSFXSource, type);
    }

    public void PlayTakeDamageSFX()
    {
        if (network)
        {
            if (isServer)
            {
                RPCPlayPlayerSFX(PlayerSFXType.TakeDamage);
            }
        }
        else
        {
            PlayPlayerSFXLocal(PlayerSFXType.TakeDamage);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("StoneSurface"))
        {
            isInsideStoneSurface = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("StoneSurface"))
        {
            isInsideStoneSurface = false;
        }
    }
}
