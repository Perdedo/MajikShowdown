using System;
using System.Collections.Generic;
using Mirror;
using Mirror.Examples.Billiards;
using UnityEngine;
using UnityEngine.Events;

public class SpellCollider : NetworkBehaviour
{
    [Range(0f, 100f)][SerializeField] float bounceRandomness = 10;
    public GameObject mesh;
    public StaticRB rb;
    public StatTypes stats;
    public Spell OwnerSpell;
    [NonSerialized] float pierceCount, bounceCount;
    [NonSerialized] public bool primarySpell;
    bool HitOnCooldown;
    int hitCounter = 0;
    bool CollisionOnCooldown;
    Timer HitTimer = new Timer(false);
    Timer CollisionTimer = new Timer(false);
    [NonSerialized] public float LifeTime = 0;
    [HideInInspector] public List<TriggerInfo> triggerInfos = new List<TriggerInfo>();
    [NonSerialized] public Vector3 previousVelocity;

    public UnityEvent OnCast = new UnityEvent(), OnHit = new UnityEvent(), OnDeath = new UnityEvent();
    //public Collider spellCol;
    [NonSerialized] public RaycastHit[] collisionBuffer = new RaycastHit[64];
    [NonSerialized] public HashSet<Collider> previousColisions = new HashSet<Collider>();
    [NonSerialized] public Collider[] staticCollisionsBuffer = new Collider[64];
    //[NonSerialized] public Collider[] previousStaticColisions;
    [NonSerialized] public int inverseBounceMultiplier = 1;
    [HideInInspector] public bool UseAcceleration = false;
    [NonSerialized] public Transform SpawnTransform;
    [NonSerialized] public Vector3 SpawnPoint;
    [SerializeField] private AudioSource spellSFXSource;
    public int VFXIndex = -1;
    public bool SeeMesh;
    public struct TrajectoryInfo
    {
        public Vector3 Forward;
        public Vector3 Right;
        public Vector3 Up;
        public void Reset()
        {
            Forward = Vector3.zero;
            Right = Vector3.zero;
            Up = Vector3.zero;
        }
    }
    bool expanding = true;
    float currentSize = 0;
    public TrajectoryInfo TrajectoryTransform;
    float velocityMagnitude;
    Vector3 velocityDir;
    public bool MarkedToDie = false;
    [SyncVar(hook = nameof(ChangeVisibility))] public bool isVisible = false;

    private void Awake()
    {
        if (spellSFXSource == null) spellSFXSource = GetComponent<AudioSource>();
        if (spellSFXSource == null) spellSFXSource = gameObject.AddComponent<AudioSource>();

        spellSFXSource.playOnAwake = false;
        spellSFXSource.spatialBlend = 1f;
    }

    public void PlaySpellSFX(Elements element, SpellTypes type, int clipIndex)
    {
        if (AudioController.instance == null || clipIndex < 0) return;

        if (spellSFXSource == null)
        {
            spellSFXSource = GetComponent<AudioSource>();
            if (spellSFXSource == null) spellSFXSource = gameObject.AddComponent<AudioSource>();
        }

        AudioController.instance.PlaySpellSFX(spellSFXSource, element, type, clipIndex);
    }

    //[Server]
    public void Initialize(Spell owner, bool isPrimary)
    {
        SetTrajectoryForward(transform.forward);
        OwnerSpell = owner;
        primarySpell = isPrimary;
        stats = OwnerSpell.coreNode.FinalStats;
        pierceCount = stats.Piercing;
        bounceCount = stats.Bounce;

        if (primarySpell)
        {
            InitiateTriggeredSpells();
        }

        OnCast.Invoke();

        mesh.transform.localScale = Vector3.zero;

        if (OwnerSpell.Caster.network)
        {
            isVisible = true;
            if (isServer)
            {
                SetInitialScale();
            }
        }
        else
        {
            mesh.gameObject.SetActive(true);
        }

        if (OwnerSpell.coreNode.Type == SpellTypes.Explosion)
        {
            //float extraDuration = Mathf.Min(1, stats.Duration * 0.2f);
            float roundedDuration = Mathf.Round((stats.Duration) * 10) / 10;
            VFXIndex = BuffersControl.Instance.SpawnEffect(OwnerSpell.coreNode.Element, OwnerSpell.coreNode.Type, transform, Mathf.Round((stats.Size / 2)*1.1f * 10) / 10, roundedDuration);
        }
        else if (OwnerSpell.coreNode.Type == SpellTypes.Area)
        {
            float roundedDuration = Mathf.Round(stats.Duration * 10) / 10;
            VFXIndex = BuffersControl.Instance.SpawnEffect(OwnerSpell.coreNode.Element, OwnerSpell.coreNode.Type, transform, Mathf.Round(stats.Size * 10) / 10, roundedDuration);
        }
        else
        {
            VFXIndex = BuffersControl.Instance.SpawnEffect(OwnerSpell.coreNode.Element, OwnerSpell.coreNode.Type, transform, Mathf.Round(stats.Size * 10) / 10);
        }
    }

