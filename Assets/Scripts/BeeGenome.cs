using UnityEngine;

[System.Serializable]
public class BeeGenome
{

    public float wFlower;

    public float wHive;

    public float wAvoid;

    public float wNoise;

    public float senseRange;

    public float turnRate;

    public float speed;

    public float[] ToArray()
    {
        return new float[]
        {
            wFlower, wHive, wAvoid, wNoise,
            senseRange, turnRate, speed
        };
    }

    public void FromArray(float[] genes)
    {
        if (genes == null || genes.Length < 7)
        {
            Debug.LogWarning("BeeGenome.FromArray: invalid genes array.");
            return;
        }

        wFlower = genes[0];
        wHive = genes[1];
        wAvoid = genes[2];
        wNoise = genes[3];
        senseRange = genes[4];
        turnRate = genes[5];
        speed = genes[6];
    }

    public BeeGenome Clone()
    {
        return new BeeGenome
        {
            wFlower = this.wFlower,
            wHive = this.wHive,
            wAvoid = this.wAvoid,
            wNoise = this.wNoise,
            senseRange = this.senseRange,
            turnRate = this.turnRate,
            speed = this.speed
        };
    }
}

