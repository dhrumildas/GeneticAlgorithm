using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System;
using System.IO;
using System.Text;


public class GameController : MonoBehaviour
{
    [SerializeField] private BeeGASettings gaSettings;
    [SerializeField] private GameObject beePrefab;
    [SerializeField] private GameObject flowerPrefab;
    [SerializeField] private Transform hiveTransform;
    [SerializeField] private BoxCollider2D spawnArea;

    List<BeeAgent> beeAgents = new List<BeeAgent>();
    List<Flower> flowers = new List<Flower>();
    List<Vector2> flowerPositions = new List<Vector2>();
    [SerializeField] private float generationTimer = 0f;
    [SerializeField] private bool isSimulationRunning;
    public int currentGenerationNectar = 0;
    public int currentGenCollisions = 0;
    public int generationIndex;


    public int totalNectarThisGen;
    public int bestBeeNectarDeposited;
    public string bestBeeGenes;


    [Header("Info Panel (LAB STYLE)")]
    [SerializeField] private TMP_Text uiGeneration;
    [SerializeField] private TMP_Text uiBestFitness;
    [SerializeField] private TMP_Text uiMeanFitness;
    [SerializeField] private TMP_Text uiNectar;
    [SerializeField] private TMP_Text uiGAParams;
    [SerializeField] private TMP_Text uiTimer;


    public BeeGenome beeGenome;
    [Header("Avoid Obstacles for Flower Spawn")]
    [SerializeField] private LayerMask obstacleLayerMask;
    [SerializeField] private float flowerSpawnRadius = 0.5f;
    [SerializeField] private int maxSpawnAttempts = 25;

    [Header("Experiment Control")]
    [SerializeField] private bool usemaxGen = true;
    [SerializeField] private int maxGen = 30;
    [SerializeField] private bool autoExport = true;

    [System.Serializable]
    public class GenerationLog
    {
        public int generation;
        public float bestFitness;
        public float meanFitness;

        public int totalNectarThisGen;
        public int bestBeeNectarDeposited;
        public string bestBeeGenes;

        public float mutationRate;
        public float mutationRange;
        public int tournamentK;
        public int elitismCount;
        public float duration;
    }


    private readonly List<GenerationLog> logs = new List<GenerationLog>();

    private float lastBestFitness = 0f;
    private float lastMeanFitness = 0f;

    void Start()
    {
        if (gaSettings == null)
        {
            Debug.LogError("GA Settings not assigned in GameController!");
            enabled = false;
            return;
        }
        generationIndex = 0;
        StartSim();
        InvokeRepeating("RespawnFlowers", gaSettings.flowerRespawnTime, gaSettings.flowerRespawnTime);
    }

    void Update()
    {
        if (!isSimulationRunning) return;
        generationTimer -= Time.deltaTime;
        if (generationTimer <= 0f)
        {
            isSimulationRunning = false;
            generationTimer = 0f;
            generationIndex++;
            BeeStats();
            SortBeesByFitness();
            ComputeStats();

            if (usemaxGen && generationIndex >= maxGen)
            {
                isSimulationRunning = false;
                generationTimer = 0f;
                if (autoExport)
                    ExportCSV();

                Debug.Log($"Simulation finished at Gen {generationIndex}. CSV exported = {autoExport}");
                return;
            }

            EndGeneration();
        }

        UpdateUI();
    }


    private void ComputeStats()
    {
        if (beeAgents.Count == 0) { lastBestFitness = 0f; lastMeanFitness = 0f; return; }

        float sum = 0f;
        float best = beeAgents[0].fitness; // assuming already sorted best->worst
        for (int i = 0; i < beeAgents.Count; i++)
            sum += beeAgents[i].fitness;

        float mean = sum / beeAgents.Count;

        lastBestFitness = best;
        lastMeanFitness = mean;

        BeeAgent bestBee = beeAgents[0]; // already sorted best->worst

        logs.Add(new GenerationLog
        {
            generation = generationIndex,
            bestFitness = best,
            meanFitness = mean,
            mutationRate = gaSettings.mutationRate,
            mutationRange = gaSettings.mutationRange,
            tournamentK = gaSettings.tournamentK,
            elitismCount = gaSettings.elitismCount,
            duration = gaSettings.generationDuration,

            totalNectarThisGen = currentGenerationNectar,
            bestBeeNectarDeposited = (bestBee != null) ? bestBee.nectarDepositedThisGen : 0,
            bestBeeGenes = (bestBee != null) ? GenesToCsvString(bestBee.beeGenome) : ""
        });
    }