    [ClientRpc]
    public void SetInitialScale()
    {
        mesh.transform.localScale = Vector3.zero;
    }

    public void ChangeVisibility(bool oldVal, bool newVal)
    {
        mesh.gameObject.SetActive(newVal);
    }

    //[Server]
    public void UpdateCollider()
    {
        hitCounter = 0;
        velocityMagnitude = rb.Velocity.magnitude;
        velocityDir = velocityMagnitude > 0.0001f ? rb.Velocity / velocityMagnitude : Vector3.zero;
        if (HitOnCooldown)
        {
            HitOnCooldown = HitTimer.timer(OwnerSpell.coreNode.HitCooldown, Time.deltaTime, true, false);
        }
        if (CollisionOnCooldown)
        {
            CollisionOnCooldown = CollisionTimer.timer(0.01f, Time.deltaTime, true, false);
        }
        if (!CollisionOnCooldown)
        {
            if (velocityMagnitude > 0.1f)
            {
                CheckMovingColisions();
            }
            else if (!HitOnCooldown)
            {
                CheckStationaryCollisions();
            }
            if (hitCounter > 0)
            {
                HitOnCooldown = true;
                HitTimer.SetTimer(0);
            }
        }
        if (OwnerSpell.coreNode.Type != SpellTypes.Area || !expanding)
        {
            if (UseAcceleration)
            {
                rb.LerpToVelocity(OwnerSpell.coreNode.GetVelocity(this), stats.Speed * 2);
                SetTrajectoryForward(rb.Velocity);
            }
            else
            {
                rb.CancelLerp();
                rb.Velocity = OwnerSpell.coreNode.GetVelocity(this);
            }
        }

        previousVelocity = rb.Velocity;
        foreach (TriggerInfo t in triggerInfos)
        {
            t.UpdateTrigger();
        }

        Expand();

        LifeTime += Time.deltaTime;
        if (OwnerSpell.coreNode.trajectory == null || OwnerSpell.coreNode.trajectory.trajectoryType != SpellTrajectory.TrajectoryType.Boomerang)
        {
            if (LifeTime >= stats.Duration)
            {
                MarkedToDie = true;
            }
        }
        if (velocityMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(velocityDir);
        }
        if (SeeMesh)
        {
            mesh.transform.localScale = Vector3.one * currentSize;
        }

        //Debug.DrawRay(transform.position, TrajectoryTransform.Forward * 5, Color.red);
        if (MarkedToDie)
        {
            BuffersControl.Instance.UnspawnEffect(OwnerSpell.coreNode.Element, OwnerSpell.coreNode.Type, VFXIndex);
            /*if (OwnerSpell.coreNode.Type != SpellTypes.Explosion)
            {
                BuffersControl.Instance.UnspawnEffect(OwnerSpell.coreNode.Element, OwnerSpell.coreNode.Type, VFXIndex);
            }*/
            Die();
        }

    }
    //[Server]
    void CheckMovingColisions()
    {
        float castRadius = Mathf.Max(0.001f, (currentSize * 0.5f) - 0.01f);
        int amount = Physics.SphereCastNonAlloc(transform.position, castRadius, velocityDir, collisionBuffer, velocityMagnitude * Time.deltaTime, OwnerSpell.spellCollisionLayers);
        RaycastHit closest = default;
        float closestDist = float.MaxValue;
        bool foundClosest = false;
        if (amount == collisionBuffer.Length)
        {
            RaycastHit[] temporaryBuffer = Physics.SphereCastAll(transform.position, castRadius, velocityDir, velocityMagnitude * Time.deltaTime, OwnerSpell.spellCollisionLayers); ;
            foreach (RaycastHit hit in temporaryBuffer)
            {
                if (isValidHit(hit))
                {
                    HandleCollision(hit.collider);
                    getClosest(hit);
                }

            }
            SetPreviousCollisions(temporaryBuffer);
        }
        else
        {
            for (int i = 0; i < amount; i++)
            {
                if (isValidHit(collisionBuffer[i]))
                {
                    HandleCollision(collisionBuffer[i].collider);
                    getClosest(collisionBuffer[i]);
                }
            }
            SetPreviousCollisions(collisionBuffer);
        }
        if (foundClosest)
        {
            if (pierceCount < 1 || LayerMaskUtility.BelongsInMask(closest.collider.gameObject.layer, OwnerSpell.Caster.ObjectLayer))
            {
                CheckBounce(closest);
            }
        }

        void getClosest(RaycastHit hit)
        {
            if (closest.collider == null)
            {
                closest = hit;
                closestDist = hit.distance;
                foundClosest = true;
                return;
            }
            else if (hit.point == Vector3.zero)
            {
                return;
            }
            bool hitIsObject = LayerMaskUtility.BelongsInMask(hit.collider.gameObject.layer, OwnerSpell.Caster.ObjectLayer);
            bool closestIsObject = LayerMaskUtility.BelongsInMask(closest.collider.gameObject.layer, OwnerSpell.Caster.ObjectLayer);
            if (hitIsObject && !closestIsObject)
            {
                closest = hit;
                closestDist = hit.distance;
                foundClosest = true;
                return;
            }
            if (!hitIsObject && closestIsObject)
            {
                return;
            }
            if (hit.distance < closestDist)
            {
                closest = hit;
                closestDist = hit.distance;
                foundClosest = true;
            }
        }
        bool isValidHit(RaycastHit hit)
        {
            if (hit.collider == null) return false;
            if (hit.collider.gameObject == gameObject) return false;
            if (!OwnerSpell.coreNode.HitOnStay && previousColisions != null && previousColisions.Contains(hit.collider)) return false;
            float dot = Vector3.Dot(velocityDir, hit.normal);
            if (dot >= 0) return false;
            return true;
        }
        void SetPreviousCollisions(RaycastHit[] buffer)
        {

            if (!OwnerSpell.coreNode.HitOnStay)
            {
                previousColisions.Clear();
                for (int i = 0; i < amount; i++)
                {
                    if (buffer[i].collider.gameObject == gameObject) continue;
                    previousColisions.Add(buffer[i].collider);
                }
            }
        }

    }
    public void CheckStationaryCollisions()
    {
        int amount = Physics.OverlapSphereNonAlloc(transform.position, currentSize / 2, staticCollisionsBuffer, OwnerSpell.spellCollisionLayers);
        for (int i = 0; i < amount; i++)
        {
            Collider col = staticCollisionsBuffer[i];
            if (col.gameObject == gameObject) continue;
            if (!OwnerSpell.coreNode.HitOnStay && previousColisions != null && previousColisions.Contains(col)) continue;
            HandleCollision(staticCollisionsBuffer[i]);
        }
        if (!OwnerSpell.coreNode.HitOnStay)
        {
            previousColisions.Clear();
            for (int i = 0; i < amount; i++)
            {
                previousColisions.Add(staticCollisionsBuffer[i]);
            }
        }
    }
    //[Server]
    void HandleCollision(Collider col)
    {
        if (LayerMaskUtility.BelongsInMask(col.gameObject.layer, OwnerSpell.Caster.EnemyLayer))
        {
            if (HitOnCooldown) return;

            OnHit.Invoke();
            CollideCreature(col);
        }
        else if (LayerMaskUtility.BelongsInMask(col.gameObject.layer, OwnerSpell.Caster.PlayerLayer))
        {
            if (HitOnCooldown) return;

            OnHit.Invoke();
            CollideCreature(col, true);
        }
        else
        {
            OnHit.Invoke();
            CollideObject(col);
        }
    }
    /*void OnDrawGizmos()
    {
        Gizmos.DrawSphere(transform.position + rb.Velocity.normalized * stats.Speed * Time.deltaTime, currentSize / 2);
    }*/
    //[Server]
    void Expand()
    {
        if (expanding)
        {
            float scaleTime;
            switch (OwnerSpell.coreNode.Type)
            {
                case SpellTypes.Explosion:
                    scaleTime = stats.Duration;
                    break;
                default:
                    scaleTime = 0.2f;
                    break;
            }
            if (LifeTime <= scaleTime)
            {
                currentSize = Mathf.Lerp(0, stats.Size, LifeTime / scaleTime);
            }
            else
            {
                currentSize = stats.Size;
                expanding = false;
            }
        }
    }
    //[Server]
    public void SetTrajectoryForward(Vector3 forward)
    {
        Vector3 f = forward.normalized;
        //if (f.sqrMagnitude < 0.0001f) return;

        Vector3 referenceUp = Vector3.up;

        // If forward is too close to world up/down, use another reference axis.
        if (Mathf.Abs(Vector3.Dot(f, Vector3.up)) > 0.999f)
        {
            referenceUp = Vector3.forward;
        }

        Vector3 right = Vector3.Cross(referenceUp, f).normalized;
        if (right.sqrMagnitude < 0.0001f)
        {
            // Fallback in case referenceUp and forward are still parallel
            right = Vector3.Cross(Vector3.right, f).normalized;
        }

        Vector3 up = Vector3.Cross(f, right).normalized;

        TrajectoryTransform.Forward = f;
        TrajectoryTransform.Right = right;
        TrajectoryTransform.Up = up;
    }
    //[Server]
    public void InitiateTriggeredSpells()
    {
        foreach (SpellTrigger t in OwnerSpell.triggers)
        {
            triggerInfos.Add(new TriggerInfo(t));
        }
        foreach (TriggerInfo t in triggerInfos)
        {
            if (t.Trigger.TriggeredSpell == null) continue;
            switch (t.Trigger.trigger)
            {
                case SpellTrigger.Triggers.OnCast:
                    AddSpellToEvent(OnCast, t.Trigger.TriggeredSpell, t);
                    break;
                case SpellTrigger.Triggers.OnHit:
                    AddSpellToEvent(OnHit, t.Trigger.TriggeredSpell, t);
                    break;
                case SpellTrigger.Triggers.OnDeath:
                    AddSpellToEvent(OnDeath, t.Trigger.TriggeredSpell, t);
                    break;
            }
        }
    }
    //[Server]
    public void AddSpellToEvent(UnityEvent e, Spell spell, TriggerInfo trigger)
    {
        UnityAction action = () =>
        {
            if (!trigger.SpellOnCooldown)
            {
                if (OwnerSpell.Caster.network)
                {
                    SpellColliderManager.Instance.ServerInitializeSpellCollider(spell, transform.position, transform.forward);
                }
                else
                {
                    SpellColliderManager.Instance.InitializeSpellCollider(spell, transform.position, transform.forward);
                }
                trigger.SpellOnCooldown = true;
            }
        };
        e.AddListener(action);
    }
    //[Server]
    public Vector3 ToTrajDirection(Vector3 rawDir)
    {
        return TrajectoryTransform.Forward * rawDir.z + TrajectoryTransform.Up * rawDir.y + TrajectoryTransform.Right * rawDir.x;
    }
    //bool routineStarted;
    //[Server]
    /*IEnumerator StartHitCooldown()
    {
        routineStarted = true;
        yield return new WaitForEndOfFrame();
        HitOnCooldown = true;
        HitTimer.SetTimer(0);
        routineStarted = false;
    }*/
    /*IEnumerator ColideCooldown(float cooldown)
    {
        CollisionOnCooldown = true;
        yield return new WaitForSeconds(cooldown);
        CollisionOnCooldown = false;
    }*/
    /*[Server]
    void OnTriggerEnter(Collider other)
    {
        if (!isServer)
        {
            return;
        }
        if (!OwnerSpell.coreNode.HitOnStay)
        {
            HandleTrigger(other);
        }
    }
    [Server]
    void OnTriggerStay(Collider other)
    {
        if (!isServer)
        {
            return;
        }
        if (OwnerSpell.coreNode.HitOnStay)
        {
            HandleTrigger(other);
        }
    }
    [Server]
    public void HandleTrigger(Collider other)
    {

        CollisionData ColData = new CollisionData(other, this);
        if (OwnerSpell.coreNode.Collisions.Enemies && LayerMaskUtility.BelongsInMask(other.gameObject.layer, OwnerSpell.Caster.EnemyLayer))
        {
            if (HitOnCooldown) return;
            OnHit.Invoke();
            CollideCreature(ColData);
        }
        else if (OwnerSpell.coreNode.Collisions.Players && LayerMaskUtility.BelongsInMask(other.gameObject.layer, OwnerSpell.Caster.PlayerLayer))
        {
            if (HitOnCooldown) return;
            OnHit.Invoke();
            CollideCreature(ColData);
        }
        else if (OwnerSpell.coreNode.Collisions.Objects && LayerMaskUtility.BelongsInMask(other.gameObject.layer, OwnerSpell.Caster.ObjectLayer))
        {
            OnHit.Invoke();
            CollideObject(ColData);
        }
    }*/

