using UnityEngine;

public class ObjectSpawner : MonoBehaviour
{
    public void SpawnSelectedObject(GameObject prefab)
    {
        if (prefab == null)
        {
            Debug.LogWarning("Prefab is null!");
            return;
        }

        // Pozitia de spawn: in fata camerei
        Vector3 spawnPosition = Camera.main.transform.position + Camera.main.transform.forward * 3f + Vector3.up * 0.5f;

        // Instantiere
        GameObject obj = Instantiate(prefab, spawnPosition, Quaternion.identity);

        // Asigurare Rigidbody
        if (obj.GetComponent<Rigidbody>() == null)
        {
            obj.AddComponent<Rigidbody>();
        }

        // Cautam ObjectScaler din scena
        ObjectScaler scaler = Object.FindFirstObjectByType<ObjectScaler>();

        // Daca obiectul are ObjectDrag3D, setam referinta la scaler
        ObjectDrag3D drag = obj.GetComponent<ObjectDrag3D>();
        if (drag != null && scaler != null)
        {
            drag.scaler = scaler;
        }

        // Setam obiectul curent ca fiind cel selectat
        if (scaler != null)
        {
            scaler.SetSelectedObject(obj);
        }

        Debug.Log("Object spawned and connected to scaler: " + obj.name);
    }
}
