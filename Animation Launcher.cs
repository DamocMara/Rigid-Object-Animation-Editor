using UnityEngine;

public class AnimationLauncher : MonoBehaviour
{
    public AnimationEditor editor;

    public void LaunchAnimationEditor()
    {
        GameObject obj = Object.FindFirstObjectByType<ObjectScaler>()?.selectedObject;
        if (obj != null)
        {
            editor.ShowEditor(obj);
        }
    }
}
