using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;



// Coordinates player input, movement, interaction, equipment actions, and elemental attack effects.
public class PlayerController : MonoBehaviour, IDamageable, IElementalDamageable
{
    private float iFrameMax = 0.25f;
    private float iFrameTimer = 0.25f;
    private bool canTakeDamage = true;
    private bool canMove = true;
    [SerializeField] private float moveSpeed;
    [SerializeField] private float sprintSpeed;
    [SerializeField] private Camera cam;
    [SerializeField] private CinemachineCamera cinemachineCam;
    [SerializeField] private float interactionDistance = 3f;

    [SerializeField] private PlayerElementalMana elementalMana;

    [SerializeField] private Transform cameraTarget;
    [SerializeField] private Animator handAnimator;

    [SerializeField] private float mouseSensitivity;
    [SerializeField] private float gamePadSensitivity;
    [SerializeField] private float minPitch;
    [SerializeField] private float maxPitch;

    //Movement
    [SerializeField] private float gravity = 9.8f;
    [SerializeField] private float jumpForce = 15f;
    [SerializeField] private float airDrag = 2f;
    [SerializeField] private float dashDrag = 10f;
    [SerializeField] private float dashForce = 10f;

    [SerializeField] private float wallJumpForce;
    [SerializeField] private float wallJumpForwardForce;
    [SerializeField] private PlayerCombatStats playerCombatStats;
    [SerializeField] private HandBob handBob;
    private bool doJump = false;
    private bool hasDoubleJumped = false;
    private bool doDash = false;
    private bool dashOnCooldown = false;
    private float dashCooldown = 1.5f;
    [SerializeField] private float dashCooldownMax = 1.5f;
    private bool wallJump = false;
    //private bool hasWallJumped = false;
    private Vector3 walljumpVelocity;
    private Vector3 dashVelocity;
    [SerializeField] private float staminaRegenerationRate = 25f;
    [SerializeField] private float elementalManaRegenerationRate = 6f;
    public EElements ActiveElement { get; private set; } = EElements.None;
    public event Action ActiveElementChanged;



    private enum AttackInputPhase
    {
        Pressed,
        Held,
        Released
    }


    //References
    [SerializeField] private Transform groundCheckOrigin;
    [SerializeField] private ItemCatalog itemCatalog;

    [SerializeField] private LayerMask wallMask;

