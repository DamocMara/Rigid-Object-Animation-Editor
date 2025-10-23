using UnityEngine;

public class ObjectScaler : MonoBehaviour
{
    public GameObject selectedObject;

    public void SetSelectedObject(GameObject obj)
    {
        selectedObject = obj;
    }

    public void ScaleUp()
    {

        if (selectedObject != null)
        {
            selectedObject.transform.localScale *= 1.2f;
             Debug.Log("Size Up: " + selectedObject.name + " scale is now " + selectedObject.transform.localScale);
        }
    }

    public void ScaleDown()
    {
        if (selectedObject != null)
        {
            selectedObject.transform.localScale *= 0.8f;
             Debug.Log("Size Up: " + selectedObject.name + " scale is now " + selectedObject.transform.localScale);
        }
    }

    
}
