public class BeeGenomeRanges
{

    public float GetMinValue(int geneIndex)
    {
        switch (geneIndex)
        {
            case 0: return 0f;

            case 1: return 0f;

            case 2: return 0f;

            case 3: return 0f;

            case 4: return 1f;

            case 5: return 50f;

            case 6: return 1f;

            default: return 0f;
        }
    }

    public float GetMaxValue(int geneIndex)
    {
        switch (geneIndex)
        {
            case 0: return 1f;

            case 1: return 1f;

            case 2: return 1f;

            case 3: return 1f;

            case 4: return 10f;

            case 5: return 300f;

            case 6: return 8f;

            default: return 1f;
        }
    }

}