    //[Server]
    public void CollideObject(Collider col)
    {

    }

    //[Server]
    public void CollideCreature(Collider col, bool isPlayer = false)
    {
        //if (OwnerSpell.coreNode.HitCooldown > 0 && !routineStarted) StartCoroutine(StartHitCooldown());
        if (isPlayer && OwnerSpell.Caster.player != null)
        {
            if (!((OwnerSpell.coreNode.Collisions.Self && col.gameObject == OwnerSpell.Caster.player.gameObject) || (OwnerSpell.coreNode.Collisions.Allies && col.gameObject != OwnerSpell.Caster.player.gameObject)))
            {
                return;
            }
        }

        hitCounter++;
        IGameCharacter character = col.GetComponent<IGameCharacter>();
        if (character != null)
        {
            foreach (SpellEffect e in OwnerSpell.spellEffects)
            {
                e.ApplyEffect(character.DamageHandler);
            }
            character.Knockback(((col.transform.position - transform.position) + rb.Velocity).normalized, stats.Knockback);

        }
        if (pierceCount >= 1)
        {
            pierceCount--;
        }
    }

    //[Server]
    public void CheckBounce(RaycastHit data)
    {
        if (bounceCount >= 1)
        {
            bounceCount--;
            Bounce(data);
            CollisionOnCooldown = true;
            CollisionTimer.SetTimer(0);
            //StartCoroutine(ColideCooldown(0.1f));
        }
        else
        {
            if (OwnerSpell.coreNode.DieOnObjectCollide)
            {
                MarkedToDie = true;
            }
        }
    }