    [Header("Input Actions")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference sprintAction;
    [SerializeField] private InputActionReference crouchAction;
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private InputActionReference primaryAttackAction;
    [SerializeField] private InputActionReference secondaryAttackAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference dashAction;

    private PlayerUIController playerUI;

    public GameObject runeSelectionCanvas => playerUI.RuneSelectionCanvas;

    private InputAction equipPrimaryAction;
    private InputAction equipSecondaryAction;
    private InputAction unequipAction;

    [Header("Particle System Attacks")]
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private ParticleSystem flamethrower;
    [SerializeField] private GameObject flameSnap;
    [SerializeField] private ParticleSystem iceSniper;
    [SerializeField] private ParticleSystem iceShotgun;
    [SerializeField] private ParticleSystem airSlash;
    [SerializeField] private ParticleSystem airBuff;

    [Header("Attack Scripts")]
    [SerializeField] private WeaponDamage weaponDamage;
    [SerializeField] private ChainLightningAttack chainLightningAttack;
    [SerializeField] private LightningArc chainLightningPrefab;

    [Header("Passive Element Effects")]
    [SerializeField] private ParticleSystem waterPassive;
    [SerializeField] private ParticleSystem firePassive;
    [SerializeField] private ParticleSystem icePassive;
    [SerializeField] private ParticleSystem stonePassive;
    [SerializeField] private ParticleSystem naturePassive;
    [SerializeField] private ParticleSystem airPassive;
    [SerializeField] private ParticleSystem lightningPassive;
    [SerializeField] private ParticleSystem arcanePassive;

    [Header("Audio")]
    [SerializeField] private AudioSource oneShotSource;
    [SerializeField] private AudioSource heldSource;
    [SerializeField] private AudioClip flamethrowerPressSFX;
    [SerializeField] private AudioClip flamethrowerHeldSFX;
    [SerializeField] private AudioClip flamethrowerReleaseSFX;
    [SerializeField] private AudioClip flameSnapExplosionSFX;
    [SerializeField] private AudioClip flameSnapSFX;
    [SerializeField] private AudioClip LightningDashSFX;
    [SerializeField] private AudioClip LightningChainSFX;
    [SerializeField] private AudioClip WindAuraSFX;
    [SerializeField] private AudioClip WindBladeSFX;
    [SerializeField] private AudioClip PortalEnterSFX;
    [SerializeField] private AudioClip OpenChestSFX;
    [SerializeField] private AudioClip LootIndicatorAuraSFX;
    [SerializeField] private AudioClip IceShotgunSFX;
    [SerializeField] private AudioClip IceSniperSFX;

    [SerializeField] private float passiveEffectAttackHideDuration = 0.25f;
    private bool passiveWeaponEffectSuppressed;
    private float passiveWeaponEffectResumeTimer;
    private bool flamethrowerActive;
    private bool flamethrowerManaLockedUntilRelease;

    [Header("Dash VFX")]
    [SerializeField] private GameObject dashWind;
    [SerializeField] private float dashWindDuration = 0.3f;

    [Header("Attack Settings")]
    [SerializeField] private float airBuffDuration;
    [SerializeField] private float airBuffMovementSpeed;
    [SerializeField] private float teleportRange = 5f;
    [SerializeField] private float wallClearance = 0.1f;
    [SerializeField] private LayerMask teleportObstructionMask;
    [SerializeField] private float thunderDashCheckRadius = 0.5f;
    [SerializeField] private LayerMask thunderDashCollisionMask;

    private bool airBuffActive;
    private float airBuffTimer;

    //Events
    public event Action Death;
    bool deathRaised = false;


    private CharacterController characterController;
    private float pitch;
    private float verticalVelocity;
    public bool moving;
    public bool sprinting;
    private EquipmentSlot activeWeaponSlot = EquipmentSlot.MainHand;
    public EquipmentSlot ActiveWeaponSlot => activeWeaponSlot;

    private void Awake()
    {
        // Cache required components and actions before input callbacks can be enabled.
        characterController = GetComponent<CharacterController>();
        playerUI = GetComponent<PlayerUIController>();
        equipPrimaryAction = primaryAttackAction.action.actionMap.FindAction("EquipPrimary");
        equipSecondaryAction = primaryAttackAction.action.actionMap.FindAction("EquipSecondary");
        unequipAction = primaryAttackAction.action.actionMap.FindAction("Unequip");
        if (elementalMana == null) elementalMana = GetComponent<PlayerElementalMana>();
        if (weaponDamage == null) weaponDamage = GetComponent<WeaponDamage>();
        if (chainLightningAttack == null) chainLightningAttack = GetComponent<ChainLightningAttack>();
    }

    private void Start()
    {
        SubscribeToEquipmentChanges();
        UpdatePassiveWeaponEffect();
    }

    private void OnEnable()
    {
        // Input actions follow this component's enabled lifetime to prevent duplicate listeners.
        moveAction.action.Enable();
        lookAction.action.Enable();
        sprintAction.action.Enable();
        crouchAction.action.Enable();
        interactAction.action.Enable();
        primaryAttackAction.action.Enable();
        secondaryAttackAction.action.Enable();
        jumpAction.action.Enable();
        dashAction.action.Enable();
        equipPrimaryAction?.Enable();
        equipSecondaryAction?.Enable();
        unequipAction?.Enable();
        SubscribeToEquipmentChanges();

        if (SettingsManager.Instance == null) return;

        SettingsManager.Instance.SettingsChanged += ApplySettings;
        ApplySettings();

    }

    private void OnDisable()
    {
        moveAction.action.Disable();
        lookAction.action.Disable();
        sprintAction.action.Disable();
        crouchAction.action.Disable();
        interactAction.action.Disable();
        primaryAttackAction.action.Disable();
        secondaryAttackAction.action.Disable();
        jumpAction.action.Disable();
        dashAction.action.Disable();
        equipPrimaryAction?.Disable();
        equipSecondaryAction?.Disable();
        unequipAction?.Disable();
        if (PlayerManager.Instance != null) PlayerManager.Instance.PlayerEquipment.Changed -= UpdatePassiveWeaponEffect;
        flamethrowerActive = false;
        flamethrowerManaLockedUntilRelease = false;
        passiveWeaponEffectSuppressed = false;
        passiveWeaponEffectResumeTimer = 0f;
        StopHeldSound();
        StopAllPassiveElementEffects();

        if (SettingsManager.Instance != null) SettingsManager.Instance.SettingsChanged -= ApplySettings; ;



    }

    private void SubscribeToEquipmentChanges()
    {
        if (PlayerManager.Instance == null) return;
        PlayerManager.Instance.PlayerEquipment.Changed -= UpdatePassiveWeaponEffect;
        PlayerManager.Instance.PlayerEquipment.Changed += UpdatePassiveWeaponEffect;
    }

    private void Update()
    {
        if (!deathRaised && playerCombatStats.IsDead)
        {
            deathRaised = true;
            Death?.Invoke();
            return;
        }

        HandleEquippedWeapon();
        HandlePassiveWeaponEffectTimer();

        if (!canTakeDamage)
        {
            iFrameTimer -= Time.deltaTime;

            if (iFrameTimer <= 0)
            {
                canTakeDamage = true;
                iFrameTimer = iFrameMax;
            }
        }

        if (!canMove) return;

        HandleLook();
        HandleJump();
        HandleDash();
        HandleMovement();
        HandleInteractionText();
        HandleInteraction();
        HandlePrimaryAttack();
        HandleSecondaryAttack();
        playerCombatStats.RestoreStamina(staminaRegenerationRate * Time.deltaTime);
        RegenerateElementalMana();
        HandleAirBuffTimer();
    }


    public void OpenOtherInventory(InventoryComponent chestInventoryComponent)
    {
        playerUI.OpenOtherInventory(chestInventoryComponent);
    }

    private void HandleInteractionText()
    {
        Ray finder = new Ray(cam.transform.position, cam.transform.forward);
        Debug.DrawRay(finder.origin, finder.direction, Color.yellow, 1f);

        if (Physics.Raycast(finder, out RaycastHit hit, interactionDistance))
        {
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            playerUI.SetInteractionText(interactable != null ? interactable.InteractText : "");
        }
        else playerUI.SetInteractionText("");
    }

    private void HandleInteraction()
    {
        if (interactAction.action.WasPressedThisFrame())
        {
            Debug.Log("Interact pressed");
            TryInteract();
        }
    }

    private void HandleMovement()
    {
        if (!canMove) return;
        //Read movement input
        Vector2 input = moveAction.action.ReadValue<Vector2>();
        //Chart movement onto a vector 3
        Vector3 move = transform.right * input.x + transform.forward * input.y;
        //clamp the vector 3
        move = Vector3.ClampMagnitude(move, 1f);
        //is sprint pressed?
        //sprinting = sprintAction.action.IsPressed();

        //is airbuff applied 
        float baseSpeed = airBuffActive ? airBuffMovementSpeed : moveSpeed;
        float speed = playerCombatStats != null ? playerCombatStats.GetMoveSpeed(baseSpeed) : baseSpeed;

        //if jumping or wall jumping alter vertical velocity
        if (doJump)
        {
            verticalVelocity = jumpForce;
            doJump = false;
            Debug.Log("applied jump force");
            if (!characterController.isGrounded && !wallJump) hasDoubleJumped = true;
        }
        if (wallJump)
        {
            verticalVelocity = jumpForce;
            hasDoubleJumped = false;
        }
        //if grounded change our vertical velocity otherwise apply gravity
        else if (characterController.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        else verticalVelocity += gravity * Time.deltaTime;

        //Calculate our velocity
        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;

        //if we are walljumping add a boost of speed
        if (wallJump)
        {
            walljumpVelocity += cam.transform.forward * wallJumpForwardForce;
            wallJump = false;
            //hasWallJumped = true;
        }
        if (characterController.isGrounded) walljumpVelocity = Vector3.Lerp(walljumpVelocity, Vector3.zero, airDrag * 10 * Time.deltaTime);
        else walljumpVelocity = Vector3.Lerp(walljumpVelocity, Vector3.zero, airDrag * Time.deltaTime);

        if (doDash)
        {
            if (input != Vector2.zero) dashVelocity = transform.right * input.x + transform.forward * input.y;
            else dashVelocity = cam.transform.forward;
            dashVelocity += dashVelocity * dashForce;
            doDash = false;
        }

        dashVelocity = Vector3.Lerp(dashVelocity, Vector3.zero, dashDrag * Time.deltaTime);


        Vector3 finalVelocity = velocity + walljumpVelocity + dashVelocity;
        Vector3 horizontalVelocity = velocity;
        horizontalVelocity.y = 0f;
        moving = characterController.isGrounded && horizontalVelocity.sqrMagnitude > 0.01f;
        //Debug.Log($"final velocity: {finalVelocity}");
        characterController.Move(finalVelocity * Time.deltaTime);

    }

    private void HandleJump()
    {
        // Ground, double-jump, and wall-jump requests are converted into movement state here.
        if (characterController.isGrounded)
        {
            hasDoubleJumped = false;
        }
        if (jumpAction.action.WasPressedThisFrame())
        {
            Debug.Log("Player tried to jump");
            if (characterController.isGrounded) doJump = true;
            else if (!characterController.isGrounded && !hasDoubleJumped && playerCombatStats.TrySpendStamina(50f)) doJump = true;
            else if (Physics.CheckSphere(groundCheckOrigin.position, 1, wallMask) && playerCombatStats.TrySpendStamina(50f)) wallJump = true;

        }
    }

    private void HandleDash()
    {
        // Dash input captures an impulse that HandleMovement applies alongside normal velocity.
        if (dashAction.action.WasPressedThisFrame())
        {
            if (!dashOnCooldown && playerCombatStats.TrySpendStamina(100f))
            {
                doDash = true;
                dashOnCooldown = true;
                PlayDashWind();
            }
        }

        if (dashOnCooldown)
        {
            dashCooldown -= Time.deltaTime;
            if (dashCooldown <= 0)
            {
                dashCooldown = dashCooldownMax;
                dashOnCooldown = false;
            }
        }
    }

    private void PlayDashWind()
    {
        if (dashWind == null) return;

        CancelInvoke(nameof(StopDashWind));
        dashWind.SetActive(false); // restarts the effect if it was still on
        dashWind.SetActive(true);
        Invoke(nameof(StopDashWind), dashWindDuration);
    }

    private void StopDashWind()
    {
        if (dashWind != null) dashWind.SetActive(false);
    }

    private void HandlePrimaryAttack()
    {
        // Convert Input System state into one phase used by both equipped hand handlers.
        AttackInputPhase phase;

        if (primaryAttackAction.action.WasReleasedThisFrame()) phase = AttackInputPhase.Released;
        else if (primaryAttackAction.action.WasPressedThisFrame()) phase = AttackInputPhase.Pressed;
        else if (primaryAttackAction.action.IsPressed()) phase = AttackInputPhase.Held;
        else return;

        switch (activeWeaponSlot)
        {
            case EquipmentSlot.MainHand:
                HandleMainHandPrimaryAction(phase);
                return;

            case EquipmentSlot.OffHand:
                HandleOffHandPrimaryAction(phase);
                return;

            default:
                activeWeaponSlot = EquipmentSlot.MainHand;
                HandleMainHandPrimaryAction(phase);
                return;
        }
    }

    private void HandleSecondaryAttack()
    {
        // Secondary input mirrors the primary phase routing for alternate weapon actions.
        AttackInputPhase phase;

        if (secondaryAttackAction.action.WasReleasedThisFrame()) phase = AttackInputPhase.Released;
        else if (secondaryAttackAction.action.WasPressedThisFrame()) phase = AttackInputPhase.Pressed;
        else if (secondaryAttackAction.action.IsPressed()) phase = AttackInputPhase.Held;
        else return;

        switch (activeWeaponSlot)
        {
            case EquipmentSlot.MainHand:
                HandleMainHandSecondaryAction(phase);
                return;

            case EquipmentSlot.OffHand:
                HandleOffHandSecondaryAction(phase);
                return;

            default:
                activeWeaponSlot = EquipmentSlot.MainHand;
                HandleMainHandSecondaryAction(phase);
                return;
        }
    }

    private void HandleEquippedWeapon()
    {
        // Number-key actions change which equipped hand is treated as the active weapon.
        if (equipPrimaryAction != null && equipPrimaryAction.WasPressedThisFrame())
        {
            activeWeaponSlot = EquipmentSlot.MainHand;
            handAnimator.SetTrigger("Switch");
            UpdatePassiveWeaponEffect();
            return;
        }

        if (equipSecondaryAction != null && equipSecondaryAction.WasPressedThisFrame())
        {
            activeWeaponSlot = EquipmentSlot.OffHand;
            handAnimator.SetTrigger("Switch");
            UpdatePassiveWeaponEffect();
            return;
        }

        if (unequipAction != null && unequipAction.WasPressedThisFrame())
        {
            activeWeaponSlot = EquipmentSlot.None;
            handAnimator.SetTrigger("Switch");
            UpdatePassiveWeaponEffect();
        }
    }

    private void UpdatePassiveWeaponEffect()
    {
        // Exactly one passive element effect follows the currently active valid weapon.
        EElements equippedElement = EElements.None;

        if (PlayerManager.Instance != null && PlayerManager.Instance.PlayerEquipment.TryGetEquippedItem(activeWeaponSlot, out EquippedItem equippedItem) && TryGetWeaponDefinition(equippedItem, out ItemDefinition weaponDefinition)) equippedElement = weaponDefinition.ItemElement;

        if (ActiveElement != equippedElement)
        {
            ActiveElement = equippedElement;
            ActiveElementChanged?.Invoke();
        }

        StopAllPassiveElementEffects();

        if(passiveWeaponEffectSuppressed || passiveWeaponEffectResumeTimer > 0f) return;

        switch (equippedElement)
        {
            case EElements.None:
                return;

            case EElements.Water:
                PlayPassiveElementEffect(waterPassive);
                return;

            case EElements.Fire:
                PlayPassiveElementEffect(firePassive);
                return;

            case EElements.Ice:
                PlayPassiveElementEffect(icePassive);
                return;

            case EElements.Stone:
                PlayPassiveElementEffect(stonePassive);
                return;

            case EElements.Nature:
                PlayPassiveElementEffect(naturePassive);
                return;

            case EElements.Air:
                PlayPassiveElementEffect(airPassive);
                return;

            case EElements.Lightning:
                PlayPassiveElementEffect(lightningPassive);
                return;

            case EElements.Arcane:
                PlayPassiveElementEffect(arcanePassive);
                return;
        }
    }

    private void PlayPassiveElementEffect(ParticleSystem passiveEffect)
    {
        if (passiveEffect == null) return;
        ParticleSystem.EmissionModule emission = passiveEffect.emission;
        emission.enabled = true;
        if (!passiveEffect.isPlaying) passiveEffect.Play(true);
    }

    private void StopAllPassiveElementEffects()
    {
        StopPassiveElementEffect(waterPassive);
        StopPassiveElementEffect(firePassive);
        StopPassiveElementEffect(icePassive);
        StopPassiveElementEffect(stonePassive);
        StopPassiveElementEffect(naturePassive);
        StopPassiveElementEffect(airPassive);
        StopPassiveElementEffect(lightningPassive);
        StopPassiveElementEffect(arcanePassive);
    }

    private void StopPassiveElementEffect(ParticleSystem passiveEffect)
    {
        if (passiveEffect == null) return;
        ParticleSystem.EmissionModule emission = passiveEffect.emission;
        emission.enabled = false;
    }

    private void SetPassiveWeaponEffectSuppressed(bool suppressed)
    {
        if(passiveWeaponEffectSuppressed == suppressed) return;

        passiveWeaponEffectSuppressed = suppressed;

        if(suppressed)
        {
            StopAllPassiveElementEffects();
            return;
        }

        if(passiveWeaponEffectResumeTimer <= 0f) UpdatePassiveWeaponEffect();
    }

    private void HidePassiveWeaponEffectBriefly()
    {
        passiveWeaponEffectResumeTimer = Mathf.Max(passiveWeaponEffectResumeTimer, passiveEffectAttackHideDuration);
        StopAllPassiveElementEffects();
    }

    private void HandlePassiveWeaponEffectTimer()
    {
        if(passiveWeaponEffectResumeTimer <= 0f) return;

        passiveWeaponEffectResumeTimer -= Time.deltaTime;

        if(passiveWeaponEffectResumeTimer <= 0f && !passiveWeaponEffectSuppressed)
        {
            passiveWeaponEffectResumeTimer = 0f;
            UpdatePassiveWeaponEffect();
        }
    }

    private void HandleMainHandPrimaryAction(AttackInputPhase phase)
    {
        if (PlayerManager.Instance == null) return;

        ItemDefinition mainHandWeapon = null;

        switch (PlayerManager.Instance.PlayerEquipment.TryGetEquippedItem(EquipmentSlot.MainHand, out EquippedItem equippedItem))
        {
            case false:
                //No weapon is equipped in the main hand.
                return;

            case true:
                if (!TryGetWeaponDefinition(equippedItem, out mainHandWeapon)) return;
                break;
        }

        handAnimator.SetBool("PrimaryHand", true);

        switch (mainHandWeapon.ItemElement)
        {
            case EElements.None:
                //Main hand primary action without an element.
                break;

            case EElements.Water:
                //Main hand primary water attack.
                break;

            case EElements.Fire:
                if (phase == AttackInputPhase.Released)
                {
                    flamethrowerManaLockedUntilRelease = false;
                    StopFlamethrower();
                    break;
                }

                if(flamethrowerManaLockedUntilRelease) break;

                if (!TrySpendWeaponMana(mainHandWeapon, phase, false))
                {
                    flamethrowerManaLockedUntilRelease = true;
                    StopFlamethrower();
                    break;
                }

                if (phase == AttackInputPhase.Pressed)
                {
                    flamethrowerActive = true;
                    SetPassiveWeaponEffectSuppressed(true);
                    float damage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.Flamethrower);
                    SetAttackDamage(flamethrower.gameObject, damage);
                    handAnimator.SetBool("Shooting", true);
                    handAnimator.SetTrigger("Flamethrower");
                    if (!flamethrower.isPlaying) flamethrower.Play();
                    PlayPressSound(flamethrowerPressSFX);
                }

                if (phase == AttackInputPhase.Held)
                {
                    if(!flamethrowerActive) break;
                    handAnimator.SetBool("Shooting", true);
                    if (!flamethrower.isPlaying) flamethrower.Play();
                    PlayHeldSound(flamethrowerHeldSFX);
                }
                break;

            case EElements.Ice:
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(mainHandWeapon, phase, false)) break;
                HidePassiveWeaponEffectBriefly();
                float iceSniperDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.IceSniper);
                handAnimator.SetTrigger("IceSniper");
                PlayAttackParticles(iceSniper, iceSniperDamage);
                break;

            case EElements.Stone:
                //Main hand primary stone attack.
                break;

            case EElements.Nature:
                //Main hand primary nature attack.
                break;

            case EElements.Air:
                if (phase == AttackInputPhase.Released)
                {
                    StopAirSlash();
                    break;
                }

                if (!TrySpendWeaponMana(mainHandWeapon, phase, false))
                {
                    StopAirSlash();
                    break;
                }

                if (phase == AttackInputPhase.Pressed)
                {
                    SetPassiveWeaponEffectSuppressed(true);
                    float damage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.AirSlash);
                    SetAttackDamage(airSlash.gameObject, damage);
                    handAnimator.SetBool("Shooting", true);
                    handAnimator.SetTrigger("AirSlash");
                    if (!airSlash.isPlaying) airSlash.Play();
                    //PlayPressSound(flamethrowerPressSFX);
                }

