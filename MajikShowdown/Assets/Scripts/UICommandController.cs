using Mirror;
using Mirror.BouncyCastle.Utilities.Encoders;
using System;
using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor.Experimental.GraphView;
#endif
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static NodeConection;

public class UICommandController : NetworkBehaviour
{
    public SpellCaster caster;
    public PlayerUI playerUI;
    public SpellInventoryUI spellInventoryUI;
    public int gridIndexRef = 0;
    public int cardIndexRef = 0;
    public List<HexGrid> grids = new List<HexGrid>();
    public List<SpellCardUI> cards = new List<SpellCardUI>();
    public List<DraggableNode> drags = new List<DraggableNode>();
    public List<SpellNodeInterface> interfaces = new List<SpellNodeInterface>();
    public List<SpellNode> runtimeNodes = new List<SpellNode>();
    public bool network = true;

    private void Awake()
    {
        if (network)
        {
            StartCoroutine(WaitOnlineSetup());
        }
        else
        {
            if(GameManager.Instance.uiController != null && caster.ownedNodes.Count == caster.runtimeNodes.Count)
            {
                GameManager.Instance.uiController.playerUI = playerUI;
                spellInventoryUI.CreateStartingSpells();
            }
            else
            {
                StartCoroutine(WaitOfflineSetup());
            }
        }
    }

    IEnumerator WaitOnlineSetup()
    {
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        if(isLocalPlayer)
        {
            GameManager.Instance.uiController.playerUI = playerUI;
            spellInventoryUI.CreateStartingSpells();
        }
    }

    IEnumerator WaitOfflineSetup()
    {
        yield return new WaitUntil(() => GameManager.Instance != null && GameManager.Instance.uiController != null && caster.ownedNodes.Count == caster.runtimeNodes.Count);
        GameManager.Instance.uiController.playerUI = playerUI;
        spellInventoryUI.CreateStartingSpells();
    }

