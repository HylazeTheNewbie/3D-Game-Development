using UnityEngine;

public class DNACollectionScript : MonoBehaviour
{
    public static int dnaCount = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            dnaCount = dnaCount + 1;
            Debug.Log("DNA collected: " + dnaCount);
            Destroy(gameObject);
        }
    }
}
