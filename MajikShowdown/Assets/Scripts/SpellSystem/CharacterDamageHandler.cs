using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterDamageHandler : NetworkBehaviour
{
    [SyncVar]public float BaseMaxHealth;
    [SyncVar]public float MaxHealth;
    [SyncVar]public float Health;
    public float minHealthMultiplier = 1, maxHealthMultiplier = 1.5f;
    [Range(-100, 100)] public float resistancePercentValue = 50;
    [Range(-100, 100)] public float weaknessPercentValue = -100;
    public List<Resistance> Resistances;
    public int enemyIndex;
    //public int lootDropPoolInd;
    //public int lootDropChance;
    public int moneyDrop;

    [Header("Damage Indicator")]
    [SerializeField] private bool canHaveDamageIndicator = false;
    [SerializeField] private DamageIndicator damageIndicatorPrefab;

    [Header("Network")]
    public bool network = true;
    public IGameCharacter gameCharacter;
    public bool canDie = true;
    [HideInInspector] public bool dying = false;

    void Awake()
    {
        Health = MaxHealth;
    }

    public void Initialize(IGameCharacter GC, float HealthMultiplier)
    {
        MaxHealth = BaseMaxHealth * HealthMultiplier;
        Health = MaxHealth;
        gameCharacter = GC;
    }

    public virtual void TakeDamage(Damage damage)
    {
        if (!isServer && network)
        {
            return;
        }

        float finalDamage = damage.Value;

        for (int i = 0; i < Resistances.Count; i++)
        {
            if (Resistances[i].Element == damage.Element)
            {
                finalDamage *= 1 - Resistances[i].PercentValue / 100;
                i = Resistances.Count;
            }
        }
        if (canHaveDamageIndicator && damageIndicatorPrefab != null)
        {
            DamageIndicator indicator = Instantiate(damageIndicatorPrefab);
            indicator.Initialize(finalDamage, damage.Element, transform);
        }

        float previousHealth = Health;
        Health = MathF.Max(Health - finalDamage, 0);

        if (Health < previousHealth && gameCharacter is Enemy enemy)
        {
            enemy.PlayTakeDamageSFX();
        }

        if (Health <= 0 && canDie)
        {
            Die();
        }
        else if(gameCharacter is Enemy)
        {
            if(!network && !((Enemy)gameCharacter).damaged)
            {
                ((Enemy)gameCharacter).dmgEffectProgress = 0;
            }
            ((Enemy)gameCharacter).damaged = true;
        }
    }

    public virtual void Heal(float amount)
    {
        if (!isServer && network)
        {
            return;
        }
        Health = Mathf.Min(Health + amount, MaxHealth);
    }

    public virtual void Die()
    {
        if(dying)
        {
            return;
        }
        dying = true;
        gameCharacter.Die();
        if(GameManager.Instance.hordeController != null && GameManager.Instance.hordeController.enemies.Contains((Enemy)gameCharacter))
        {
            foreach (Player player in GameManager.Instance.Players)
            {
                player.AddMoney(moneyDrop);
            }
            /*GameManager.Instance.hordeController.enemies.Remove((Enemy)gameCharacter);
            GameManager.Instance.hordeController.UpdateEnemyText(GameManager.Instance.hordeController.enemies.Count);
            if (!GameManager.Instance.hordeController.inHordeTime)
            {
                GameManager.Instance.hordeController.CheckEnemyCount();
            }*/
        }
        if (network)
        {
            //NetworkServer.Destroy(gameObject);
            if(UnityEngine.Random.Range(0, 100) < ((Enemy)gameCharacter).DropChance)
            {
                LootSpawner.Instance.SpawnLootBox(((Enemy)gameCharacter).currentCell.position+(Vector3.up*0.5f), ((Enemy)gameCharacter).AvailablePools[((Enemy)gameCharacter).PoolProbability.GetRandomEntry()]);
            }
            /*GameManager.Instance.hordeController.usedEnemiesByType[enemyIndex].Remove((Enemy)gameCharacter);
            GameManager.Instance.hordeController.UsedEnemies.Remove((Enemy)gameCharacter);
            ((Enemy)gameCharacter).UpdateIdWrapper(-1);
            GameManager.Instance.hordeController.UpdateEnemyActiveID();*/
            ((Enemy)gameCharacter).transparency = 0;
            GameManager.Instance.hordeController.DyingEnemies.Add((Enemy)gameCharacter);
            RPCDisable();
            //this.gameObject.SetActive(false);
        }
        else
        {
            /*GameManager.Instance.trainingController.usedEnemiesByType[enemyIndex].Remove((Enemy)gameCharacter);
            GameManager.Instance.trainingController.UsedEnemies.Remove((Enemy)gameCharacter);
            ((Enemy)gameCharacter).UpdateIdWrapper(-1);
            GameManager.Instance.trainingController.UpdateEnemyActiveID();*/
            ((Enemy)gameCharacter).transparency = 0;
            GameManager.Instance.trainingController.DyingEnemies.Add((Enemy)gameCharacter);
            //this.gameObject.SetActive(false);
            //Destroy(gameObject);
        }
        
    }


    [ClientRpc]
    public void RPCDisable()
    {
        if(!isServer)
        {
            if(gameCharacter != null)
            {
                ((Enemy)gameCharacter).soundController.PlayDeathSound();
                ((Enemy)gameCharacter).transparency = 0;
                GameManager.Instance.hordeController.DyingEnemies.Add((Enemy)gameCharacter);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
        //this.gameObject.SetActive(false);
    }
}

public enum Elements { None, Fire, Ice, Earth, Lightning, Radiance, Darkness, Decay }

public class Damage
{
    public Damage(float value, Elements element, IGameCharacter damageSource)
    {
        Value = value;
        Element = element;
        DamageSource = damageSource;
    }
    public Damage(float value, Elements element)
    {
        Value = value;
        Element = element;
        DamageSource = null;
    }
    public float Value;
    public Elements Element;
    public IGameCharacter DamageSource;
}
public class MagicDamage : Damage
{
    public MagicDamage(float value, Elements element, IGameCharacter damageSource, SpellCollider spell) : base(value, element, damageSource)
    {
        spellCollider = spell;
    }
    public SpellCollider spellCollider;

}
[Serializable]
public class Resistance
{
    public Elements Element;
    [Range(-100, 100)] public float PercentValue;

    public Resistance (Elements element, float percentValue)
    {
        Element = element;
        PercentValue = percentValue;
    }
}
public interface IGameCharacter
{
    public CharacterDamageHandler DamageHandler { get; }
    public void Knockback(Vector3 direction, float strenght);
    public void Die();
}