    public void SetSpellNodeValues(SpellNode node, float cooldown, StatTypes baseStats, List<float> extraValues)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer)
        {
            StartCoroutine(WaitSetSpellNodeValues(node, cooldown, baseStats, extraValues));
        }
    }

    IEnumerator WaitSetSpellNodeValues(SpellNode node, float cooldown, StatTypes baseStats, List<float> extraValues)
    {
        yield return new WaitUntil(() => runtimeNodes.Exists(n => n.instanceIndex == node.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetSpellNodeValues(node.instanceIndex, cooldown, baseStats, extraValues);
    }

    [Command]
    public void CMDSetSpellNodeValues(int nodeInd, float cooldown, StatTypes baseStats, List<float> extraValues)
    {
        SpellNode node = runtimeNodes.Find(n => n.instanceIndex == nodeInd);
        node.SetStats(cooldown, baseStats, extraValues);
    }

    public void SetCoreSpellNodeValues(SpellNode node, float cooldown, StatTypes baseStats, List<float> extraValues, Elements element)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer)
        {
            StartCoroutine(WaitSetCoreSpellNodeValues(node, cooldown, baseStats, extraValues, element));
        }
    }

    IEnumerator WaitSetCoreSpellNodeValues(SpellNode node, float cooldown, StatTypes baseStats, List<float> extraValues, Elements element)
    {
        yield return new WaitUntil(() => runtimeNodes.Exists(n => n.instanceIndex == node.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetCoreSpellNodeValues(node.instanceIndex, cooldown, baseStats, extraValues, (int)element);
    }

    [Command]
    public void CMDSetCoreSpellNodeValues(int nodeInd, float cooldown, StatTypes baseStats, List<float> extraValues, int elementInd)
    {
        SpellCore node = runtimeNodes.Find(n => n.instanceIndex == nodeInd) as SpellCore;
        node.SetCoreStats(cooldown, baseStats, extraValues, elementInd);
    }

    public void SetTriggerSpellNodeValues(SpellNode node, float cooldown, StatTypes baseStats, List<float> extraValues, SpellTrigger.Triggers trigger)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer)
        {
            StartCoroutine(WaitSetTriggerSpellNodeValues(node, cooldown, baseStats, extraValues, trigger));
        }
    }

    IEnumerator WaitSetTriggerSpellNodeValues(SpellNode node, float cooldown, StatTypes baseStats, List<float> extraValues, SpellTrigger.Triggers trigger)
    {
        yield return new WaitUntil(() => runtimeNodes.Exists(n => n.instanceIndex == node.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetTriggerSpellNodeValues(node.instanceIndex, cooldown, baseStats, extraValues, (int)trigger);
    }

    [Command]
    public void CMDSetTriggerSpellNodeValues(int nodeInd, float cooldown, StatTypes baseStats, List<float> extraValues, int triggerInd)
    {
        SpellTrigger node = runtimeNodes.Find(n => n.instanceIndex == nodeInd) as SpellTrigger;
        node.SetTriggerStats(cooldown, baseStats, extraValues, triggerInd);
    }


    public void HexOnBeginDrag(DraggableNode drag)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitHexOnBeginDrag(drag));
        }
    }
    IEnumerator WaitHexOnBeginDrag(DraggableNode drag)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDOnBeginDrag(drag.acquisitionOrder);
    }
    [Command]
    public void CMDOnBeginDrag(int ind)
    {
        DraggableNode node = drags.Find(d => d.acquisitionOrder == ind);
        if (node.isClone) return;

        node.nodeTween?.Stop();
        node.pendingDropZone = null;
        //node.RegisterDrop(null);
        node.canvas = node.GetComponentInParent<Canvas>(true);
        node.savedPosition = node.rectTransform.anchoredPosition;
        node.savedWorldPosition = node.rectTransform.position;
        node.savedParent = node.transform.parent;

        SpellNodeInterface nodeInterface = node.GetComponent<SpellNodeInterface>();
        //nodeInterface?.SelectOnly();

        NodeInventory inventory = node.OriginZone as NodeInventory;

        if (inventory != null && nodeInterface != null)
        {
            node.savedListIndex = inventory.GetNodeIndex(nodeInterface);
        }

        if (inventory != null && !node.isClone)
        {
            inventory.Freeze();
        }
        else
        {
            node.OriginZone?.Release(node);
        }

        node.transform.SetParent(node.canvas.transform, true);
        node.transform.SetAsLastSibling();

        node.canvasGroup.alpha = 0.6f;
        node.canvasGroup.blocksRaycasts = false;
    }
    public void HexOnEndDrag(DraggableNode drag)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitHexOnEndDrag(drag));
        }
    }
    IEnumerator WaitHexOnEndDrag(DraggableNode drag)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        yield return new WaitUntil(() => drag.canProcessDrop);
        CMDOnEndDrag(drag.acquisitionOrder);
    }

    [Command]
    public void CMDOnEndDrag(int ind)
    {
        DraggableNode node = drags.Find(d => d.acquisitionOrder == ind);
        if (node.isClone) return;

        bool startedFromGrid = node.OriginZone is HexGridNode;
        //Vector3 releasedWorldPosition = node.rectTransform.position;

        node.canvasGroup.alpha = 1f;
        node.canvasGroup.blocksRaycasts = true;

        NodeInventory inventory = node.OriginZone as NodeInventory;
        bool droppedOnSameInventory = node.pendingDropZone != null && ReferenceEquals(node.pendingDropZone, inventory);
        bool shouldReturnToInventory = inventory != null && !node.isClone && (node.pendingDropZone == null || droppedOnSameInventory);

        if (shouldReturnToInventory)
        {
            node.ReturnToInventory(inventory, false);
            return;
        }
        if (startedFromGrid && node.pendingDropZone is NodeInventory targetInventory && node.inventoryClone != null)
        {
            node.ReturnFromGridToInventory(targetInventory, false);
            return;
        }

        node.ResolveDrop(inventory);
        inventory?.Unfreeze();
        RPCSetDragOriginZone(node.GetComponentInParent<NetworkIdentity>(true).connectionToClient, ind);
        //bool endedInGrid = node.OriginZone is HexGridNode;

        /*if (startedFromGrid || endedInGrid)
        {
            node.nodeTween?.SlideFrom(releasedWorldPosition);
        }*/
    }

    [TargetRpc]
    public void RPCSetDragOriginZone(NetworkConnectionToClient target, int dragInd)
    {
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.canProcessOrigin = true;
    }
    public void SetDragOriginZoneAsHex(DraggableNode drag, HexGridNode hex)
    {
        if(!network) return;
        if(isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitSetDragOriginZoneAsHex(drag, hex.grid, hex.index));
        }
    }

    IEnumerator WaitSetDragOriginZoneAsHex(DraggableNode drag, HexGrid grid, int hexInd)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == grid.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        yield return new WaitUntil(() => drag.canProcessOrigin);
        CMDSetDragOriginZoneAsHex(drag.acquisitionOrder, grid.instanceIndex, hexInd);
    }

    [Command]
    public void CMDSetDragOriginZoneAsHex(int dragInd, int gridInd, int hexInd)
    {
        HexGrid grid = grids.Find(g => g.instanceIndex == gridInd);
        HexGridNode hex = grid.hexGridNodes.Find(h => h.index == hexInd);
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.OriginZone = hex;
    }

    public void SetDragOriginZoneAsInventory(DraggableNode drag, NodeInventory inv)
    {
        if(!network) return;
        if(isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitSetDragOriginZoneAsInventory(drag, inv.caster.player, inv.caster.inventories.IndexOf(inv)));
        }
    }

    IEnumerator WaitSetDragOriginZoneAsInventory(DraggableNode drag, Player player, int invInd)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        yield return new WaitUntil(() => drag.canProcessOrigin);
        CMDSetDragOriginZoneAsInventory(drag.acquisitionOrder, GameManager.Instance.Players.IndexOf(player), invInd);
    }

    [Command]
    public void CMDSetDragOriginZoneAsInventory(int dragInd, int playerInd, int invInd)
    {
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.OriginZone = GameManager.Instance.Players[playerInd].caster.inventories[invInd];
    }



    public void SetDragPendingDropZoneAsHex(DraggableNode drag, HexGridNode hex)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitSetDragPendingDropZoneAsHex(drag, hex.grid, hex.index));
        }
    }

    IEnumerator WaitSetDragPendingDropZoneAsHex(DraggableNode drag, HexGrid grid, int hexInd)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == grid.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetDragPendingDropZoneAsHex(drag.acquisitionOrder, grid.instanceIndex, hexInd);
    }

    [Command]
    public void CMDSetDragPendingDropZoneAsHex(int dragInd, int gridInd, int hexInd)
    {
        HexGrid grid = grids.Find(g => g.instanceIndex == gridInd);
        HexGridNode hex = grid.hexGridNodes.Find(h => h.index == hexInd);
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.pendingDropZone = hex;
        RPCSetDragPendingDropZone(drag.GetComponentInParent<NetworkIdentity>(true).connectionToClient, dragInd);
    }

    public void SetDragPendingDropZoneAsInventory(DraggableNode drag, NodeInventory inv)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitSetDragPendingDropZoneAsInventory(drag, inv.caster.player, inv.caster.inventories.IndexOf(inv)));
        }
    }

    IEnumerator WaitSetDragPendingDropZoneAsInventory(DraggableNode drag, Player player, int invInd)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetDragPendingDropZoneAsInventory(drag.acquisitionOrder, GameManager.Instance.Players.IndexOf(player), invInd);
    }

    [Command]
    public void CMDSetDragPendingDropZoneAsInventory(int dragInd, int playerInd, int invInd)
    {
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.pendingDropZone = GameManager.Instance.Players[playerInd].caster.inventories[invInd];
        RPCSetDragPendingDropZone(drag.GetComponentInParent<NetworkIdentity>(true).connectionToClient, dragInd);
    }

    [TargetRpc]
    public void RPCSetDragPendingDropZone(NetworkConnectionToClient target, int dragInd)
    {
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.canProcessDrop = true;
    }

    public void SetDragPendingDropZoneAsNull(DraggableNode drag)
    {
        if (!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitSetDragPendingDropZoneAsNull(drag));
        }
    }

    IEnumerator WaitSetDragPendingDropZoneAsNull(DraggableNode drag)
    {
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == drag.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetDragPendingDropZoneAsNull(drag.acquisitionOrder);
    }

    [Command]
    public void CMDSetDragPendingDropZoneAsNull(int dragInd)
    {
        DraggableNode drag = drags.Find(d => d.acquisitionOrder == dragInd);
        drag.pendingDropZone = null;
    }

    public void ConfigurateSpell(HexGrid grid)
    {
        if(!network) return;
        if(isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if(NetworkClient.ready)
            {
                CMDConfigurateSpell(grids.IndexOf(grid));
            }
            else
            {
                StartCoroutine(WaitConfigurateSpell(grid));
            }*/
            StartCoroutine(WaitConfigurateSpell(grid));
        }
    }
    IEnumerator WaitConfigurateSpell(HexGrid grid)
    {
        //yield return new WaitUntil(() => grids.Contains(grid));
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == grid.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDConfigurateSpell(grid.instanceIndex);
        //CMDConfigurateSpell(grids.IndexOf(grid));
    }

    [Command]
    public void CMDConfigurateSpell(int ind)
    { 
        HexGrid grid = grids.Find(g => g.instanceIndex == ind);
        grid.spell.spellNodes.Clear();
        foreach (var node in grid.spellNodes)
        {
            if (node != null)
            {
                node.Node.hierarchy = node.hexGridNode.Layer;
                grid.spell.spellNodes.Add(node.Node);
            }

        }
        if (grid.hexGridNodes[0].spellNode != null && grid.hexGridNodes[0].spellNode.Node is SpellCore t)
        {
            grid.spell.validSpell = true;
            grid.spell.coreNode = t;
        }
        else
        {
            grid.spell.validSpell = false;
            grid.spell.coreNode = null;
        }
        grid.spell.UpdateSpell();
    }


    public void ReturnAllNodesToInventory(HexGrid grid)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if(NetworkClient.ready)
            {
                CMDReturnAllNodesToInventory(grids.IndexOf(grid));
            }
            else
            {
                StartCoroutine(WaitReturnAllNodesToInventory(grid));
            }*/
            StartCoroutine(WaitReturnAllNodesToInventory(grid));
        }
    }

    IEnumerator WaitReturnAllNodesToInventory(HexGrid grid)
    {
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == grid.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDReturnAllNodesToInventory(grid.instanceIndex);
    }

    [Command]
    public void CMDReturnAllNodesToInventory(int ind)
    {
        HexGrid grid = grids.Find(g => g.instanceIndex == ind);
        if (grid.caster == null || grid.caster.inventory == null) return;

        foreach (var node in grid.spellNodes)
        {
            if (node != null)
            {
                if (node.hexGridNode != null)
                {
                    node.hexGridNode.spellNode = null;
                    //node.hexGridNode.SetNodeButtonState(true);
                }
                node.hexGridNode = null;
                node.Node.ResetNode();
                grid.caster.inventory.AddNodeToInventory(node);
            }
        }
        for (int i = 0; i < grid.spellNodes.Count; i++)
        {
            grid.spellNodes[i] = null;
        }
        grid.ConfigurateSpell();
    }

    public void AddNodeToGrid(HexGridNode hex, SpellNodeInterface node, HexGrid grid)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDAddNodeToGrid(grid.hexGridNodes.IndexOf(hex), interfaces.IndexOf(node), grids.IndexOf(grid));
            }
            else
            {
                StartCoroutine(WaitAddNodeToGrid(hex, node, grid));
            }*/
            StartCoroutine(WaitAddNodeToGrid(hex, node, grid));
        }
    }
    IEnumerator WaitAddNodeToGrid(HexGridNode hex, SpellNodeInterface node, HexGrid grid)
    {
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == grid.instanceIndex) && hex.grid.hexGridNodes.Exists(h => h.index == hex.index));
        yield return new WaitUntil(() => interfaces.Exists(i => i.acquisitionOrder == node.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDAddNodeToGrid(hex.index, node.acquisitionOrder, grid.instanceIndex);
        //CMDAddNodeToGrid(grid.hexGridNodes.IndexOf(hex), node.acquisitionOrder, grids.IndexOf(grid));
    }

    [Command]
    public void CMDAddNodeToGrid(int hexInd, int nodeInd, int gridInd)
    {
        //HexGridNode hex = grids[gridInd].hexGridNodes[hexInd];
        HexGrid grid = grids.Find(g => g.instanceIndex == gridInd);
        HexGridNode hex = grids.Find(g => g.instanceIndex == gridInd).hexGridNodes.Find(h => h.index == hexInd);
        SpellNodeInterface node = interfaces.Find(i => i.acquisitionOrder == nodeInd);
        if (node == null) return;
        if (grid.VerifyNode(node)) return;
        if (grid.caster == null || grid.caster.inventory == null)
        {
            return;
        }
        grid.caster.inventory.RemoveNodeFromInventory(node);
        if (node.hexGridNode != null)
        {
            node.hexGridNode.VerifyNearbyBreakConections(node);
            node.hexGridNode.spellNode = null;
            //node.hexGridNode.SetNodeButtonState(true);
        }
        hex.spellNode = node;
        node.hexGridNode = hex;
        grid.spellNodes[hex.index] = node;
        //hex.SetNodeButtonState(false);
        RectTransform rect = node.GetComponent<RectTransform>();
        node.transform.SetParent(grid.nodeContainer, false);
        rect.position = hex.rect.position;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        grid.ConfigurateSpell();
    }

    /*public void InitializeSNI(SpellNodeInterface sni)
    {
        if (isLocalPlayer && !isServer)
        {
            CMDInitializeSNI(interfaces.IndexOf(sni));
        }
    }

    [Command]
    public void CMDInitializeSNI(int index)
    {
        SpellNodeInterface sni = interfaces[index];
        sni.rect = GetComponent<RectTransform>();

        sni.borderImg = transform.GetChild(0).GetComponent<Image>();

        sni.usedNodeImg = transform.GetChild(1).gameObject;
        /*sni.Node = Instantiate(sni.PrefabNode);
        sni.Node.Interface = sni;
        sni.Node.Initialize();
        sni.InitializeConections();
        sni.GetComponent<Image>().color *= sni.PrefabNode.color;
        sni.GetComponent<Image>().alphaHitTestMinimumThreshold = 0.1f;
        sni.rect = sni.GetComponent<RectTransform>();
        sni.borderImg = sni.transform.GetChild(0).GetComponent<Image>();
    }*/


    public void UpdateSNIConnected(SpellNodeInterface sni)
    {
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            if(!network) return;
            /*if (NetworkClient.ready)
            {
                CMDUpdateSNIConnected(interfaces.IndexOf(sni));
            }
            else
            {
                StartCoroutine(WaitUpdateSNIConnected(sni));
            }*/
            StartCoroutine(WaitUpdateSNIConnected(sni));
        }
    }
    IEnumerator WaitUpdateSNIConnected(SpellNodeInterface sni)
    {
        //yield return new WaitUntil(() => interfaces.Contains(sni));
        yield return new WaitUntil(() => interfaces.Exists(i => i.acquisitionOrder == sni.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDUpdateSNIConnected(sni.acquisitionOrder);
    }

    [Command]
    public void CMDUpdateSNIConnected(int index)
    {
        SpellNodeInterface sni = interfaces.Find(i => i.acquisitionOrder == index);
        for (int i = 0; i < sni.conections.Length; i++)
        {
            if (sni.conections[i] != null)
            {
                sni.Node.ConectedNodes[i] = sni.conections[i].conectedNode;
            }
            else
            {
                sni.Node.ConectedNodes[i] = null;
            }
        }
        if (sni.hexGridNode != null)
        {
            sni.hexGridNode.grid.ConfigurateSpell();
        }
    }
    /*public void BreakSNIConnection(SpellNodeInterface sni, int Index)
    {
        if (isLocalPlayer && !isServer)
        {
            if(!network) return;
            StartCoroutine(WaitBreakSNIConnection(sni, Index));
        }
    }
    IEnumerator WaitBreakSNIConnection(SpellNodeInterface sni, int Index)
    {
        //yield return new WaitUntil(() => interfaces.Contains(sni));
        yield return new WaitUntil(() => interfaces.Exists(i => i.acquisitionOrder == sni.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready);
        CMDBreakSNIConnection(sni.acquisitionOrder, Index);
        //CMDBreakSNIConnection(interfaces.IndexOf(sni), Index);
    }

    [Command]
    public void CMDBreakSNIConnection(int nodeInd, int Index)
    {
        SpellNodeInterface sni = interfaces.Find(i => i.acquisitionOrder == nodeInd);
        if (Index >= sni.conections.Length)
        {
            return;
        }
        //ConectedNodes[Index] = null;
        SpellNode aux = sni.conections[Index].conectedNode;
        //Debug.Log(aux);
        //Debug.Log(aux.Interface);
        if (aux != null)
        {
            sni.conections[Index].RemoveConection();
            aux.Interface.UpdateConected();
            sni.UpdateConected();
            var spell = sni.Node.OwnerSpell;
            if (spell != null)
            {
                spell.UpdateSpell();
            }
        }
    }*/

    public void BreakSNIConnection(SpellNodeInterface sni, int Index, bool RemoveNeighbor)
    {
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            if (!network) return;
            StartCoroutine(WaitBreakSNIConnection(sni, Index, RemoveNeighbor));
        }
    }
    IEnumerator WaitBreakSNIConnection(SpellNodeInterface sni, int Index, bool RemoveNeighbor)
    {
        //yield return new WaitUntil(() => interfaces.Contains(sni));
        yield return new WaitUntil(() => interfaces.Exists(i => i.acquisitionOrder == sni.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDBreakSNIConnection(sni.acquisitionOrder, Index, RemoveNeighbor);
        //CMDBreakSNIConnection(interfaces.IndexOf(sni), Index);
    }

    [Command]
    public void CMDBreakSNIConnection(int nodeInd, int index, bool RemoveNeighbor)
    {
        SpellNodeInterface sni = interfaces.Find(i => i.acquisitionOrder == nodeInd);
        if (index < 0 || index >= sni.conections.Length)
            return;

        NodeConection connection = sni.conections[index];

        if (connection != null && (connection.conectedNode != null || connection.neighborNode != null))
        {
            /*if (connection.conectionType != NodeConection.Conections.None)
                CriticalConections--;
                connection.conectedNode.Interface.CriticalConections--;*/
            connection.RemoveConection(RemoveNeighbor);

            sni.UpdateConected();

            var spell = sni.Node.OwnerSpell;

            if (spell != null)
            {
                spell.UpdateSpell();
            }
        }
    }

    /*public void UpdateSNIConnectionPorts(SpellNodeInterface sni)
    {
        if (isLocalPlayer && !isServer)
        {
            CMDUpdateSNIConnectionPorts(interfaces.IndexOf(sni));
        }
    }
    [Command]
    public void CMDUpdateSNIConnectionPorts(int index)
    {
        SpellNodeInterface sni = interfaces[index];
        for (int i = 0; i < sni.conections.Length; i++)
        {
            if (sni.conections[i] != null)
            {
                sni.conections[i].conectionType = sni.Node.ConectionPorts[i];
            }
        }
    }*/

    public void SetUsedSNI(SpellNodeInterface sni, bool used)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDSetUsedSNI(interfaces.IndexOf(sni), used);
            }
            else
            {
                StartCoroutine(WaitSetUsedSNI(sni, used));
            }*/
            StartCoroutine(WaitSetUsedSNI(sni, used));
        }
    }
    IEnumerator WaitSetUsedSNI(SpellNodeInterface sni, bool used)
    {
        //yield return new WaitUntil(() => interfaces.Contains(sni));
        yield return new WaitUntil(() => interfaces.Exists(i => i.acquisitionOrder == sni.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSetUsedSNI(sni.acquisitionOrder, used);
        //CMDSetUsedSNI(interfaces.IndexOf(sni), used);
    }

    [Command]
    public void CMDSetUsedSNI(int index, bool used)
    {
        SpellNodeInterface sni = interfaces.Find(i => i.acquisitionOrder == index);
        sni.Node.IsInUse = used;

        sni.usedNodeImg.SetActive(used);
    }

    public void DeleteSCUI(SpellCardUI scui)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDDeleteSCUI(cards.IndexOf(scui));
            }
            else
            {
                StartCoroutine(WaitDeleteSCUI(scui));
            }*/
            StartCoroutine(WaitDeleteSCUI(scui));
        }
    }
    IEnumerator WaitDeleteSCUI(SpellCardUI scui)
    {
        //yield return new WaitUntil(() => cards.Contains(scui));
        yield return new WaitUntil(() => cards.Exists(c => c.instanceIndex == scui.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDDeleteSCUI(scui.instanceIndex);
        //CMDDeleteSCUI(cards.IndexOf(scui));
    }

    [Command]
    public void CMDDeleteSCUI(int index)
    {
        //SpellCardUI scui = cards[index];
        SpellCardUI scui = cards.Find(c => c.instanceIndex == index);
        if (scui.boundSpell == null) return;
        for (int i = 0; i < scui.boundSpell.Caster.equippedSpells.Length; i++)
        {
            if (scui.boundSpell.Caster.equippedSpells[i] == scui.boundSpell)
            {
                scui.boundSpell.Caster.equippedSpells[i] = null;
                GameManager.Instance.uiController.playerUI.equipSlotTexts[i].text = "Slot " + (i + 1);
            }
        }
        if (scui.boundSpell.grid != null)
        {
            scui.boundSpell.grid.ReturnAllNodesToInventory();
            Destroy(scui.boundSpell.grid.gameObject);
        }
        scui.boundSpell.Caster.spells.Remove(scui.boundSpell);
        scui.boundSpell.OnSpellUpdated -= scui.RefreshUI;
        Destroy(scui.gameObject);
        scui.boundSpell = null;
    }

    public void SelectSCUI(SpellCardUI scui)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDSelectSCUI(cards.IndexOf(scui));
            }
            else
            {
                StartCoroutine(WaitSelectSCUI(scui));
            }*/
            StartCoroutine(WaitSelectSCUI(scui));
        }
    }
    IEnumerator WaitSelectSCUI(SpellCardUI scui)
    {
        //yield return new WaitUntil(() => cards.Contains(scui));
        yield return new WaitUntil(() => cards.Exists(c => c.instanceIndex == scui.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDSelectSCUI(scui.instanceIndex);
        //CMDSelectSCUI(cards.IndexOf(scui));
    }

    [Command]
    public void CMDSelectSCUI(int index)
    {
        //SpellCardUI scui = cards[index];
        SpellCardUI scui = cards.Find(c => c.instanceIndex == index);
        if (scui.spellInventory != null)
        {
            scui.spellInventory.DeselectAllCards();
        }
        scui.isSelected = true;
        scui.unequipButton.gameObject.SetActive(scui.IsEquipped());
        scui.deleteButton.gameObject.SetActive(true);
        scui.cardColor.color = Color.cyan;
        GameManager.Instance.uiController.playerUI.StartEquipSpell(scui.boundSpell);
    }
    public void DeselectSCUI(SpellCardUI scui)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            StartCoroutine(WaitDeselectSCUI(scui));
        }
    }
    IEnumerator WaitDeselectSCUI(SpellCardUI scui)
    {
        //yield return new WaitUntil(() => cards.Contains(scui));
        yield return new WaitUntil(() => cards.Exists(c => c.instanceIndex == scui.instanceIndex));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDDeselectSCUI(scui.instanceIndex);
        //CMDSelectSCUI(cards.IndexOf(scui));
    }

    [Command]
    public void CMDDeselectSCUI(int index)
    {
        //SpellCardUI scui = cards[index];
        SpellCardUI scui = cards.Find(c => c.instanceIndex == index);
        scui.isSelected = false;
        scui.unequipButton.gameObject.SetActive(false);
        scui.deleteButton.gameObject.SetActive(false);
        scui.cardColor.color = Color.white;
        if (GameManager.Instance.uiController.playerUI.spellToEquip == scui.boundSpell)
        {
            GameManager.Instance.uiController.playerUI.spellToEquip = null;
        }
    }

    public void InitializeHex(HexGridNode hex)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDInitializeHex(hex.grid.hexGridNodes.IndexOf(hex), grids.IndexOf(hex.grid));
            }
            else
            {
                StartCoroutine(WaitInitializeHex(hex));
            }*/
            StartCoroutine(WaitInitializeHex(hex));
        }
    }
    IEnumerator WaitInitializeHex(HexGridNode hex)
    {
        //yield return new WaitUntil(() => grids.Contains(hex.grid));
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == hex.grid.instanceIndex) && hex.grid.hexGridNodes.Exists(h => h.index == hex.index));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDInitializeHex(hex.index, hex.grid.instanceIndex);
        //CMDInitializeHex(hex.grid.hexGridNodes.IndexOf(hex), grids.IndexOf(hex.grid));
    }

    [Command]
    public void CMDInitializeHex(int hexInd, int gridInd)
    {
        HexGridNode hex = grids.Find(g => g.instanceIndex == gridInd).hexGridNodes.Find(h => h.index == hexInd);
        //HexGridNode hex = grids[gridInd].hexGridNodes[hexInd];
        hex.rect = hex.GetComponent<RectTransform>();
        hex.button = hex.GetComponent<Button>();
        hex.GetComponent<Image>().alphaHitTestMinimumThreshold = 0.1f;
    }

    public void HexReceive(DraggableNode node, HexGridNode hex)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDHexReceive(drags.IndexOf(node), hex.grid.hexGridNodes.IndexOf(hex), grids.IndexOf(hex.grid));
            }
            else
            {
                StartCoroutine(WaitHexReceive(node, hex));
            }*/
            StartCoroutine(WaitHexReceive(node, hex));
        }
    }
    IEnumerator WaitHexReceive(DraggableNode node, HexGridNode hex)
    {
        //yield return new WaitUntil(() => drags.Contains(node));
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == hex.grid.instanceIndex) && hex.grid.hexGridNodes.Exists(h => h.index == hex.index));
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == node.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        CMDHexReceive(node.acquisitionOrder, hex.index, hex.grid.instanceIndex);
        //CMDHexReceive(drags.IndexOf(node), hex.grid.hexGridNodes.IndexOf(hex), grids.IndexOf(hex.grid));
    }

    [Command]
    public void CMDHexReceive(int nodeInd, int hexInd, int gridInd)
    {
        //DraggableNode node = drags[nodeInd];
        DraggableNode node = drags.Find(d => d.acquisitionOrder == nodeInd);
        HexGridNode hex = grids.Find(g => g.instanceIndex == gridInd).hexGridNodes.Find(h => h.index == hexInd);
        //HexGridNode hex = grids[gridInd].hexGridNodes[hexInd];
        var spell = node.GetComponent<SpellNodeInterface>();
        if (spell == null) return;

        node.transform.SetParent(hex.transform, false);
        node.transform.localPosition = Vector3.zero;
        //node.SetOriginZone(hex);
        hex.ConnectNode(spell);
    }

    public void HexRelease(HexGridNode hex, DraggableNode node)
    {
        if(!network) return;
        if (isLocalPlayer && !isServer && caster.startingSpellsReady)
        {
            /*if (NetworkClient.ready)
            {
                CMDHexRelease(hex.grid.hexGridNodes.IndexOf(hex), grids.IndexOf(hex.grid), drags.IndexOf(node));
            }
            else
            {
                StartCoroutine(WaitHexRelease(hex,node));
            }*/
            StartCoroutine(WaitHexRelease(hex,node));
        }
    }
    IEnumerator WaitHexRelease(HexGridNode hex, DraggableNode node)
    {
        //yield return new WaitUntil(() => drags.Contains(node));
        yield return new WaitUntil(() => grids.Exists(g => g.instanceIndex == hex.grid.instanceIndex) && hex.grid.hexGridNodes.Exists(h => h.index == hex.index));
        yield return new WaitUntil(() => drags.Exists(d => d.acquisitionOrder == node.acquisitionOrder));
        yield return new WaitUntil(() => NetworkClient.ready && NetworkClient.active);
        //CMDHexRelease(hex.grid.hexGridNodes.IndexOf(hex), grids.IndexOf(hex.grid), drags.IndexOf(node));
        CMDHexRelease(hex.index, hex.grid.instanceIndex, node.acquisitionOrder);
    }

    [Command]
    public void CMDHexRelease(int hexInd, int gridInd, int nodeInd)
    {
        //HexGridNode hex = grids[gridInd].hexGridNodes[hexInd];
        HexGridNode hex = grids.Find(g => g.instanceIndex == gridInd).hexGridNodes.Find(h => h.index == hexInd);
        DraggableNode node = drags.Find(d => d.acquisitionOrder == nodeInd);

        if (hex.spellNode == null) return;
        hex.VerifyNearbyBreakConections(hex.spellNode);
        hex.grid.spellNodes[hex.index] = null;
        hex.spellNode.hexGridNode = null;
        hex.spellNode = null;
        hex.grid.ConfigurateSpell();
        if (node.isClone && node.inventorySource != null)
        {
            var inventory = node.inventorySource.OriginZone as NodeInventory;
            var sourceInterface = node.inventorySource.GetComponent<SpellNodeInterface>();
            var cloneInterface = node.GetComponent<SpellNodeInterface>();

            if (inventory != null && cloneInterface != null)
            {
                int cloneIndex = inventory.GetNodeIndex(cloneInterface);
                inventory.RemoveNodeFromInventory(cloneInterface);
                Destroy(node.gameObject);

                if (sourceInterface != null)
                {
                    sourceInterface.Node.IsInUse = false;
                    sourceInterface.usedNodeImg.SetActive(false);
                    inventory.Receive(node.inventorySource);
                    inventory.InsertNodeAt(sourceInterface, cloneIndex);
                }
            }
        }
    }
}
