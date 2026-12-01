using System;
using UnityEngine;
using UnityEngine.Events;
using Mirror;
public class FloatingRigidbody : NetworkBehaviour
{
    [Header("Velocity Options")]
    [SerializeField] protected float maxVelocity;
    public bool affectedByMovingGround = false;
    [Header("Floating Options")]
    [SerializeField] protected float floatingHeight;
    [SerializeField] protected float gravityMultiplier;
    [SerializeField] protected float terrainBuffer;
    [SerializeField] protected float BaseFriction = 0.5f;
    [SerializeField] protected float SlopeAngle = 45;
    [SerializeField] protected float SlopeStrenght = 1;

    [NonSerialized] public Vector3 localVelocity, worldVelocity, parentVelocity, externalVelocity, lastHorizontalDirection, hDir, acceleration, SlopeVelocity;
    public Vector3 HolrizontalDirection { get { return hDir; } }
    [System.NonSerialized] public Rigidbody rb;
    protected float height;
    public enum HorizontalState { moving, idle, none };
    [NonSerialized] public HorizontalState movingState;
    public enum VerticalState { falling, grounded, none };
    [NonSerialized] public VerticalState vState;

    [Header("Movement Events")]
    [SerializeField] protected UnityEvent Fell;
    [SerializeField] protected UnityEvent HitGround;
    [SerializeField] protected UnityEvent StartedMoving;
    [SerializeField] protected UnityEvent StoppedMoving;

    [Header("Ground Raycast Options")]
    [SerializeField] protected QueryTriggerInteraction RayTriggerInteraction;
    [SerializeField] protected LayerMask RayMasks;
    [SerializeField] protected int raycastNumber;
    [SerializeField] protected float raycastRadius;
    public GameObject OnTopOf { get; protected set; }
    [System.NonSerialized] public bool movePaused, gravityPaused, sloping;
    protected virtual void Awake()
    {
        rb = gameObject.GetComponent<Rigidbody>();
        height = gameObject.GetComponent<Collider>().bounds.size.y;
        lastHorizontalDirection = transform.forward;
        externalVelocity = Vector3.zero;
        hits = new RaycastHit[raycastNumber + 1];
        hitConfirm = new bool[raycastNumber + 1];
    }
    protected virtual void FixedUpdate()
    {
        Float();
        UpdateVelocity();
    }
    RaycastHit[] hits;
    bool[] hitConfirm;
    IMovingGround movingGround;
    protected RaycastHit RaycastGround()
    {
        RaycastHit hitInfo;

        if (raycastNumber <= 1)
        {
            Physics.Raycast(rb.position, Vector3.down, out hitInfo, floatingHeight + terrainBuffer + height / 2, RayMasks, RayTriggerInteraction);
        }
        else
        {
            for (int i = 0; i < raycastNumber; i++)
            {
                Quaternion rot = Quaternion.Euler(0, (360 / raycastNumber) * i, 0);
                Vector3 raypoint = rb.position + Vector3.forward * raycastRadius;
                var v = raypoint - rb.position;
                v = rot * v;
                raypoint = rb.position + v;
                hitConfirm[i] = Physics.Raycast(raypoint, Vector3.down, out hits[i], floatingHeight + terrainBuffer + height / 2, RayMasks, RayTriggerInteraction);
                //Debug.DrawRay(raypoint, Vector3.down * (floatingHeight + terrainBuffer + height / 2), Color.red, Time.fixedDeltaTime);
            }
            hitConfirm[raycastNumber] = Physics.Raycast(rb.position, Vector3.down, out hits[raycastNumber], floatingHeight + terrainBuffer + height / 2, RayMasks, RayTriggerInteraction);
            int shorter = 0;
            for (int i = 1; i < hits.Length; i++)
            {
                if ((hits[i].collider != null && hits[i].distance < hits[shorter].distance) || hits[shorter].collider == null)
                {
                    shorter = i;
                }
            }
            hitInfo = hits[shorter];
        }
        if (affectedByMovingGround && OnTopOf != hitInfo.collider?.gameObject)
        {
            movingGround = OnTopOf?.GetComponent<IMovingGround>();
            if (vState == VerticalState.grounded)
            {
                movingGround?.FRig.Remove(this);
                OnTopOf = hitInfo.collider?.gameObject;
                movingGround = OnTopOf?.GetComponent<IMovingGround>();
                movingGround?.FRig.Add(this);
            }
            else
            {
                movingGround?.FRig.Remove(this);
                OnTopOf = null;
            }
        }

        return hitInfo;
    }
    RaycastHit groundHit;
    protected void Float()
    {
        groundHit = RaycastGround();
        if (Vector3.Angle(groundHit.normal, Vector3.up) > SlopeAngle && (!hitConfirm[raycastNumber] || Vector3.Angle(hits[raycastNumber].normal, Vector3.up) > SlopeAngle))
        {
            sloping = true;
        }
        else
        {
            sloping = false;
        }
        float groundDistance = groundHit.distance - (floatingHeight + (height / 2));

        if (groundHit.collider == null || Mathf.Sign(groundDistance) > 0)
        {
            if (!gravityPaused)
            {
                if (groundHit.collider != null || (groundDistance <= terrainBuffer && vState == VerticalState.grounded))
                {
                    localVelocity.y = Mathf.Clamp(groundDistance, 0, 1) * Physics.gravity.y * gravityMultiplier;
                }
                else
                {
                    localVelocity += Vector3.up * Physics.gravity.y * gravityMultiplier * Time.fixedDeltaTime;
                }
            }
            else
            {
                localVelocity.y = 0;
            }

        }
        else
        {
            localVelocity.y = Mathf.Clamp(groundDistance, -1, 0) * Physics.gravity.y * gravityMultiplier;
        }

        if (groundHit.collider != null)
        {
            if (vState == VerticalState.falling)
            {
                vState = VerticalState.grounded;
                HitGround.Invoke();
            }
            else
            {
                vState = VerticalState.grounded;
            }
        }
        else
        {
            if (vState == VerticalState.grounded)
            {
                vState = VerticalState.falling;
                Fell.Invoke();
            }
            else
            {
                vState = VerticalState.falling;
            }
        }

    }