    private void BeeStats()
    {
        if (beeAgents.Count == 0) return;

        BeeAgent bestBee = null;
        BeeAgent worstBee = null;

        foreach (BeeAgent bee in beeAgents)
        {
            if (bee == null) continue;
            if (bee.nectarDepositedThisGen == 0)
            {
                bee.timeToDepositThisGen = gaSettings.generationDuration;
            }
            if (bestBee == null)
            {
                bestBee = bee;
                worstBee = bee;
                continue;
            }

            if (
                bee.nectarDepositedThisGen > bestBee.nectarDepositedThisGen ||
                (
                    bee.nectarDepositedThisGen == bestBee.nectarDepositedThisGen &&
                    bee.collisionCountThisGen < bestBee.collisionCountThisGen
                ) ||
                (
                    bee.nectarDepositedThisGen == bestBee.nectarDepositedThisGen &&
                    bee.collisionCountThisGen == bestBee.collisionCountThisGen &&
                    bee.timeAliveThisGen < bestBee.timeAliveThisGen
                )
            )
            {
                bestBee = bee;
            }

            if (
                bee.nectarDepositedThisGen < worstBee.nectarDepositedThisGen ||
                (
                    bee.nectarDepositedThisGen == worstBee.nectarDepositedThisGen &&
                    bee.collisionCountThisGen > worstBee.collisionCountThisGen
                ) ||
                (
                    bee.nectarDepositedThisGen == worstBee.nectarDepositedThisGen &&
                    bee.collisionCountThisGen == worstBee.collisionCountThisGen &&
                    bee.timeAliveThisGen > worstBee.timeAliveThisGen
                )
            )
            {
                worstBee = bee;
            }
        }

    }

    private void RespawnFlowers()
    {

        foreach (Vector2 pos in flowerPositions)
        {
            Flower flower = GetFlowerPos(pos);

            if (flower != null && !flower.isAvailable)
            {
                flower.isAvailable = true;

                flower.gameObject.SetActive(true);
            }
        }
    }

    private Flower GetFlowerPos(Vector2 position)
    {
        foreach (Flower flower in flowers)
        {
            if ((Vector2)flower.transform.position == position)

                return flower;
        }
        return null;

    }

    private void GenomeSpawn(List<BeeGenome> genomes)
    {
        for (int i = 0; i < genomes.Count; i++)
        {
            GameObject beeObject = Instantiate(beePrefab, hiveTransform.position, Quaternion.identity);
            BeeAgent beeAgent = beeObject.GetComponent<BeeAgent>();

            if (beeAgent != null)
            {
                beeAgent.gameController = this;
                beeAgent.hiveTransform = hiveTransform;
                beeAgents.Add(beeAgent);

                beeAgent.SetGenome(genomes[i]);
            }
        }
    }

    void SpawnFlowers()
    {

        flowers.Clear();

        if (flowerPositions.Count == 0)
        {
            for (int i = 0; i < gaSettings.flowerCount; i++)
            {
                Vector2 pos = Vector2.zero;
                bool foundValidPos = false;
                int attempts = 0;

                while (!foundValidPos && attempts < maxSpawnAttempts)
                {
                    attempts++;

                    pos = new Vector2(
                        UnityEngine.Random.Range(spawnArea.bounds.min.x, spawnArea.bounds.max.x),
                        UnityEngine.Random.Range(spawnArea.bounds.min.y, spawnArea.bounds.max.y)
                    );

                    Collider2D hit = Physics2D.OverlapCircle(pos, flowerSpawnRadius, obstacleLayerMask);

                    if (hit == null)
                    {

                        foundValidPos = true;
                    }
                }

                if (!foundValidPos)
                {
                    Debug.LogWarning("Could not find valid spawn position for flower " + i);
                    continue;

                }

                flowerPositions.Add(pos);
            }
        }

        for (int i = 0; i < flowerPositions.Count; i++)
        {
            GameObject flowerObj = Instantiate(flowerPrefab, flowerPositions[i], Quaternion.identity);

            Flower flower = flowerObj.GetComponent<Flower>();
            if (flower != null)
            {
                flowers.Add(flower);
            }
        }
    }

