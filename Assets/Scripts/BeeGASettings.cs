using UnityEngine;

[CreateAssetMenu(fileName = "BeeGASettings", menuName = "BeeGame/GA Settings")]
public class BeeGASettings : ScriptableObject
{
    [Header("Population")]
    public int beeCount = 75;
    public int flowerCount = 15;

    [Header("Generation Timing")]
    public float generationDuration = 20f;
    public float flowerRespawnTime = 3f;

    [Header("GA Operators")]
    [Range(0f, 1f)] public float mutationRate = 0.05f;
    [Range(0f, 1f)] public float mutationRange = 0.10f;
    [Min(1)] public int tournamentK = 3;
    [Min(0)] public int elitismCount = 2;
}