                if (phase == AttackInputPhase.Held)
                {
                    handAnimator.SetBool("Shooting", true);
                    if (!airSlash.isPlaying) airSlash.Play();
                    //PlayHeldSound(flamethrowerHeldSFX);
                }
                break;

            case EElements.Lightning:
                if (phase == AttackInputPhase.Released)
                {
                    SetPassiveWeaponEffectSuppressed(false);
                    handAnimator.SetBool("Shooting", false);
                    break;
                }

                if (!TrySpendWeaponMana(mainHandWeapon, phase, false))
                {
                    SetPassiveWeaponEffectSuppressed(false);
                    handAnimator.SetBool("Shooting", false);
                    break;
                }

                SetPassiveWeaponEffectSuppressed(true);
                handAnimator.SetBool("Shooting", true);
                float chainDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.ChainLightning);
                chainLightningAttack.SetDamage(chainDamage);
                chainLightningAttack.TryFire();
                break;

            case EElements.Arcane:
                //Main hand primary arcane attack.
                break;
        }
    }

    private void HandleOffHandPrimaryAction(AttackInputPhase phase)
    {
        if (PlayerManager.Instance == null) return;

        ItemDefinition offHandWeapon = null;

        switch (PlayerManager.Instance.PlayerEquipment.TryGetEquippedItem(EquipmentSlot.OffHand, out EquippedItem equippedItem))
        {
            case false:
                //No weapon is equipped in the off hand.
                return;

            case true:
                if (!TryGetWeaponDefinition(equippedItem, out offHandWeapon)) return;
                break;
        }

        handAnimator.SetBool("PrimaryHand", true);

        switch (offHandWeapon.ItemElement)
        {
            case EElements.None:
                //Off hand primary action without an element.
                break;

            case EElements.Water:
                //Off hand primary water attack.
                break;
            case EElements.Fire:
                if (phase == AttackInputPhase.Released)
                {
                    flamethrowerManaLockedUntilRelease = false;
                    StopFlamethrower();
                    break;
                }

                if(flamethrowerManaLockedUntilRelease) break;

                if (!TrySpendWeaponMana(offHandWeapon, phase, false))
                {
                    flamethrowerManaLockedUntilRelease = true;
                    StopFlamethrower();
                    break;
                }

                if (phase == AttackInputPhase.Pressed)
                {
                    flamethrowerActive = true;
                    SetPassiveWeaponEffectSuppressed(true);
                    float damage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.Flamethrower);
                    SetAttackDamage(flamethrower.gameObject, damage);
                    handAnimator.SetBool("Shooting", true);
                    handAnimator.SetTrigger("Flamethrower");
                    if (!flamethrower.isPlaying) flamethrower.Play();
                    PlayPressSound(flamethrowerPressSFX);
                }

                if (phase == AttackInputPhase.Held)
                {
                    if(!flamethrowerActive) break;
                    handAnimator.SetBool("Shooting", true);
                    if (!flamethrower.isPlaying) flamethrower.Play();
                    PlayHeldSound(flamethrowerHeldSFX);
                }
                break;

            case EElements.Ice:
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(offHandWeapon, phase, false)) break;
                HidePassiveWeaponEffectBriefly();
                float iceSniperDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.IceSniper);
                handAnimator.SetTrigger("IceSniper");
                PlayAttackParticles(iceSniper, iceSniperDamage);
                break;
            case EElements.Stone:
                //Off hand primary stone attack.
                break;

            case EElements.Nature:
                //Off hand primary nature attack.
                break;

            case EElements.Air:
                if (phase == AttackInputPhase.Released)
                {
                    StopAirSlash();
                    break;
                }

                if (!TrySpendWeaponMana(offHandWeapon, phase, false))
                {
                    StopAirSlash();
                    break;
                }

                if (phase == AttackInputPhase.Pressed)
                {
                    SetPassiveWeaponEffectSuppressed(true);
                    float damage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.AirSlash);
                    SetAttackDamage(airSlash.gameObject, damage);
                    handAnimator.SetBool("Shooting", true);
                    handAnimator.SetTrigger("AirSlash");
                    if (!airSlash.isPlaying) airSlash.Play();
                    //PlayPressSound(flamethrowerPressSFX);
                }

                if (phase == AttackInputPhase.Held)
                {
                    handAnimator.SetBool("Shooting", true);
                    if (!airSlash.isPlaying) airSlash.Play();
                    //PlayHeldSound(flamethrowerHeldSFX);
                }
                break;

            case EElements.Lightning:
                if (phase == AttackInputPhase.Released)
                {
                    SetPassiveWeaponEffectSuppressed(false);
                    handAnimator.SetBool("Shooting", false);
                    break;
                }

                if (!TrySpendWeaponMana(offHandWeapon, phase, false))
                {
                    SetPassiveWeaponEffectSuppressed(false);
                    handAnimator.SetBool("Shooting", false);
                    break;
                }

                SetPassiveWeaponEffectSuppressed(true);
                handAnimator.SetBool("Shooting", true);
                float chainDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.ChainLightning);
                chainLightningAttack.SetDamage(chainDamage);
                chainLightningAttack.TryFire();
                break;

            case EElements.Arcane:
                //Off hand primary arcane attack.
                break;
        }
    }

    private void HandleMainHandSecondaryAction(AttackInputPhase phase)
    {
        if (PlayerManager.Instance == null) return;

        ItemDefinition mainHandWeapon = null;

        switch (PlayerManager.Instance.PlayerEquipment.TryGetEquippedItem(EquipmentSlot.MainHand, out EquippedItem equippedItem))
        {
            case false:
                //No weapon is equipped in the main hand.
                return;

            case true:
                if (!TryGetWeaponDefinition(equippedItem, out mainHandWeapon)) return;
                break;
        }

        handAnimator.SetBool("PrimaryHand", false);

        switch (mainHandWeapon.ItemElement)
        {
            case EElements.None:
                //Main hand secondary action without an element.
                break;

            case EElements.Water:
                //Main hand secondary water attack.
                break;

            case EElements.Fire:
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(mainHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();

                handAnimator.SetTrigger("Fire");
                handAnimator.SetTrigger("FlameSnap");

                Ray attackRay = new Ray(cam.transform.position, cam.transform.forward);
                int triggerMask = ~LayerMask.GetMask("Trigger");

                if (Physics.Raycast(attackRay, out RaycastHit hit, 50f, triggerMask))
                {
                    float damage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.Flamesnap);
                    GameObject impact = Instantiate(flameSnap, hit.point, Quaternion.LookRotation(hit.normal));
                    SetAttackDamage(impact, damage);
                    Destroy(impact, 2f);
                }
                break;

            case EElements.Ice:
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(mainHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();
                float iceShotgunDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.IceShotgun);
                PlayAttackParticles(iceShotgun, iceShotgunDamage);
                handAnimator.SetTrigger("IceShotgun");
                break;

            case EElements.Stone:
                //Main hand secondary stone attack.
                break;

            case EElements.Nature:
                //Main hand secondary nature attack.
                break;

            case EElements.Air:
                //Main hand secondary air attack.
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(mainHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();
                airBuffActive = true;
                airBuffTimer = airBuffDuration;
                if (!airBuff.isPlaying) airBuff.Play();
                handAnimator.SetTrigger("AirBuff");
                break;

            case EElements.Lightning:
                //Main hand secondary lightning attack.
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(mainHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();
                float thunderDashDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.ThunderDash);
                ThunderDash(thunderDashDamage);
                handAnimator.SetTrigger("ThunderDash");
                break;

            case EElements.Arcane:
                //Main hand secondary arcane attack.
                break;
        }
    }

    private void HandleOffHandSecondaryAction(AttackInputPhase phase)
    {
        if (PlayerManager.Instance == null) return;

        ItemDefinition offHandWeapon = null;

        switch (PlayerManager.Instance.PlayerEquipment.TryGetEquippedItem(EquipmentSlot.OffHand, out EquippedItem equippedItem))
        {
            case false:
                //No weapon is equipped in the off hand.
                return;

            case true:
                if (!TryGetWeaponDefinition(equippedItem, out offHandWeapon)) return;
                break;
        }

        handAnimator.SetBool("PrimaryHand", false);

        switch (offHandWeapon.ItemElement)
        {
            case EElements.None:
                //Off hand secondary action without an element.
                break;

            case EElements.Water:
                //Off hand secondary water attack.
                break;

            case EElements.Fire:
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(offHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();

                handAnimator.SetTrigger("Fire");
                handAnimator.SetTrigger("FlameSnap");

                Ray attackRay = new Ray(cam.transform.position, cam.transform.forward);
                int triggerMask = ~LayerMask.GetMask("Trigger");

                if (Physics.Raycast(attackRay, out RaycastHit hit, 50f, triggerMask))
                {
                    float damage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.Flamesnap);
                    GameObject impact = Instantiate(flameSnap, hit.point, Quaternion.LookRotation(hit.normal));
                    SetAttackDamage(impact, damage);
                    Destroy(impact, 2f);
                }
                break;

            case EElements.Ice:
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(offHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();
                float iceShotgunDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.IceShotgun);
                handAnimator.SetTrigger("IceShotgun");
                PlayAttackParticles(iceShotgun, iceShotgunDamage);
                break;

            case EElements.Stone:
                //Off hand secondary stone attack.
                break;

            case EElements.Nature:
                //Off hand secondary nature attack.
                break;

            case EElements.Air:
                //Main hand secondary air attack.
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(offHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();
                airBuffActive = true;
                airBuffTimer = airBuffDuration;
                if (!airBuff.isPlaying) airBuff.Play();
                handAnimator.SetTrigger("AirBuff");
                break;

            case EElements.Lightning:
                //Main hand secondary lightning attack.
                if (phase != AttackInputPhase.Pressed) break;
                if (!TrySpendWeaponMana(offHandWeapon, phase, true)) break;
                HidePassiveWeaponEffectBriefly();
                float thunderDashDamage = weaponDamage.GetDamage(equippedItem, PlayerAttacks.ThunderDash);
                ThunderDash(thunderDashDamage);
                handAnimator.SetTrigger("ThunderDash");
                break;

            case EElements.Arcane:
                //Off hand secondary arcane attack.
                break;
        }
    }

    private void PlayAttackParticles(ParticleSystem prefab, float damage)
    {
        ParticleSystem particles = Instantiate(prefab, attackOrigin.position, attackOrigin.rotation);
        SetAttackDamage(particles.gameObject, damage);
        particles.Play();
    }

    private void SetAttackDamage(GameObject attackObject, float damage)
    {
        if(attackObject == null) return;

        foreach(MonoBehaviour attackScript in attackObject.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if(attackScript is not IAttack attack) continue;
            attack.SetDamage(damage);
            return;
        }

        Debug.LogWarning($"No attack script was found on {attackObject.name}.");
    }

    private void HandleAirBuffTimer()
    {
        if (airBuffActive == false) return;
        airBuffTimer -= Time.deltaTime;
        if (airBuffTimer <= 0)
        {
            airBuffTimer = airBuffDuration;
            airBuffActive = false;
            StopAirBuff();
        }
    }

    private bool TryGetWeaponDefinition(EquippedItem equippedItem, out ItemDefinition definition)
    {
        // Resolve loadout instance -> inventory entry -> immutable definition in one guarded path.
        definition = null;

        if (PlayerManager.Instance == null || itemCatalog == null) return false;
        if (equippedItem == null || string.IsNullOrWhiteSpace(equippedItem.instanceID)) return false;

        if (!PlayerManager.Instance.PlayerInventory.TryFindByInstanceID(equippedItem.instanceID, out InventoryEntry inventoryEntry))
        {
            Debug.LogWarning($"Equipped item '{equippedItem.instanceID}' was not found in the player inventory.");
            return false;
        }

        if (!itemCatalog.TryGetItemDefinition(inventoryEntry.item.definitionID, out definition))
        {
            Debug.LogWarning($"Could not find item definition '{inventoryEntry.item.definitionID}'.");
            return false;
        }

        if (definition.ItemType == ItemType.Weapon) return true;

        Debug.LogWarning($"{definition.ItemName} is equipped in {equippedItem.slot}, but it is not a weapon.");
        definition = null;
        return false;
    }

    private void HandleLook()
    {
        // Mouse deltas are already frame-based; controller input is scaled by delta time.
        if (!canMove) return;
        Vector2 lookInput = lookAction.action.ReadValue<Vector2>();

        if (lookAction.action.activeControl?.device is Mouse) lookInput *= mouseSensitivity;
        else lookInput *= gamePadSensitivity * Time.deltaTime;

        transform.Rotate(Vector3.up * lookInput.x);
        pitch -= lookInput.y;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        cameraTarget.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void TryInteract()
    {
        // The collider or any parent may implement the interaction contract.
        Debug.Log("Interact input received");

        if (!canMove)
        {
            Debug.LogWarning("Interaction blocked because canMove is false");
            return;
        }

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        Debug.DrawRay(ray.origin, ray.direction * interactionDistance, Color.red, 2f);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            Debug.Log("Raycast hit nothing");
            return;
        }

        Debug.Log($"Raycast hit: {hit.collider.name}");

        IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();

        if (interactable == null)
        {
            Debug.LogWarning($"{hit.collider.name} has no IInteractable component on it or its parents");
            return;
        }

        Debug.Log($"Interacting with: {hit.collider.name}");
        interactable.Interact(this);
    }

    public void SetCursorLocked(bool locked)
    {
        playerUI.SetCursorLocked(locked);
    }

    public void SetGameplayEnabled(bool enabled)
    {
        canMove = enabled;
    }

    public void TakeDamage(float damage)
    {
        ReceiveDamage(damage, EElements.None);
    }

    public void TakeDamage(float damage, Element element)
    {
        ReceiveDamage(damage, ElementConverter.ToPlayerElement(element));
    }

    private void ReceiveDamage(float damage, EElements element)
    {
        if (!canTakeDamage || playerCombatStats.IsDead)
            return;

        canTakeDamage = false;
        iFrameTimer = iFrameMax;

        playerCombatStats.TakeDamage(damage, element);
    }

    public void ActivateRunePanel(Pedestal pedastal, int equippedRuneID)
    {
        playerUI.OpenRuneSelection(pedastal, equippedRuneID);
    }

    //Audio Jank
    public void PlayPressSound(AudioClip soundEffect)
    {
        if(soundEffect == null || oneShotSource == null) return;
        oneShotSource.PlayOneShot(soundEffect);
    }

    public void PlayHeldSound(AudioClip soundEffect)
    {
        if(soundEffect == null || heldSource == null) return;
        if(heldSource.isPlaying && heldSource.clip == soundEffect) return;

        heldSource.clip = soundEffect;
        heldSource.loop = true;
        heldSource.Play();
    }

    public void PlayReleaseSound(AudioClip soundEffect)
    {
        StopHeldSound();

        if(soundEffect == null || oneShotSource == null) return;
        oneShotSource.PlayOneShot(soundEffect);
    }

    private void StopHeldSound()
    {
        if(heldSource == null) return;

        heldSource.Stop();
        heldSource.clip = null;
        heldSource.loop = false;
    }

    private void ApplySettings()
    {
        SettingsManager settings = SettingsManager.Instance;

        mouseSensitivity = settings.MouseSensitivity;
        cinemachineCam.Lens.FieldOfView = settings.FieldOfView;
        handBob.SetBobbingEnabled(settings.BobbingEnabled);
    }

    private bool TrySpendWeaponMana(ItemDefinition weapon, AttackInputPhase phase, bool secondary)
    {
        if (weapon == null || weapon.ItemElement == EElements.None || phase == AttackInputPhase.Released) return true;
        float cost = secondary ? weapon.SecondaryManaCost : weapon.PrimaryManaCost;
        bool perSecond = secondary ? weapon.SecondaryManaPerSecond : weapon.PrimaryManaPerSecond;
        if (!perSecond && phase != AttackInputPhase.Pressed) return true;
        return elementalMana != null && elementalMana.TrySpend(weapon.ItemElement, perSecond ? cost * Time.deltaTime : cost);
    }

    private void RegenerateElementalMana()
    {
        if (elementalMana == null) return;
        elementalMana.RestoreAll(elementalManaRegenerationRate * Time.deltaTime);
    }

    private void StopFlamethrower()
    {
        bool shouldPlayRelease = flamethrowerActive;
        flamethrowerActive = false;
        handAnimator.SetBool("Shooting", false);
        if(flamethrower != null && flamethrower.isPlaying) flamethrower.Stop();
        StopHeldSound();
        SetPassiveWeaponEffectSuppressed(false);
        if(shouldPlayRelease) PlayPressSound(flamethrowerReleaseSFX);
    }

    private void StopAirSlash()
    {
        bool wasPlaying = airSlash != null && airSlash.isPlaying;
        handAnimator.SetBool("Shooting", false);
        if (wasPlaying) airSlash.Stop();
        SetPassiveWeaponEffectSuppressed(false);
        //if (wasPlaying) PlayReleaseSound(flamethrowerReleaseSFX);
    }

    private void StopAirBuff()
    {
        bool wasPlaying = airBuff != null && airBuff.isPlaying;
        if (wasPlaying) airBuff.Stop();
    }

    public void ThunderDash(float damage)
    {
        CharacterController controller = GetComponent<CharacterController>();
        if (controller == null) return;

        Vector3 previousPos = controller.transform.position;

        if (cam == null) return;
        Vector3 direction = cam.transform.forward;
        direction.y = 0f;
        direction.Normalize();

        Vector3 center = transform.TransformPoint(controller.center);
        float radius = controller.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        float height = Mathf.Max(controller.height * transform.lossyScale.y, radius * 2f);
        Vector3 bottom = center + Vector3.down * (height * 0.5f - radius);
        Vector3 top = center + Vector3.up * (height * 0.5f - radius);

        float distance = teleportRange;

        if (Physics.CapsuleCast(bottom, top, radius, direction, out RaycastHit hit, teleportRange, teleportObstructionMask, QueryTriggerInteraction.Ignore))
        {
            distance = Mathf.Max(0f, hit.distance - wallClearance);
        }

        controller.enabled = false;
        transform.position += direction * distance;
        Vector3 newPos = controller.transform.position;

        Collider[] colliders = GetObjectsBetweenPoints(previousPos, newPos);
        HashSet<IDamageable> damagedEnemies = new();

        foreach (Collider hitCollider in colliders)
        {
            IDamageable enemy = hitCollider.GetComponentInParent<IDamageable>();
            if (enemy == null || !damagedEnemies.Add(enemy)) continue;
            DamageUtil.Hit(hitCollider, damage, Element.Lightning);
        }

        Physics.SyncTransforms();
        controller.enabled = true;
    }


    public Collider[] GetObjectsBetweenPoints(Vector3 pointA, Vector3 pointB)
    {
        return Physics.OverlapCapsule(pointA, pointB, thunderDashCheckRadius, thunderDashCollisionMask, QueryTriggerInteraction.Ignore);
    }


    public void OnDrawGizmos()
    {
        Gizmos.DrawSphere(groundCheckOrigin.position, 1f);
    }
}
