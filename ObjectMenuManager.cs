using UnityEngine;

public class ObjectMenuManager : MonoBehaviour
{
    public GameObject scrollMenu;

    public void ToggleScrollMenu()
    {
         Debug.Log("Buton apasat!");
        scrollMenu.SetActive(!scrollMenu.activeSelf);
    }
}
