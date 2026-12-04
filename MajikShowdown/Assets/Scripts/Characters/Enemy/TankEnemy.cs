using Mirror;
using UnityEngine;

public class TankEnemy : Enemy
{
    public ParticleSystem stompParticles;
    public Transform hitPoint;
    public float hitRadius = 5, tremorRadius = 15, hitKnockbackStrength = 100, tremorKnockbackStrength = 50, knockbackLift = 0.5f;
    public int tremorDamage = 5;
    public LayerMask affectedByHit;
    Collider[] inRadius;
    protected Damage tremorDmgCtrl;
    Vector3 hitDir;
    IGameCharacter aux;
    public override void Initialize(float HealthMultiplier)
    {
        base.Initialize(HealthMultiplier);
        tremorDmgCtrl = new Damage(tremorDamage, element);
    }
    protected override void AttackPlayer()
    {
        stompParticles.Play();
        if(DamageHandler.network)
        {
            RPCPlayParticles();
        }
        inRadius = Physics.OverlapSphere(hitPoint.position, tremorRadius, affectedByHit);
        foreach (Collider collider in inRadius)
        {
            if (collider.gameObject != this.gameObject)
            {
                hitDir = collider.transform.position - hitPoint.position;
                aux = collider.gameObject.GetComponent<IGameCharacter>();
                if (Vector3.SqrMagnitude(hitDir) < hitRadius * hitRadius)
                {
                    if(aux is Character)
                    {
                        aux.DamageHandler.TakeDamage(dmgCtrl);
                    }
                    hitDir.y = 0;
                    aux.Knockback(hitDir.normalized + Vector3.up * knockbackLift, hitKnockbackStrength);
                }
                else
                {
                    if(aux is Character)
                    {
                        aux.DamageHandler.TakeDamage(tremorDmgCtrl);
                    }
                    hitDir.y = 0;
                    aux.Knockback(hitDir.normalized + Vector3.up * knockbackLift * 0.5f, tremorKnockbackStrength);
                }
            }
        }
    }

    [ClientRpc]
    public void RPCPlayParticles()
    {
        if(!isServer)
        {
            stompParticles.Play();
        }
    }
}