    //[Server]
    public void Bounce(RaycastHit data)
    {

        previousVelocity = Vector3.zero;
        inverseBounceMultiplier *= -1;
        Vector3 normal = data.normal;
        if (data.point == Vector3.zero)
        {
            //normal = -rb.Velocity.normalized;
            //Debug.DrawRay(transform.position, previousVelocity.normalized * currentSize * 10, Color.green, 2);
            RaycastHit hit;
            if (Physics.Raycast(transform.position, -data.normal, out hit, currentSize * 10, OwnerSpell.spellCollisionLayers))
            {
                normal = hit.normal;
            }
            else if (Physics.Raycast(transform.position, velocityDir, out hit, currentSize * 10, OwnerSpell.spellCollisionLayers))
            {
                normal = hit.normal;
            }
            else if (Physics.Raycast(transform.position, (data.collider.transform.position - transform.position).normalized, out hit, currentSize * 10, OwnerSpell.spellCollisionLayers))
            {
                normal = hit.normal;
            }
            /*else
            {
                Debug.LogWarning("Failed to find normal for bounce, this should not happen. " + data.collider.gameObject.name);
            }*/
            /* else if (Physics.Raycast(transform.position, previousVelocity.normalized, out hit, currentSize * 10, OwnerSpell.spellCollisionLayers))
             {
                 //Debug.Log(normal);
                 normal = hit.normal;
             }*/


        }
        if (Vector3.Dot(rb.Velocity, normal) > 0)
        {
            normal = -normal;
        }
        //Debug.Log(normal);
        if (OwnerSpell.coreNode.trajectory.trajectoryType == SpellTrajectory.TrajectoryType.Lobbed)
        {
            if (TrajectoryTransform.Forward == Vector3.down)
            {
                SetTrajectoryForward(((OwnerSpell.Caster.AimController.AimPoint - OwnerSpell.Caster.CastingPoint.position).normalized + Vector3.up).normalized);
            }
            float upDot = Vector3.Dot(normal, Vector3.up);
            if (upDot < 0.5f)
            {
                Vector3 reflection = Vector3.Reflect(new Vector3(rb.Velocity.x, 0, rb.Velocity.z), normal);
                reflection.y = rb.Velocity.y;
                SetTrajectoryForward(RandomizeBounce(reflection));
                transform.position += normal * (currentSize / 2 + 0.01f);
            }

        }
        else
        {
            //SetTrajectoryForward(Vector3.Reflect(TrajectoryTransform.Forward, data.hitNormal));
            SetTrajectoryForward(RandomizeBounce(Vector3.Reflect(rb.Velocity, normal)));
            transform.position += normal * (currentSize / 2 + 0.01f);
        }

        /*if(OwnerSpell.primaryNode.trajectory.trajectoryType == SpellTrajectory.TrajectoryType.Lobbed)
        {
            previousDir = Vector3.zero;
        }*/
    }
    Vector3 RandomizeBounce(Vector3 direction)
    {
        Vector3 randomAxis = Vector3.Cross(direction.normalized, UnityEngine.Random.onUnitSphere).normalized;

        float randomAngle = UnityEngine.Random.Range(-bounceRandomness, bounceRandomness);

        return Quaternion.AngleAxis(randomAngle, randomAxis) * direction;
    }

