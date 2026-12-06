using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using UnityEngine;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.Rendering.Universal;
using System.Linq;

public class HordeController : NetworkBehaviour
{
    public List<EnemySelection> baseEnemyChances;
    [NonSerialized]public float3[] Directions = new float3[8];
    NativeArray<float3> JobDirectionData;
    List<EnemySelection> selections = new List<EnemySelection>();
    public List<HordeSettings> hordes;
    public int hordeIndex;
    //public AnimationCurve spawnerFrequencyCurve;
    //public AnimationCurve enemyHPMultiplierCurve;
    public float minSpawnRadius, maxSpawnRadius, radiusStepIncrease = 2, radiusLimit = 100, maxEnemySpawnRadius = 3, /*hordeDuration = 300, */pauseDuration = 300, /*maxSpawnTime = 30, minSpawnTime = 10, */heightCheckPoint = 5, checkHeight = 15, spawnerHeight = 2, casterEnemySpawnHeight = 5;
    float hordeStartTime, hordeEndTime, spawnTime, timer, pauseStartTime, pauseEndTime;
    public GameObject spawner;
    GameObject aux;
    Vector3 spawnPos;
    [HideInInspector][SyncVar] public bool inHorde = false;
    [HideInInspector][SyncVar] public bool inHordeTime = false;
    [HideInInspector][SyncVar] public bool inPause = false;
    public TextMeshProUGUI timerTxt;
    [HideInInspector] public List<Enemy> enemies = new List<Enemy>();
    [HideInInspector] public Enemy[] clientEnemies;
    [HideInInspector] public List<Enemy> GameEnemies = new List<Enemy>();
    [HideInInspector] public List<Enemy> UsedEnemies = new List<Enemy>();
    [HideInInspector] public List<Enemy> DyingEnemies = new List<Enemy>();
    [HideInInspector] public List<EnemyTransformInfo> enemiesInfo = new List<EnemyTransformInfo>();
    [HideInInspector] public List<List<Enemy>> enemiesByType = new List<List<Enemy>>();
    [HideInInspector] public List<HashSet<Enemy>> usedEnemiesByType = new List<HashSet<Enemy>>();
    [HideInInspector] public List<HashSet<Enemy>> clientEnemiesByType = new List<HashSet<Enemy>>();
    [HideInInspector] public List<GameObject> spawners = new List<GameObject>();
    [HideInInspector] public HashSet<GameObject> usedSpawners = new HashSet<GameObject>();
    [HideInInspector][SyncVar] public bool running = false;
    public LayerMask spawnableLocations, ignoredObstacles;
    Vector2 dir;
    bool possiblePos;
    public TextMeshProUGUI enemyCounterTxt;
    public int maxEnemyCount = 500;
    public int[] maxSoundPerEnemyType = new int[6];
    //public int hordesToWin = 3;
    int hordeCount;
    public float lastTime;
    Timer aiCalcTimer = new Timer(false);
    float enemyAIupdateRate = 1f / 10f; // Hz

    public List<EnemyElementColors> enemyElementColors = new List<EnemyElementColors>();

    public ScriptableRendererFeature xray;