    void StartSim()
    {
        currentGenerationNectar = 0;
        currentGenCollisions = 0;

        generationTimer = gaSettings.generationDuration;

        isSimulationRunning = true;

        SpawnRandomBees();

        SpawnFlowers();

        UpdateUI();

    }

    private void SpawnRandomBees()
    {
        for (int i = 0; i < gaSettings.beeCount; i++)
        {
            GameObject beeObject = Instantiate(beePrefab, hiveTransform.position, Quaternion.identity);
            BeeAgent beeAgent = beeObject.GetComponent<BeeAgent>();

            if (beeAgent != null)
            {
                beeAgent.gameController = this;
                beeAgent.hiveTransform = hiveTransform;
                beeAgents.Add(beeAgent);

                BeeGenome randomGenome = CreateRandomGenome();
                beeAgent.SetGenome(randomGenome);

            }
        }
    }

    public void ReportNectarCollected()
    {
        currentGenerationNectar++;
    }
    private void SortBeesByFitness()
    {
        foreach (BeeAgent bee in beeAgents)
            bee.CalculateFitness();

        beeAgents.Sort((a, b) => b.fitness.CompareTo(a.fitness));

    }

    private void UpdateUI()
    {
        if (uiGeneration != null)
            uiGeneration.text = "Current Generation: " + generationIndex;

        if (uiBestFitness != null)
            uiBestFitness.text = "Best Fitness: " + lastBestFitness.ToString("0.00");

        if (uiMeanFitness != null)
            uiMeanFitness.text = "Mean Fitness: " + lastMeanFitness.ToString("0.00");

        if (uiNectar != null)
            uiNectar.text = "Total Nectar: " + currentGenerationNectar;

        if (uiTimer != null)
            uiTimer.text = $"Time: {Mathf.Max(0f, generationTimer):0.0}s";

        if (uiGAParams != null)
            uiGAParams.text =
                "Mutation Rate: " + gaSettings.mutationRate +
                "\nMutation Range: " + gaSettings.mutationRange +
                "\nTournament K: " + gaSettings.tournamentK +
                "\nElitism: " + gaSettings.elitismCount;
    }




    private void EndGeneration()
    {

        List<BeeGenome> nextGen = BuildNextGenerationGenomes();

        generationTimer = gaSettings.generationDuration;

        foreach (BeeAgent bee in beeAgents)
        {
            if (bee != null) Destroy(bee.gameObject);
        }
        beeAgents.Clear();

        RespawnFlowers();

        GenomeSpawn(nextGen);

        currentGenerationNectar = 0;
        currentGenCollisions = 0;

        isSimulationRunning = true;

        UpdateUI();
    }

    private List<BeeGenome> BuildNextGenerationGenomes()
    {
        BeeGenomeRanges ranges = new BeeGenomeRanges();

        int popSize = gaSettings.beeCount;
        int eliteCount = Mathf.Clamp(gaSettings.elitismCount, 0, popSize);

        List<BeeGenome> next = new List<BeeGenome>(popSize);

        for (int i = 0; i < eliteCount; i++)
            next.Add(CloneGenome(beeAgents[i].beeGenome));

        while (next.Count < popSize)
        {
            BeeGenome p1 = TournamentSelectGenome(gaSettings.tournamentK);
            BeeGenome p2 = TournamentSelectGenome(gaSettings.tournamentK);

            BeeGenome child = Crossover(p1, p2);
            Mutate(child, ranges);

            next.Add(child);
        }

        return next;
    }