    //[Server]
    void Die()
    {
        OnDeath.Invoke();
        if (isServer && OwnerSpell.Caster.network)
        {
            SpellColliderManager.Instance.ServerDeactivateSpellCollider(this);
        }
        else
        {
            SpellColliderManager.Instance.DeactivateSpellCollider(this);
        }
    }
    public void ResetCollider()
    {
        if (spellSFXSource != null)
        {
            spellSFXSource.Stop();
            spellSFXSource.clip = null;
            spellSFXSource.loop = false;
        }
        VFXIndex = -1;
        OwnerSpell = null;
        pierceCount = 0;
        bounceCount = 0;
        HitOnCooldown = false;
        CollisionOnCooldown = false;
        hitCounter = 0;
        LifeTime = 0;
        triggerInfos.Clear();
        previousColisions.Clear();
        inverseBounceMultiplier = 1;
        UseAcceleration = false;
        HitTimer.ResetTimer();
        CollisionTimer.ResetTimer();
        previousVelocity = Vector3.zero;
        OnCast.RemoveAllListeners();
        OnHit.RemoveAllListeners();
        OnDeath.RemoveAllListeners();
        primarySpell = false;
        SpawnTransform = null;
        SpawnPoint = Vector3.zero;
        expanding = true;
        currentSize = 0;
        velocityMagnitude = 0;
        velocityDir = Vector3.zero;
        TrajectoryTransform.Reset();
        MarkedToDie = false;
    }
}
/*public struct CollisionData
{
    public Collider collision;
    public SpellCollider Object;
    public Vector3 hitPoint;
    public Vector3 hitNormal;
    public float Distance;
    public CollisionData(RaycastHit col, SpellCollider obj)
    {
        collision = col.collider;
        Object = obj;
        hitPoint = col.point;
        hitNormal = col.normal;
        Distance = col.distance;
    }
}*/
