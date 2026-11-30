using Mirror;
using System;
using Unity.Cinemachine;
using UnityEngine;

public class PlayerDamageHandler : CharacterDamageHandler
{
    public Player myPlayer;
    public override void TakeDamage(Damage damage)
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
        float previousHealth = Health;
        Health = MathF.Max(Health - finalDamage, 0);

        if (Health < previousHealth && myPlayer != null)
        {
            myPlayer.PlayTakeDamageSFX();
        }
        if (Health <= 0 && canDie && !myPlayer.dead)
        {
            Die();
        }
        if(network)
        {
            UpdateUI(Health);
            foreach (AllyCardUI card in myPlayer.myCards)
            {
                card.UpdateAllyHealth(card.id.connectionToClient, Health);
            }
        }
        else
        {
            GameManager.Instance.uiController.playerUI.UpdateHealthUI(Health);
        }
    }

    [TargetRpc]
    public void UpdateUI(float hp)
    {
        GameManager.Instance.uiController.playerUI.UpdateHealthUI(hp);
    }

    public override void Heal(float amount)
    {
        if (!isServer && network)
        {
            return;
        }
        Health = Mathf.Min(Health + amount, MaxHealth);
        if(network)
        {
            UpdateUI(Health);
            foreach(AllyCardUI card in myPlayer.myCards)
            {
                card.UpdateAllyHealth(card.id.connectionToClient, Health);
            }
        }
        else
        {
            GameManager.Instance.uiController.playerUI.UpdateHealthUI(Health);
        }
    }
    public override void Die()
    {
        gameCharacter.Die();
        myPlayer.DownAnim();
        //Atualizar depois com sistema de reviver
        myPlayer.dead = true;
        FlowFieldManager.instance.UpdateFlowField();
        if(network)
        {
            PanelDeadSwitch();
        }
        else
        {
            GameManager.Instance.uiController.playerUI.spellPanel.SetActive(false);
            GameManager.Instance.uiController.playerUI.deathPanel.SetActive(true);
        }
        GameManager.Instance.hordeController.CheckDeadPlayers();
        //Disappear();
        //Debug.Log("morri");
    }

    [TargetRpc]
    public void PanelDeadSwitch()
    {
        GameManager.Instance.uiController.playerUI.spellPanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.deathPanel.SetActive(true);
    }

    /*[ClientRpc]
    public void Disappear()
    {
        this.gameObject.SetActive(false);
    }*/


    public void Respawn()
    {
        if(!isServer && network)
        {
            return;
        }
        Health = MaxHealth / 2;
        myPlayer.dead = false;
        FlowFieldManager.instance.UpdateFlowField();
        myPlayer.RevivedAnim();
        if(network)
        {
            PanelRespawnSwitch();
            UpdateUI(Health);
            foreach (AllyCardUI card in myPlayer.myCards)
            {
                card.UpdateAllyHealth(card.id.connectionToClient, Health);
            }
        }
        else
        {
            GameManager.Instance.uiController.playerUI.deathPanel.SetActive(false);
            GameManager.Instance.uiController.playerUI.UpdateHealthUI(Health);
        }
        //Reappear();
    }

    [TargetRpc]
    public void PanelRespawnSwitch()
    {
        GameManager.Instance.uiController.playerUI.deathPanel.SetActive(false);
    }

    /*[ClientRpc]
    public void Reappear()
    {
        this.gameObject.SetActive(true);
    }*/
}
