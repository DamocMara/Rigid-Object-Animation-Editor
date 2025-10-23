using UnityEngine;

public class ObjectDrag3D : MonoBehaviour
{
    private Camera cam;
    private Plane dragPlane;
    private Vector3 offset;
    private bool isDragging = false;
    public ObjectScaler scaler;

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                if (hit.collider.gameObject == this.gameObject)
                {
                    dragPlane = new Plane(Vector3.up, transform.position);
                    if (dragPlane.Raycast(ray, out float enter))
                    {
                        offset = transform.position - ray.GetPoint(enter);
                        isDragging = true;
                        Debug.Log("Started dragging " + gameObject.name);

                        //Setez obiectul selectat in ObjectScaler
                        if (scaler != null)
                        {
                            scaler.SetSelectedObject(gameObject);
                        }
                    }
                }
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        if (isDragging)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter))
            {
                transform.position = ray.GetPoint(enter) + offset;
            }
        }
    }
}