    [Header("Ground Raycast Options")]
    [SerializeField] protected LayerMask RayMasks;
    private void Awake()
    {
        xray.SetActive(false);
        hordeIndex = 0;
        clientEnemies = new Enemy[maxEnemyCount * baseEnemyChances.Count];
        GameManager.Instance.hordeController = this;
        for (int i = 0; i < Directions.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / Directions.Length;
            Directions[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }
        JobDirectionData = new NativeArray<float3>(Directions.Length, Allocator.Persistent);
        JobDirectionData.CopyFrom(Directions);
        hordeCount = 0;
        spawners.Clear();
        enemiesByType.Clear();
        usedEnemiesByType.Clear();
        DyingEnemies.Clear();
        for (int i = 0; i < baseEnemyChances.Count; i++)
        {
            enemiesByType.Add(new List<Enemy>());
            usedEnemiesByType.Add(new HashSet<Enemy>());
        }
        if (isServer)
        {
            UpdateEnemyText(0);
        }
    }

    public override void OnStartClient()
    {
        if(!isServer)
        {
            clientEnemiesByType.Clear();
            for (int i = 0; i < baseEnemyChances.Count; i++)
            {
                clientEnemiesByType.Add(new HashSet<Enemy>());
            }
        }
    }
    private void OnDestroy()
    {
        if (JobDirectionData.IsCreated)
        {
            JobDirectionData.Dispose();
        }
    }
    public void UpdateEnemyActiveID()
    {
        if (!isServer) return;
        for (int i = 0; i < UsedEnemies.Count; i++)
        {
            UsedEnemies[i].UpdateIdWrapper(i);
        }
    }


    private void Update()
    {
        if (!running)
        {
            return;
        }
        if(isServer)
        {
            if (inHorde)
            {
                timer = Mathf.Round(hordeEndTime - Time.time);
                if (timer > 0)
                {
                    if ((int)timer % 60 >= 10)
                    {
                        UpdateTimerText(((int)timer / 60) + ":" + ((int)timer % 60));
                    }
                    else
                    {
                        UpdateTimerText(((int)timer / 60) + ":0" + ((int)timer % 60));
                    }
                }
                else
                {
                    UpdateTimerText("0:00");
                }
                bool aux = aiCalcTimer.timer(enemyAIupdateRate, Time.deltaTime, false, true);
                /*for (int i = 0; i < usedEnemiesByType.Count; i++)
                {
                    foreach (Enemy e in usedEnemiesByType[i])
                    {
                        if (e != null)
                        {
                            if (aux)
                            {
                                e.AICalculation();
                            }
                            //e.EnemyUpdate();
                        }
                    }
                }*/
                if (aux)
                {
                    Vector3[] results = StartAvoidanceJob();
                    for (int i = 0; i < UsedEnemies.Count; i++)
                    {
                        if (UsedEnemies[i] != null)
                        {
                            UsedEnemies[i].MoveDirection = results[i];
                            if(!(UsedEnemies[i] is CasterEnemy))
                            {
                                UsedEnemies[i].Reposition();
                            }
                            UsedEnemies[i].ResetKnockbackCooldown();
                            if (UsedEnemies[i].damaged)
                            {
                                UsedEnemies[i].Flicker();
                            }
                            UsedEnemies[i].EnemyUpdate();
                        }
                    }
                    foreach (Enemy e in StartEnemySoundJob())
                    {
                        e.soundController.PlayEnemySounds();
                    }
                }
                else
                {
                    for (int i = 0; i < UsedEnemies.Count; i++)
                    {
                        if (UsedEnemies[i] != null)
                        {
                            UsedEnemies[i].EnemyUpdate();
                            if (UsedEnemies[i].damaged)
                            {
                                UsedEnemies[i].Flicker();
                            }
                        }
                    }
                }

                if (DyingEnemies.Count > 0)
                {
                    for (int i = 0; i < DyingEnemies.Count; i++)
                    {
                        if (DyingEnemies[i] != null)
                        {
                            DyingEnemies[i].DyingUpdate();
                        }
                    }
                }
                //UpdateEnemiesPos(enemiesInfo);
            }
            else
            {
                timer = Mathf.Round(pauseEndTime - Time.time);
                if ((int)timer % 60 >= 10)
                {
                    UpdateTimerText(((int)timer / 60) + ":" + ((int)timer % 60));
                }
                else
                {
                    UpdateTimerText(((int)timer / 60) + ":0" + ((int)timer % 60));
                }
            }
        }
        else
        {
            if (inHorde)
            {
                bool aux = aiCalcTimer.timer(enemyAIupdateRate, Time.deltaTime, false, true);
                foreach (Enemy e in clientEnemies)
                {
                    if (e != null && e.gameObject.activeSelf)
                    {
                        e.EnemyClientUpdate();
                        if(aux)
                        {
                            if(!(e is CasterEnemy))
                            {
                                e.Reposition();
                            }
                        }

                        if (e.damaged)
                        {
                            e.Flicker();
                        }
                    }
                }
                if(aux)
                {
                    foreach (Enemy e in StartClientEnemySoundJob())
                    {
                        e.soundController.PlayClientEnemySounds();
                    }
                }
                if (DyingEnemies.Count > 0)
                {
                    for (int i = 0; i < DyingEnemies.Count; i++)
                    {
                        if (DyingEnemies[i] != null)
                        {
                            DyingEnemies[i].DyingUpdate();
                        }
                    }
                }
            }
        }
        lastTime = (float)NetworkTime.time;
    }
    public Vector3[] StartAvoidanceJob()
    {
        Vector3[] finalDirections;
        NativeArray<float3> results = new NativeArray<float3>(GameManager.Instance.hordeController.UsedEnemies.Count, Allocator.TempJob);
        NativeArray<EnemyJobData> enemiesInfo = new NativeArray<EnemyJobData>(UsedEnemies.Count, Allocator.TempJob);
        for (int i = 0; i < UsedEnemies.Count; i++)
        {
            //Debug.Log(UsedEnemies[i].currentCell.ID);
            if (UsedEnemies[i] != null)
            {
                enemiesInfo[i] = new EnemyJobData()
                {
                    Position = UsedEnemies[i].transform.position,
                    Size = UsedEnemies[i].size,
                    EnemyAvoidanceRadius = UsedEnemies[i].EnemyAvoidanceRadius,
                    SeparationForce = UsedEnemies[i].SeparationForce,
                    Priority = UsedEnemies[i].priority,
                    DetectionRadius = UsedEnemies[i].DetectionRadius,
                    //CurrentCell = UsedEnemies[i].currentCell.ID,
                    occupiedCellDepth = UsedEnemies[i].occupiedCellNum,
                    activationDistance = UsedEnemies[i].FlowfieldActivationDistance,
                    canSeePlayer = UsedEnemies[i].canSeeTarget,
                    CurrentCell = UsedEnemies[i].currentCell.ID

                };
            }
        }
        /*for (int i = 0; i < FlowFieldManager.instance.cellJobDatas.Length; i++)
        {
            CellJobData cell = FlowFieldManager.instance.cellJobDatas[i];
            cell.Direction = FlowFieldManager.instance.flowField.allCells[i].direction;
            FlowFieldManager.instance.cellJobDatas[i] = cell;
        }*/
        NativeArray<float3> playerPos = new NativeArray<float3>(FlowFieldManager.instance.Targets.Count, Allocator.TempJob);
        for(int i =0; i<FlowFieldManager.instance.Targets.Count; i++)
        {
            playerPos[i] = FlowFieldManager.instance.Targets[i].transform.position;
        }
        EnemyFieldLocation enemyLocation = new EnemyFieldLocation()
        {
            PlayerPositions = playerPos,
            CellNeighbors = FlowFieldManager.instance.CellNeighborID,
            maxEnemiesPerCell = 5,
            maxEnemyOccupiedCells = 9,
            Cells = FlowFieldManager.instance.cellJobDatas,
            EnemyData = enemiesInfo,

            cellEnemiesNum = new NativeArray<int>(FlowFieldManager.instance.cellJobDatas.Length, Allocator.TempJob),
            TargetIndices = new NativeArray<int>(UsedEnemies.Count, Allocator.TempJob),
            enemiesInField = new NativeArray<int>(5 * FlowFieldManager.instance.cellJobDatas.Length, Allocator.TempJob),
            enemyOcupiedCells = new NativeArray<int>(9 * UsedEnemies.Count, Allocator.TempJob),
            OccupiedCellsToCheck = new NativeArray<int>(9 * UsedEnemies.Count, Allocator.TempJob),

            flowfieldOffset = FlowFieldManager.instance.Offset - FlowFieldManager.instance.transform.position,
            CellSize = FlowFieldManager.instance.CellSize,
            CellCollumCount = FlowFieldManager.instance.CellCollumCount,
            CellCollumFirst = FlowFieldManager.instance.CellCollumFirst,
            ColumWidthValue = FlowFieldManager.instance.depth
        };
        JobHandle handle = enemyLocation.Schedule(UsedEnemies.Count, 64);
        handle.Complete();

        //ProcessResults
        for(int i = 0; i< UsedEnemies.Count; i++)
        {
            Enemy e = UsedEnemies[i];
            EnemyJobData EJD = enemyLocation.EnemyData[i];
            e.target = GameManager.Instance.Players[enemyLocation.TargetIndices[i]];
            e.targetVector = EJD.targetVector;
            e.currentCell = FlowFieldManager.instance.flowField.allCells[EJD.CurrentCell];
            e.forwardCell = FlowFieldManager.instance.flowField.allCells[EJD.fowardCell];

            //if (!Physics.Raycast(transform.position, math.normalize(EJD.targetVector),  math.length(EJD.targetVector), ~e.CanSeeTargetThrough))
            if(math.dot(enemyLocation.Cells[EJD.CurrentCell].Direction, enemyLocation.Cells[e.target.TargetCellID].Position) > 0.9f || EJD.CurrentCell== e.target.TargetCellID)
            {
                EJD.canSeePlayer = true;
            }
            else
            {
                EJD.canSeePlayer = false;
            }
            if(EJD.canSeePlayer && math.length(EJD.targetVector) < EJD.activationDistance)
            {
                EJD.interestDirection = math.normalize(EJD.targetVector);
            }
            else
            {
                EJD.interestDirection = enemyLocation.Cells[EJD.CurrentCell].Direction;
            }
            enemyLocation.EnemyData[i] = EJD;

            e.interestDirection = EJD.interestDirection;
            e.canSeeTarget = EJD.canSeePlayer;
        }

        AvoidanceCalculation calculation = new AvoidanceCalculation()
        {
            Directions = JobDirectionData,
            Cells = FlowFieldManager.instance.cellJobDatas,
            CellSize = FlowFieldManager.instance.CellSize,
            MaxCellsChecked = 64,
            MaxEnemyNeighbors = 32,
            maxEnemiesPerCell = enemyLocation.maxEnemiesPerCell,
            CellNeighbors = FlowFieldManager.instance.CellNeighborID,
            NeighborContexts = FlowFieldManager.instance.neighborContexts,
            //enemiesInField = EnemyFieldData.AsArray(),
            enemiesInField = enemyLocation.enemiesInField,
            EnemyData = enemyLocation.EnemyData,
            DirectionsOutput = results,
            cellEnemiesNum = enemyLocation.cellEnemiesNum,

            EnemyNeighbors = new NativeArray<int>(UsedEnemies.Count * 32, Allocator.TempJob),
            EnemyNeighborCounts = new NativeArray<int>(UsedEnemies.Count, Allocator.TempJob),
            cellsToCheck = new NativeArray<int>(UsedEnemies.Count * 64, Allocator.TempJob),
            enemiesInterest = new NativeArray<float>(UsedEnemies.Count * Directions.Length, Allocator.TempJob),
            enemiesDanger = new NativeArray<float>(UsedEnemies.Count * Directions.Length, Allocator.TempJob)

        };

        handle = calculation.Schedule(UsedEnemies.Count, 64);
        handle.Complete();

        finalDirections = new Vector3[results.Length];
        for (int i = 0; i < finalDirections.Length; i++)
        {
            finalDirections[i] = results[i];
        }
        enemyLocation.TargetIndices.Dispose();
        enemyLocation.enemiesInField.Dispose();
        enemyLocation.enemyOcupiedCells.Dispose();
        enemyLocation.OccupiedCellsToCheck.Dispose();
        enemyLocation.cellEnemiesNum.Dispose();

        enemiesInfo.Dispose();
        playerPos.Dispose();
        //cellNData.Dispose();
        //cellInfo.Dispose();
        //EnemyFieldData.Dispose();
        results.Dispose();
        //calculation.Directions.Dispose();
        calculation.EnemyNeighbors.Dispose();
        calculation.EnemyNeighborCounts.Dispose();
        calculation.cellsToCheck.Dispose();
        calculation.enemiesInterest.Dispose();
        calculation.enemiesDanger.Dispose();
        return finalDirections;
    }
    void FixedUpdate()
    {
        if (!isServer || !running)
        {
            return;
        }
        RaycastHit[] hit;
        float[] dot;
        StartEnemyRaycastJob(out hit, out dot);
        for (int i = 0; i < usedEnemiesByType.Count; i++)
        {
            foreach (Enemy e in usedEnemiesByType[i])
            {
                if (e != null)
                {
                    e.normalDot = dot[e.ActiveID.ID];
                    e.LastHitInfo = hit[e.ActiveID.ID];
                    e.FixedRBUpdate();
                }
            }
        }
    }
    void StartEnemyRaycastJob(out RaycastHit[] results, out float[] normalDot)
    {
        NativeArray<RaycastCommand> commands = new NativeArray<RaycastCommand>(UsedEnemies.Count, Allocator.TempJob);
        NativeArray<float> nDot = new NativeArray<float>(UsedEnemies.Count, Allocator.TempJob);

        NativeArray<EnemyJobData> enemiesInfo = new NativeArray<EnemyJobData>(UsedEnemies.Count, Allocator.TempJob);
        NativeArray<RaycastHit> Results = new NativeArray<RaycastHit>(UsedEnemies.Count, Allocator.TempJob);
        for (int i = 0; i < UsedEnemies.Count; i++)
        {
            if (UsedEnemies[i] != null)
            {
                enemiesInfo[i] = new EnemyJobData()
                {
                    Position = UsedEnemies[i].transform.position,
                    height = UsedEnemies[i].height,
                    terrainBuffer = UsedEnemies[i].terrainBuffer
                };
            }
        }
        EnemyGroundRaycastJob raycastJob = new EnemyGroundRaycastJob()
        {
            EnemyData = enemiesInfo,
            GroundMask = RayMasks,
            Commands = commands,
        };
        JobHandle handle = raycastJob.Schedule(UsedEnemies.Count, 64);
        JobHandle RaycastHandle = RaycastCommand.ScheduleBatch(raycastJob.Commands, Results, 64, handle);
        EnemyCalculateDotJob dotJob = new EnemyCalculateDotJob()
        {
            Res = Results,
            NormalDot = nDot
        };
        JobHandle dotHandle = dotJob.Schedule(UsedEnemies.Count, 64, RaycastHandle);
        dotHandle.Complete();
        results = Results.ToArray();
        normalDot = dotJob.NormalDot.ToArray();

        enemiesInfo.Dispose();
        Results.Dispose();
        nDot.Dispose();
        commands.Dispose();

    }

    List<Enemy> StartEnemySoundJob()
    {
        List<Enemy> selectedEnemies = new List<Enemy>();
        NativeArray<EnemyJobData> enemiesInfo = new NativeArray<EnemyJobData>(UsedEnemies.Count, Allocator.TempJob);
        for (int i = 0; i < UsedEnemies.Count; i++)
        {
            if (UsedEnemies[i] != null)
            {
                enemiesInfo[i] = new EnemyJobData()
                {
                    Position = UsedEnemies[i].transform.position,
                };
            }
        }
        float3 playerPos = float3.zero;
        foreach(Player p in GameManager.Instance.Players)
        {
            if (p.isLocalPlayer)
            {
                playerPos = p.transform.position;
                break;
            }
        }
        for(int i = 0; i<usedEnemiesByType.Count; i++)
        {
            HashSet<Enemy> hash = usedEnemiesByType[i];
            NativeArray<int> enemyTypeIndices = new NativeArray<int>(hash.Count, Allocator.TempJob);
            int index = 0;
            foreach(Enemy e in hash)
            {
                if (e != null)
                {
                    enemyTypeIndices[index] = e.ActiveID.ID;
                    index++;
                }
            }
            EnemySoundJob soundJob = new EnemySoundJob()
            {
                PlayerPosition = playerPos,
                SoundDistance = 35,
                MaxEnemies = maxSoundPerEnemyType[i],
                EnemyTypeIndices = enemyTypeIndices,
                EnemyData = enemiesInfo,
                SelectedEnemyIndices = new NativeList<int>(Allocator.TempJob)
            };
            JobHandle handle = soundJob.Schedule();
            handle.Complete();
            foreach(int id in soundJob.SelectedEnemyIndices)
            {
                selectedEnemies.Add(UsedEnemies[id]);
            }
            enemyTypeIndices.Dispose();
            soundJob.SelectedEnemyIndices.Dispose();
            
        }
        enemiesInfo.Dispose();
        return selectedEnemies;
    }

    List<Enemy> StartClientEnemySoundJob()
    {
        List<Enemy> selectedEnemies = new List<Enemy>();
        NativeArray<EnemyJobData> enemiesInfo = new NativeArray<EnemyJobData>(clientEnemies.Length, Allocator.TempJob);
        for (int i = 0; i < clientEnemies.Length; i++)
        {
            if (clientEnemies[i] != null && clientEnemies[i].gameObject.activeSelf)
            {
                enemiesInfo[i] = new EnemyJobData()
                {
                    Position = clientEnemies[i].transform.position,
                };
            }
        }
        float3 playerPos = float3.zero;
        foreach(Player p in GameManager.Instance.Players)
        {
            if (p.isLocalPlayer)
            {
                playerPos = p.transform.position;
                break;
            }
        }
        for(int i = 0; i < clientEnemiesByType.Count; i++)
        {
            HashSet<Enemy> hash = clientEnemiesByType[i];
            NativeArray<int> enemyTypeIndices = new NativeArray<int>(hash.Count, Allocator.TempJob);
            int index = 0;
            foreach(Enemy e in hash)
            {
                if (e != null && e.gameObject.activeSelf)
                {
                    enemyTypeIndices[index] = e.instanceIndex;
                    index++;
                }
            }
            EnemySoundJob soundJob = new EnemySoundJob()
            {
                PlayerPosition = playerPos,
                SoundDistance = 35,
                MaxEnemies = maxSoundPerEnemyType[i],
                EnemyTypeIndices = enemyTypeIndices,
                EnemyData = enemiesInfo,
                SelectedEnemyIndices = new NativeList<int>(Allocator.TempJob)
            };
            JobHandle handle = soundJob.Schedule();
            handle.Complete();
            foreach(int id in soundJob.SelectedEnemyIndices)
            {
                selectedEnemies.Add(clientEnemies[id]);
            }
            enemyTypeIndices.Dispose();
            soundJob.SelectedEnemyIndices.Dispose();
            
        }
        enemiesInfo.Dispose();
        return selectedEnemies;
    }
    public void Initialize()
    {
        if (!isServer || running) return;

        StartPause();
        running = true;
    }

    [Server]
    public void StartPause()
    {
        RPCPlayMusic(MusicType.Intermission);
        xray.SetActive(false);
        XRayOff();
        pauseStartTime = Time.time;
        pauseEndTime = pauseStartTime + pauseDuration;
        inPause = true;
        foreach (Player p in GameManager.Instance.Players)
        {
            if (p.dead)
            {
                p.GetComponent<PlayerDamageHandler>().Respawn();
            }
            p.SetReadyImageVisibility(true);
            foreach (AllyCardUI card in p.myCards)
            {
                card.SetReadyVisibility(card.id.connectionToClient, true);
            }
        }
        StartCoroutine(EndPause());
    }

    [ClientRpc]
    public void XRayOn()
    {
        xray.SetActive(true);
    }

    [ClientRpc]
    public void XRayOff()
    {
        xray.SetActive(false);
    }

    [ClientRpc]
    private void RPCPlayMusic(MusicType musicType)
    {
        if (AudioController.instance != null)
        {
            AudioController.instance.PlayMusic(musicType);
        }
    }

    [Server]
    public void StartHorde()
    {
        RPCPlayMusic(MusicType.Round);
        foreach (Player p in GameManager.Instance.Players)
        {
            if (p.dead)
            {
                p.GetComponent<PlayerDamageHandler>().Respawn();
            }
        }
        hordeCount++;
        hordeStartTime = Time.time;
        hordeEndTime = hordeStartTime + hordes[hordeIndex].hordeDuration;
        spawnTime = Mathf.Lerp(hordes[hordeIndex].baseSpawnerSpawnTime, hordes[hordeIndex].minSpawnerSpawnTime, hordes[hordeIndex].spawnerFrequencyCurve.Evaluate(0));
        inHorde = true;
        inHordeTime = true;
        usedSpawners.Clear();
        enemies.Clear();
        foreach (HashSet<Enemy> hs in usedEnemiesByType)
        {
            hs.Clear();
        }
        StartCoroutine(StopSpawning());
        StartCoroutine(SpawnSpawner());
        StartCoroutine(DelayUpdateEnemiesPos());
    }
    IEnumerator DelayUpdateEnemiesPos()
    {
        /*yield return new WaitForSeconds(0.2f);
        UpdateEnemiesPos(enemiesInfo);
        if (inHorde)
        {
            StartCoroutine(DelayUpdateEnemiesPos());
        }*/
        while (inHorde)
        {
            yield return new WaitForSeconds(0.2f);
            UpdateEnemiesPos(enemiesInfo);
        }
    }

    [ClientRpc]
    public void UpdateEnemiesPos(List<EnemyTransformInfo> aux)
    {
        if (isServer)
        {
            return;
        }
        for (int i = 0; i < aux.Count; i++)
        {
            /*if (aux[i].enemy != null && aux[i].enemy.activeSelf)
            {
                if (enemiesInfo.Count == i)
                {
                    enemiesInfo.Add(new EnemyTransformInfo(aux[i].enemy, aux[i].pos, aux[i].rot, Time.time, aux[i].vel));
                }
                else
                {
                    enemiesInfo[i] = new EnemyTransformInfo(aux[i].enemy, aux[i].pos, aux[i].rot, Time.time, aux[i].vel);
                }
                //aux[i].enemy.transform.position = aux[i].pos;
                //aux[i].enemy.transform.rotation = Quaternion.Euler(0, aux[i].rot, 0);
            }*/
            if (enemiesInfo.Count == i)
            {
                enemiesInfo.Add(new EnemyTransformInfo(aux[i].pos, aux[i].rot, /*aux[i].lastTime,*/ aux[i].vel));
            }
            else
            {
                enemiesInfo[i] = new EnemyTransformInfo(aux[i].pos, aux[i].rot,/* aux[i].lastTime, */aux[i].vel);
            }
        }
    }


    [ClientRpc]
    public void UpdateTimerText(string txt)
    {
        if (timerTxt != null)
        {
            timerTxt.text = txt;
        }

        if (GameManager.Instance != null && GameManager.Instance.uiController != null && GameManager.Instance.uiController.playerUI != null)
        {
            GameManager.Instance.uiController.playerUI.UpdateHordeTimerText(txt);
        }
    }

    [ClientRpc]
    public void UpdateEnemyText(int ammount)
    {
        enemyCounterTxt.text = ammount.ToString();
    }

    [Server]
    IEnumerator SpawnSpawner()
    {
        foreach (Player p in GameManager.Instance.Players)
        {
            spawnPos = GetSpawnPos(p.transform.position);
            if(spawnPos != Vector3.zero)
            {
                if (spawners.Count <= usedSpawners.Count)
                {
                    aux = Instantiate(spawner, spawnPos, Quaternion.identity);
                    spawners.Add(aux);
                    NetworkServer.Spawn(aux);
                }
                else
                {
                    foreach (GameObject s in spawners)
                    {
                        if (!usedSpawners.Contains(s))
                        {
                            aux = s;
                            aux.transform.position = spawnPos;
                            aux.SetActive(true);
                            ActivateSpawner(aux, spawnPos);
                            break;
                        }
                    }
                }
                //selections.Clear();
                /*foreach(int i in difficulties[difficulty].indexes)
                {
                    selections.Add(enemyChances[i]);
                }*/
                aux.GetComponent<EnemySpawner>().Initialize(hordes[hordeIndex].enemyChances, hordes[hordeIndex].baseEnemySpawnTime, hordes[hordeIndex].minEnemySpawnTime, Mathf.Min(hordes[hordeIndex].maxLifeTime, hordeEndTime - Time.time), hordeStartTime, hordes[hordeIndex].hordeDuration, maxEnemySpawnRadius);
                usedSpawners.Add(aux);
            }
        }
        if (inHordeTime)
        {
            yield return new WaitForSeconds(spawnTime);
            spawnTime = Mathf.Lerp(hordes[hordeIndex].baseSpawnerSpawnTime, hordes[hordeIndex].minSpawnerSpawnTime, hordes[hordeIndex].spawnerFrequencyCurve.Evaluate(Mathf.Clamp((Time.time - hordeStartTime) / hordes[hordeIndex].hordeDuration, 0, 1)));
            StartCoroutine(SpawnSpawner());
        }
    }
    [ClientRpc]
    public void ActivateSpawner(GameObject obj, Vector3 pos)
    {
        obj.transform.position = pos;
        obj.SetActive(true);
    }

    [Server]
    IEnumerator StopSpawning()
    {
        yield return new WaitForSeconds(hordes[hordeIndex].hordeDuration);
        xray.SetActive(true);
        XRayOn();
        inHordeTime = false;
        foreach(Player p in GameManager.Instance.Players)
        {
            p.ResetReady();
        }
        //StopAllCoroutines();
        CheckEnemyCount();
    }


    [Server]
    IEnumerator EndPause()
    {
        yield return new WaitForSeconds(pauseDuration);
        inPause = false;
        StartHorde();
    }

    public Vector3 GetSpawnPos(Vector3 playerPos)
    {
        FieldCell auxCell = null;
        //RaycastHit hit = new RaycastHit();
        Vector3 pos, aux;
        possiblePos = false;
        bool oppositeOccupied = false;
        float radius, auxMaxRadius = maxSpawnRadius, auxMinRadius = minSpawnRadius;
        while (!possiblePos && auxMaxRadius < radiusLimit)
        {
            if(usedSpawners.Count > 0 && !oppositeOccupied)
            {
                aux = GetOppositeDirection(playerPos);
                dir = new Vector2(aux.x, aux.z).normalized;
            }
            else
            {
                do
                {
                    dir = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)).normalized;
                }
                while (dir == Vector2.zero);
            }
            radius = UnityEngine.Random.Range(auxMinRadius, auxMaxRadius);
            pos = playerPos + new Vector3(dir.x * radius, heightCheckPoint, dir.y * radius);
            /*if (Physics.Raycast(pos, Vector3.down, out hit, checkHeight, spawnableLocations))
            {
                Collider[] obstacles = Physics.OverlapSphere(pos, maxEnemySpawnRadius, ignoredObstacles);
                if(obstacles.Length <= 0)
                {
                    possiblePos = true;
                }
            }*/
            auxCell = FlowFieldManager.instance.WorldToGridPosition(pos);
            if(auxCell != null && auxCell.Neighbors.Count >= 8)
            {
                possiblePos = true;
            }
            oppositeOccupied = true;
            auxMinRadius += radiusStepIncrease;
            auxMaxRadius += radiusStepIncrease;
        }
        if(possiblePos)
        {
            return auxCell.position + Vector3.up * spawnerHeight;
            //return hit.point + Vector3.up * spawnerHeight;
        }
        else
        {
            return Vector3.zero;
        }
    }

    Vector3 GetOppositeDirection(Vector3 playerPos)
    {
        Vector3 aux = Vector3.zero;
        foreach(GameObject go in usedSpawners)
        {
            aux += playerPos - go.transform.position;
        }
        return aux;
    }

    public void CheckEnemyCount()
    {
        if (!isServer)
        {
            return;
        }
        if (enemies.Count == 0)
        {
            inHorde = false;
            if (hordeCount < hordes.Count)
            {
                hordeIndex++;
                StartPause();
            }
            else
            {
                running = false;
                Victory();
            }
        }
    }

    [ClientRpc]
    public void Victory()
    {
        if (AudioController.instance != null)
        {
            AudioController.instance.PlayMusic(MusicType.Menu);
        }
        GameManager.Instance.uiController.sharedUI.SetActive(false);
        GameManager.Instance.uiController.playerUI.pausePanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.spellPanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.deathPanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.victoryPanel.SetActive(true);
        GameManager.Instance.uiController.playerUI.EnableUICursor();
    }

    public void CheckDeadPlayers()
    {
        if (!isServer)
        {
            return;
        }
        bool allDead = true;
        foreach (Player p in GameManager.Instance.Players)
        {
            if (!p.dead)
            {
                allDead = false;
                break;
            }
        }
        if (allDead)
        {
            running = false;
            Defeat();
        }
    }

    [ClientRpc]
    public void Defeat()
    {
        if (AudioController.instance != null)
        {
            AudioController.instance.PlayMusic(MusicType.Menu);
        }
        GameManager.Instance.uiController.sharedUI.SetActive(false);
        GameManager.Instance.uiController.playerUI.pausePanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.spellPanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.deathPanel.SetActive(false);
        GameManager.Instance.uiController.playerUI.defeatPanel.SetActive(true);
        GameManager.Instance.uiController.playerUI.EnableUICursor();
    }

    public void CheckReadyPlayers()
    {
        if (!isServer)
        {
            return;
        }

        bool everyoneReady = true;
        foreach (Player p in GameManager.Instance.Players)
        {
            if (!p.readyForHorde)
            {
                everyoneReady = false;
            }
        }
        if (everyoneReady)
        {
            StopAllCoroutines();
            foreach (Player p in GameManager.Instance.Players)
            {
                p.SetReadyImageVisibility(false);
                foreach (AllyCardUI card in p.myCards)
                {
                    card.SetReadyVisibility(card.id.connectionToClient, false);
                }
            }
            inPause = false;
            StartHorde();
        }
    }

    [Server]
    public void CheckGameplayLoaded()
    {
        int expectedPlayers = NetworkManager.singleton.GetComponent<RoomManager>().playerList.Count;
        if (GameManager.Instance.Players.Count < expectedPlayers) return;

        foreach (Player player in GameManager.Instance.Players)
        {
            if (!player.gameplayLoaded) return;
        }
        Initialize();
        RPCStartGameplay();
    }

    [ClientRpc]
    private void RPCStartGameplay()
    {
        PlayerUI playerUI = GameManager.Instance.uiController.playerUI;
        if (playerUI != null)
        {
            playerUI.FinishLoading();
        }
    }
}

