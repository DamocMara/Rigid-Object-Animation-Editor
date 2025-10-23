using UnityEngine;

public class ObjectSelectionUI : MonoBehaviour
{
    public GameObject selectionPanel; 
    public Transform spawnPoint;

    public GameObject bedPrefab;
    public GameObject boxPrefab;
    public GameObject chairPrefab;
    public GameObject sofaPrefab;
    public GameObject closetPrefab;
    public GameObject lampPrefab;
    public GameObject tvPrefab;
    public GameObject flowerPrefab;
    public ObjectSpawner spawner;

    public void ShowPanel()
    {
        selectionPanel.SetActive(true);
    }

    public void SelectBed()
    {
        spawner.SpawnSelectedObject(bedPrefab);
        selectionPanel.SetActive(false);
    }


    public void SelectBox()
    {
        spawner.SpawnSelectedObject(boxPrefab);
        selectionPanel.SetActive(false);
    }

    public void SelectChair()
    {
        spawner.SpawnSelectedObject(chairPrefab);
        selectionPanel.SetActive(false);
    }

    public void SelectCloset()
    {
        spawner.SpawnSelectedObject(closetPrefab);
        selectionPanel.SetActive(false);
    }

    public void SelectLamp()
    {
        spawner.SpawnSelectedObject(lampPrefab);
        selectionPanel.SetActive(false);
    }

    public void SelectSofa()
    {
        spawner.SpawnSelectedObject(sofaPrefab);
        selectionPanel.SetActive(false);
    }

    public void SelectTV()
    {
        spawner.SpawnSelectedObject(tvPrefab);
        selectionPanel.SetActive(false);
    }

    public void SelectFlower()
    {
        spawner.SpawnSelectedObject(flowerPrefab);
        selectionPanel.SetActive(false);
    }
}
