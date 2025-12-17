using UnityEngine;

public class Flower : MonoBehaviour
{
    public bool isAvailable = true;

    public void Collect()
    {
        if (!isAvailable) return;

        isAvailable = false;
        gameObject.SetActive(false);
    }

    void Start()
    {

    }

    void Update()
    {

    }
}