    protected void SetVelocity(Vector3 vel)
    {
        if (movePaused) vel = new Vector3(0, vel.y, 0);

        localVelocity = vel;
    }
    /*protected void AccelerateToVelocity(Vector3 vel, float seconds)
    {
        SetAcceleration((vel - localVelocity) / seconds);
    }*/

    protected void AddVelocity(Vector3 vel)
    {
        SetVelocity(localVelocity + vel);
    }

    protected void SetAcceleration(Vector3 acc)
    {
        acceleration = acc;
    }

    protected void AddAcceleration(Vector3 acc)
    {
        acceleration += acc;
    }
    protected void AddExternalVelocity(Vector3 vel)
    {
        externalVelocity += vel;
    }
    protected void UpdateVelocity()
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

        if (affectedByMovingGround && movingGround != null)
        {
            parentVelocity = movingGround.GetVelocity();
        }
        else
        {
            parentVelocity = Vector3.zero;
        }
        worldVelocity = parentVelocity + Vector3.ClampMagnitude(localVelocity, maxVelocity);
        Vector3 atritionVector = externalVelocity.normalized * BaseFriction;
        if (externalVelocity.sqrMagnitude <= atritionVector.sqrMagnitude)
        {
            externalVelocity = Vector3.zero;
        }
        else
        {
            externalVelocity -= atritionVector;
        }
        if (sloping)
        {
            Vector3 acrossSlope = Vector3.Cross(Vector3.up, groundHit.normal);
            Vector3 slopeDir =Vector3.Cross(acrossSlope, groundHit.normal).normalized;
            float dot = Vector3.Dot(slopeDir, hDir);
            Vector3 counterForce = Vector3.zero;
            float velMag = localVelocity.magnitude;
            if(dot < 0)
            {
                counterForce = -slopeDir * dot * velMag*0.5f;
            }
            
            SlopeVelocity = (slopeDir * SlopeStrenght) + counterForce;
        }
        else
        {
            if(SlopeVelocity.sqrMagnitude < 0.01f)
            {
                SlopeVelocity = Vector3.zero;
            }
            else
            {
                SlopeVelocity -= Vector3.ClampMagnitude(SlopeVelocity, SlopeStrenght * Time.fixedDeltaTime*4);
            }
        }
        Vector3 velocityChange = worldVelocity - rb.linearVelocity + externalVelocity + SlopeVelocity;

        if (velocityChange.sqrMagnitude > 0.01f)
        {
            rb.AddForce(velocityChange, ForceMode.VelocityChange);
        }

    }
    /*public void InvokeIfHasListener(UnityEvent e)
    {
        if (e.GetPersistentEventCount() > 0)
        {
            e.Invoke();
        }
    }*/
    ContactPoint[] contactBuffer = new ContactPoint[10];
    protected virtual void OnCollisionStay(Collision collision)
    {
        if (externalVelocity.sqrMagnitude != 0)
        {
            int contactCount = collision.GetContacts(contactBuffer);
            for (int i = 0; i < contactCount; i++)
            {
                float dot = Vector3.Dot(contactBuffer[i].normal, externalVelocity.normalized);
                if (dot < 0)
                {
                    externalVelocity += externalVelocity * dot;
                }
            }
        }

    }
}