    private BeeGenome TournamentSelectGenome(int k)
    {
        BeeAgent best = null;

        for (int i = 0; i < k; i++)
        {
            int idx = UnityEngine.Random.Range(0, beeAgents.Count);
            BeeAgent candidate = beeAgents[idx];

            if (candidate == null) continue;

            if (best == null || candidate.fitness > best.fitness)
                best = candidate;
        }

        if (best == null) best = beeAgents[0];

        return best.beeGenome;
    }

    private BeeGenome CloneGenome(BeeGenome g)
    {
        BeeGenome clone = new BeeGenome();
        clone.FromArray(g.ToArray());
        return clone;
    }

    private BeeGenome Crossover(BeeGenome parent1, BeeGenome parent2)
    {
        BeeGenome child = new BeeGenome();
        float[] parent1Genes = parent1.ToArray();
        float[] parent2Genes = parent2.ToArray();
        float[] childGenes = new float[parent1Genes.Length];

        for (int i = 0; i < parent1Genes.Length; i++)
        {
            childGenes[i] = UnityEngine.Random.value > 0.5f ? parent1Genes[i] : parent2Genes[i];
        }

        child.FromArray(childGenes);

        return child;
    }

    private void Mutate(BeeGenome genome, BeeGenomeRanges ranges)
    {
        float[] genes = genome.ToArray();

        for (int i = 0; i < genes.Length; i++)
        {
            if (UnityEngine.Random.value < gaSettings.mutationRate)
            {
                float min = ranges.GetMinValue(i);
                float max = ranges.GetMaxValue(i);

                float mutationAmount = UnityEngine.Random.Range(-gaSettings.mutationRange, gaSettings.mutationRange);
                genes[i] = Mathf.Clamp(genes[i] + mutationAmount, min, max);
            }
        }

        genome.FromArray(genes);
    }


    private BeeGenome CreateRandomGenome()
    {
        BeeGenome genome = new BeeGenome();
        genome.wFlower = UnityEngine.Random.Range(0f, 1f);
        genome.wHive = UnityEngine.Random.Range(0f, 1f);
        genome.wAvoid = UnityEngine.Random.Range(0f, 1f);
        genome.wNoise = UnityEngine.Random.Range(0f, 1f);
        genome.senseRange = UnityEngine.Random.Range(1f, 10f);
        genome.turnRate = UnityEngine.Random.Range(50f, 300f);
        genome.speed = UnityEngine.Random.Range(1f, 8f);
        return genome;
    }


    private string GenesToCsvString(BeeGenome g)
    {
        if (g == null) return "";

        // Keep it stable + readable
        // wFlower,wHive,wAvoid,wNoise,senseRange,turnRate,speed
        string s =
            $"{g.wFlower:0.###};{g.wHive:0.###};{g.wAvoid:0.###};{g.wNoise:0.###};{g.senseRange:0.###};{g.turnRate:0.###};{g.speed:0.###}";

        // CSV safety: wrap in quotes and escape any quotes (not expected, but safe)
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }



    //Had to ask peers and modify their old code to get this to work
    public void ExportCSV()
    {
        if (logs.Count == 0)
        {
            Debug.LogWarning("No logs to export yet.");
            return;
        }

        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        string path = Path.Combine(desktopPath, "BeeGA_Log.csv");  //Exports a log of data

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("generation,bestFitness,meanFitness,totalNectarThisGen,bestBeeNectarDeposited,bestBeeGenes,mutationRate,mutationRange,tournamentK,elitismCount,duration");


        for (int i = 0; i < logs.Count; i++)
        {
            var l = logs[i];
            sb.AppendLine(
            $"{l.generation},{l.bestFitness},{l.meanFitness},{l.totalNectarThisGen},{l.bestBeeNectarDeposited},{l.bestBeeGenes},{l.mutationRate},{l.mutationRange},{l.tournamentK},{l.elitismCount},{l.duration}"
            );

        }

        System.IO.File.WriteAllText(path, sb.ToString());
        Debug.Log("CSV exported to: " + path);
    }

}

