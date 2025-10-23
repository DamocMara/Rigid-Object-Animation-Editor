using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class DraggableObject : MonoBehaviour
{
    private bool isDragging = false;
    private Plane dragPlane;
    private Camera cam;
    private Vector3 offset;


    void Start()
    {
        cam = Camera.main;
    }

  void OnMouseDown()
    {
        Debug.Log("Clicked on object: " + gameObject.name);

        ObjectScaler scaler = Object.FindFirstObjectByType<ObjectScaler>();
        if (scaler != null)
        {
            scaler.selectedObject = this.gameObject;
        }

        dragPlane = new Plane(Vector3.up, transform.position);
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (dragPlane.Raycast(ray, out float enter))
        {
            offset = transform.position - ray.GetPoint(enter);
            isDragging = true;
        }

        AnimatedObjectData data = GetComponent<AnimatedObjectData>();
        if (data != null && data.keyframes.Count > 1)
        {
            StartCoroutine(Animate(data.keyframes));
        }
    }

    
IEnumerator JumpRoutine(GameObject obj, AnimationKeyframe kf)
{
    Vector3 start = obj.transform.position;
    Vector3 forward = obj.transform.forward.normalized;
    Vector3 horizontalOffset = forward * kf.jumpDistance;
    Vector3 peak = start + horizontalOffset / 2f + Vector3.up * kf.jumpHeight;
    Vector3 end = start + horizontalOffset;

    float duration = kf.jumpDuration;
    float t = 0f;

    while (t < duration / 2f)
    {
        obj.transform.position = Vector3.Lerp(start, peak, t / (duration / 2f));
        t += Time.deltaTime;
        yield return null;
    }

    obj.transform.position = peak;
    t = 0f;

    while (t < duration / 2f)
    {
        obj.transform.position = Vector3.Lerp(peak, end, t / (duration / 2f));
        t += Time.deltaTime;
        yield return null;
    }

    obj.transform.position = end;
}


    IEnumerator Animate(List<AnimationKeyframe> animKeyframes)
    {
        for (int i = 0; i < animKeyframes.Count - 1; i++)
        {
            AnimationKeyframe a = animKeyframes[i];
            AnimationKeyframe b = animKeyframes[i + 1];

            float duration = b.time - a.time;
            float elapsed = 0f;
            Debug.Log("Intra in Animate");
            if (!string.IsNullOrEmpty(b.action) && b.action == "jump")
            {
             if ((b.position - a.position).magnitude < 0.01f)
            {
                b.position += this.gameObject.transform.forward * 0.1f;
                Debug.Log("jump in animate");
            }

            yield return StartCoroutine(JumpRoutine(this.gameObject, b));
            i++;
            continue;
            }

            while (elapsed < duration)
            {
                
                float t = elapsed / duration;
                transform.position = Vector3.Lerp(a.position, b.position, t);
                transform.rotation = Quaternion.Slerp(a.rotation, b.rotation, t);
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = b.position;
            transform.rotation = b.rotation;
        }
    }

    void OnMouseDrag()
    {
        if (!isDragging) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (dragPlane.Raycast(ray, out float enter))
        {
            transform.position = ray.GetPoint(enter) + offset;
        }
    }

    void OnMouseUp()
    {
        isDragging = false;
    }
    
    void Update()
    {
        if (isDragging)
            Debug.Log("Dragging " + gameObject.name);
    }

}