[Serializable]
public class HordeSettings
{
    //public string difficulty;
    //public List<int> indexes;
    public List<EnemySelection> enemyChances;
    public AnimationCurve spawnerFrequencyCurve;
    public AnimationCurve baseHPMultiplierCurve;
    public AnimationCurve enemySpawnRateCurve;
    //public AnimationCurve elementalCurve;
    public float baseSpawnerSpawnTime = 5, minSpawnerSpawnTime = 2.5f, baseEnemySpawnTime, minEnemySpawnTime, maxLifeTime,/* baseElemental, maxElemental, */hordeDuration = 180;
    //public int casterEnemyIndex = -1;
}

public struct EnemyTransformInfo
{
    //public GameObject enemy;
    public Vector3 pos;
    public byte rot;
    //public float lastTime;
    public Vector3 vel;

    public EnemyTransformInfo(/*GameObject enemy, */Vector3 pos, byte rot/*, float lastTime*/, Vector3 vel)
    {
        //this.enemy = enemy;
        this.pos = pos;
        this.rot = rot;
        //this.lastTime = lastTime;
        this.vel = vel;
    }
}

[Serializable]
public struct EnemyElementColors
{
    public string element;
    public Color mainColor;
    [ColorUsage(true, true)]
    public Color emissionColor;
    [ColorUsage(true, true)]
    public Color emissionColor1;
}
