using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class AnimationEditor : MonoBehaviour
{
    public GameObject selectedObject;
    public GameObject animationPanel;
    public GameObject keyframeItemPrefab;
    public Transform keyframeListContainer;
    public TMP_InputField timeInputField;
    public AudioClip defaultClip;
    public List<Vector3> bezierPoints = new List<Vector3>();
    public TMP_InputField inputX;
    public TMP_InputField inputY;
    public TMP_InputField inputZ;
    public Transform pointListContainer;
    public GameObject pointListItemPrefab;
    public GameObject movePanel; 
    public BezierTrajectoryVisual trajectoryVisual; 
    public GameObject rotatePanel;
    public TMP_InputField angleInputField;
    public TMP_InputField rotationTimeInputField;
    public GameObject jumpPanel;
    public TMP_InputField jumpHeightInput;
    public TMP_InputField jumpDistanceInput;
    public TMP_InputField jumpDurationInput;
    public TMP_InputField jumpTimeInput;
    public float waitDuration = 0f;
    public GameObject stopPanel;
    public TMP_InputField stopDurationInput;
    public TMP_InputField stopTimeInput;
    public GameObject reversePanel;
    public TMP_InputField reverseStartTimeInput;
    public TMP_InputField reverseDurationInput;
    private Quaternion accumulatedRotation = Quaternion.identity;



    public float rotationStep = 15f;
    public float maxTime = 10f;

    private List<AnimationKeyframe> keyframes = new List<AnimationKeyframe>();
    private bool suppressKeyframeUI = false;
    private bool blockUIRefresh = false;
    public TMP_Dropdown bezierEasingDropdown;
    public EasingType bezierEasing = EasingType.Linear;
    public TMP_Dropdown speedMultiplierDropdown;
    public float bezierSpeedMultiplier = 1f;
    private Stack<AnimationKeyframe> actionHistory = new Stack<AnimationKeyframe>();


    public void ShowReversePanel()
    {
        if (reversePanel != null)
            reversePanel.SetActive(true);
    }

    public void CloseReversePanel()
    {
        if (reversePanel != null)
            reversePanel.SetActive(false);
    }

    private Vector3 CalculatePositionOnBezier(float t)
    {
        if (bezierPoints.Count < 2)
            return selectedObject.transform.position;

        int count = bezierPoints.Count;
        int i = 0;

        if (count >= 4)
        {
            Vector3 p0 = bezierPoints[i];
            Vector3 p1 = bezierPoints[i + 1];
            Vector3 p2 = bezierPoints[i + 2];
            Vector3 p3 = bezierPoints[i + 3];

            return CubicBezier(p0, p1, p2, p3, t);
        }
        else if (count == 3)
        {
            return QuadraticBezier(bezierPoints[0], bezierPoints[1], bezierPoints[2], t);
        }
        else
        {
            return LinearBezier(bezierPoints[0], bezierPoints[1], t);
        }
    }

    void RemoveDuplicatePositionKeyframes()
    {
        for (int i = keyframes.Count - 2; i >= 0; i--)
        {
            if ((keyframes[i].position - keyframes[i + 1].position).magnitude < 0.01f &&
                keyframes[i].action == keyframes[i + 1].action)
            {
                keyframes.RemoveAt(i + 1);
            }
        }
    }


    public void AddReverseKeyframe()
    {
        if (selectedObject == null) return;

        float.TryParse(reverseStartTimeInput.text, out float t);
        float.TryParse(reverseDurationInput.text, out float dur);

        float totalDuration = 2f * (bezierPoints.Count - 1);
        float normalizedT = Mathf.Clamp01(t / totalDuration);
        Vector3 pos = CalculatePositionOnBezier(normalizedT);

        AnimationKeyframe reverseKf = new AnimationKeyframe
        {
            time = t,
            position = pos,
            rotation = selectedObject.transform.rotation,
            action = "reverse",
            waitDuration = Mathf.Max(0.1f, dur)
        };

        keyframes.Add(reverseKf);
        actionHistory.Push(reverseKf);

        //Caut keyframe-ul urmator
        float resumeTime = t + dur;
        AnimationKeyframe after = keyframes.Find(k => Mathf.Approximately(k.time, resumeTime));

        if (after != null)
        {
            after.position = pos; //Plec de unde s-a terminat reverse
        }

        keyframes.Sort((a, b) => a.time.CompareTo(b.time));
        RefreshKeyframeList();

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
            data.keyframes = new List<AnimationKeyframe>(keyframes);

        Debug.Log($"Reverse la t={t} durata={dur} pos={pos}");
        CloseReversePanel();
    }


    IEnumerator ContinueBezierFrom(List<Vector3> continuationPoints, float startTime)
    {
        if (continuationPoints.Count < 2)
        {
            Debug.LogWarning("Prea putine puncte pentru a continua Bezier.");
            yield break;
        }

        float durationPerSegment = 2f / bezierSpeedMultiplier;
        float step = 0.05f;
        float currentTime = startTime;

        int i = 0;

        while (i < continuationPoints.Count - 1)
        {
            Vector3 p0 = continuationPoints[i];
            Vector3 p1 = continuationPoints[i + 1];
            Vector3 p2 = (i + 2 < continuationPoints.Count) ? continuationPoints[i + 2] : p1;
            Vector3 p3 = (i + 3 < continuationPoints.Count) ? continuationPoints[i + 3] : p2;

            float duration = durationPerSegment;

            for (float t = 0; t < 1f; t += step)
            {
                float easedT = ApplyEasing(t, bezierEasing);
                Vector3 pos = CubicBezier(p0, p1, p2, p3, easedT);

                selectedObject.transform.position = pos;

                var kf = new AnimationKeyframe
                {
                    position = pos,
                    rotation = selectedObject.transform.rotation,
                    time = currentTime,
                    action = "move",
                    easing = bezierEasing
                };

                keyframes.Add(kf);
                actionHistory.Push(kf);

                currentTime += step * duration;
                yield return null;
            }

            i += 3;
        }

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
            data.keyframes = new List<AnimationKeyframe>(keyframes);

        RefreshKeyframeList();

    }


    public void ShowStopPanel()
    {
        if (stopPanel != null)
            stopPanel.SetActive(true);
    }

    public void CloseStopPanel()
    {
        if (stopPanel != null)
            stopPanel.SetActive(false);
    }

    public void AddStopKeyframe()
    {
        if (selectedObject == null) return;

        float.TryParse(stopTimeInput.text, out float t);
        float.TryParse(stopDurationInput.text, out float dur);

        // Caută keyframe exact la timp
        AnimationKeyframe existing = keyframes.Find(k => Mathf.Approximately(k.time, t));

        if (existing != null)
        {
            // ✅ Actualizează keyframe-ul existent
            existing.action = "wait";
            existing.waitDuration = Mathf.Max(0.1f, dur);
        }
        else
        {
            // ✅ Creează keyframe nou
            AnimationKeyframe stopKf = new AnimationKeyframe
            {
                time = t,
                position = selectedObject.transform.position,
                rotation = selectedObject.transform.rotation,
                action = "wait",
                waitDuration = Mathf.Max(0.1f, dur)
            };
            keyframes.Add(stopKf);
        }

        keyframes.Sort((a, b) => a.time.CompareTo(b.time));
        RefreshKeyframeList();

        // Salvează în obiect
        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
            data.keyframes = new List<AnimationKeyframe>(keyframes);

        Debug.Log($"STOP salvat la t={t} cu durata {dur}");
        CloseStopPanel();
    }


    public void CloseJumpPanel()
    {
        if (jumpPanel != null)
            jumpPanel.SetActive(false);
    }

    public void AddJumpKeyframe()
    {
        if (selectedObject == null) return;

        float t = GetTimeFromInput();

        bool validHeight = float.TryParse(jumpHeightInput.text, out float height);
        bool validDistance = float.TryParse(jumpDistanceInput.text, out float distance);
        bool validDuration = float.TryParse(jumpDurationInput.text, out float duration);

        if (!validHeight || !validDistance || !validDuration)
        {
            return;
        }

        AnimationKeyframe kf = new AnimationKeyframe
        {
            position = selectedObject.transform.position,
            rotation = selectedObject.transform.rotation,
            time = t,
            action = "jump",
            jumpHeight = height,
            jumpDistance = distance,
            jumpDuration = duration
        };

        keyframes.Add(kf);
        keyframes.Sort((a, b) => a.time.CompareTo(b.time));
        RefreshKeyframeList();

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
        {
            data.keyframes = new List<AnimationKeyframe>(keyframes);
            Debug.Log($"Jump salvat la t={t} inaltimet={height} distanta={distance}, durata={duration}");
        }
        SaveAnimation();
        CloseJumpPanel();
    }


    IEnumerator RotateOverTime(Quaternion from, Quaternion to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            selectedObject.transform.rotation = Quaternion.Slerp(from, to, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        selectedObject.transform.rotation = to;
    }

    public void OnSpeedMultiplierChanged()
    {
        switch (speedMultiplierDropdown.value)
        {
            case 0:
                bezierSpeedMultiplier = 0.5f;
                break;
            case 1:
                bezierSpeedMultiplier = 1f;
                break;
            case 2:
                bezierSpeedMultiplier = 2f;
                break;
            case 3:
                bezierSpeedMultiplier = 3f;
                break;
            default:
                bezierSpeedMultiplier = 1f;
                break;
        }
    }


    public void OnBezierEasingChanged()
    {
        bezierEasing = (EasingType)bezierEasingDropdown.value;
    }

    public void ShowRotatePanel()
    {
        if (rotatePanel != null)
            rotatePanel.SetActive(true);
    }

    public void AddRotationKeyframe()
    {
        if (selectedObject == null) return;

        if (!float.TryParse(angleInputField.text, out float angle)) angle = 0f;
        if (!float.TryParse(rotationTimeInputField.text, out float t)) t = 0f;

        AnimationKeyframe kf = new AnimationKeyframe
        {
            position = selectedObject.transform.position, // sau orice dummy
            rotation = selectedObject.transform.rotation,
            time = t,
            action = "rotate",
            customRotation = angle,
            rotationAxis = Vector3.up
        };

        keyframes.Add(kf);
        actionHistory.Push(kf);

        keyframes.Sort((a, b) => a.time.CompareTo(b.time));
        RefreshKeyframeList();

        //Salvare keyframes
        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
            data.keyframes = new List<AnimationKeyframe>(keyframes);

        rotatePanel.SetActive(false);
    }



    public void ShowMovePanel()
    {
        movePanel.SetActive(true);
        foreach (Transform child in pointListContainer)
            Destroy(child.gameObject);
        //Pentru a nu vedea lista de la obiectul precedent
        bezierPoints.Clear();
    }


    public void CloseMove()
    {
        movePanel.SetActive(false);
        foreach (Transform child in pointListContainer)
            Destroy(child.gameObject);

        bezierPoints.Clear();

        Debug.Log("Am golit lista de puncte și UI-ul pentru movement.");
    }


    public void AddBezierPoint()
    {
        if (float.TryParse(inputX.text, out float x) &&
            float.TryParse(inputY.text, out float y) &&
            float.TryParse(inputZ.text, out float z))
        {
            Vector3 point = new Vector3(x, y, z);
            bezierPoints.Add(point);

            // Afișează în UI
            GameObject item = Instantiate(pointListItemPrefab, pointListContainer);
            Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(pointListContainer.GetComponent<RectTransform>());

            item.GetComponent<TextMeshProUGUI>().text = point.ToString();
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(pointListContainer.GetComponent<RectTransform>());
    }


    Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector3 point = uuu * p0;
        point += 3 * uu * t * p1;
        point += 3 * u * tt * p2;
        point += ttt * p3;

        return point;
    }

    public Vector3 LinearBezier(Vector3 p0, Vector3 p1, float t)
    {
        return Vector3.Lerp(p0, p1, t);
    }

    public Vector3 QuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        Vector3 a = Vector3.Lerp(p0, p1, t);
        Vector3 b = Vector3.Lerp(p1, p2, t);
        return Vector3.Lerp(a, b, t);
    }

    public Vector3 CubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector3 point = uuu * p0;
        point += 3 * uu * t * p1;
        point += 3 * u * tt * p2;
        point += ttt * p3;

        return point;
    }


    public void SaveBezierMovement()
    {
        if (selectedObject == null || bezierPoints.Count < 2)
        {
            Debug.LogWarning("Selectează un obiect și definește cel puțin 2 puncte.");
            return;
        }

        keyframes.Clear();
        selectedObject.transform.position = bezierPoints[0];
        if (trajectoryVisual != null)
        trajectoryVisual.ShowTrajectory();

        StartCoroutine(MoveAndSaveBezierKeyframes());
    }

    float ApplyEasing(float t, EasingType type)
    {
        switch (type)
        {
            case EasingType.EaseIn:
                return t * t;
            case EasingType.EaseOut:
                return 1 - Mathf.Pow(1 - t, 2);
            case EasingType.EaseInOut:
                return t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
            default:
                return t;
        }
    }


    IEnumerator MoveAndSaveBezierKeyframes()
    {
        if (selectedObject == null || bezierPoints.Count < 2)
        {
            Debug.LogWarning("Selectează un obiect și definește cel puțin 2 puncte.");
            yield break;
        }
        selectedObject.transform.position = bezierPoints[0];

        if (trajectoryVisual != null)
            trajectoryVisual.ShowTrajectory();

        float baseDuration = 2f;
        float currentTime = 0f;
        float step = 0.05f;

        int count = bezierPoints.Count;

        for (int i = 0; i < count - 1;)
        {
            if (i + 3 < count)
            {
                Vector3 p0 = bezierPoints[i];
                Vector3 p1 = bezierPoints[i + 1];
                Vector3 p2 = bezierPoints[i + 2];
                Vector3 p3 = bezierPoints[i + 3];

                float duration = baseDuration / bezierSpeedMultiplier;

                for (float t = 0; t < 1f; t += step)
                {
                    float easedT = ApplyEasing(t, bezierEasing);
                    Vector3 pos = CubicBezier(p0, p1, p2, p3, easedT);

                    selectedObject.transform.position = pos;

                
                    var newKf = new AnimationKeyframe {
                        position = pos,
                        rotation = selectedObject.transform.rotation,
                        time = currentTime,
                        action = "move",
                        easing = bezierEasing
                    };
                    keyframes.Add(newKf);
                    actionHistory.Push(newKf);


                    currentTime += step * duration;
                    yield return null;
                }

                selectedObject.transform.position = p3;
                i += 3;
            }
            else if (i + 2 < count)
            {
                Vector3 p0 = bezierPoints[i];
                Vector3 p1 = bezierPoints[i + 1];
                Vector3 p2 = bezierPoints[i + 2];

                float duration = baseDuration / bezierSpeedMultiplier;

                for (float t = 0; t < 1f; t += step)
                {
                    float easedT = ApplyEasing(t, bezierEasing);
                    Vector3 pos = QuadraticBezier(p0, p1, p2, easedT);

                    selectedObject.transform.position = pos;

                    var newKf = new AnimationKeyframe {
                        position = pos,
                        rotation = selectedObject.transform.rotation,
                        time = currentTime,
                        action = "move",
                        easing = bezierEasing
                    };
                    keyframes.Add(newKf);
                    actionHistory.Push(newKf);


                    currentTime += step * duration;
                    yield return null;
                }

                selectedObject.transform.position = p2;
                i += 2;
            }
            else
            {
                Vector3 p0 = bezierPoints[i];
                Vector3 p1 = bezierPoints[i + 1];

                float duration = baseDuration / bezierSpeedMultiplier;

                for (float t = 0; t < 1f; t += step)
                {
                    float easedT = ApplyEasing(t, bezierEasing);
                    Vector3 pos = LinearBezier(p0, p1, easedT);

                    selectedObject.transform.position = pos;

                    var newKf = new AnimationKeyframe {
                        position = pos,
                        rotation = selectedObject.transform.rotation,
                        time = currentTime,
                        action = "move",
                        easing = bezierEasing
                    };
                    keyframes.Add(newKf);
                    actionHistory.Push(newKf);


                    currentTime += step * duration;
                    yield return null;
                }

                selectedObject.transform.position = p1;
                i += 1;
            }
        }

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
        {
            data.keyframes = new List<AnimationKeyframe>(keyframes);
            Debug.Log("Bezier cu easing si viteza salvat.");
        }
    }


IEnumerator MoveOnBezierCurve()
{
    float duration = 2f;
    int count = bezierPoints.Count;

    if (count < 2)
        yield break;
    for (int i = 0; i < count - 1;)
    {
        float t = 0f;

        if (i + 3 < count)
        {
            Vector3 p0 = bezierPoints[i];
            Vector3 p1 = bezierPoints[i + 1];
            Vector3 p2 = bezierPoints[i + 2];
            Vector3 p3 = bezierPoints[i + 3];

            while (t < 1f)
            {
                selectedObject.transform.position = CubicBezier(p0, p1, p2, p3, t);
                t += Time.deltaTime / duration;
                yield return null;
            }

            selectedObject.transform.position = p3;
            i += 3;
        }
        else if (i + 2 < count)
        {
            Vector3 p0 = bezierPoints[i];
            Vector3 p1 = bezierPoints[i + 1];
            Vector3 p2 = bezierPoints[i + 2];

            while (t < 1f)
            {
                selectedObject.transform.position = QuadraticBezier(p0, p1, p2, t);
                t += Time.deltaTime / duration;
                yield return null;
            }

            selectedObject.transform.position = p2;
            i += 2;
        }
        else
        {
            Vector3 p0 = bezierPoints[i];
            Vector3 p1 = bezierPoints[i + 1];

            while (t < 1f)
            {
                selectedObject.transform.position = LinearBezier(p0, p1, t);
                t += Time.deltaTime / duration;
                yield return null;
            }

            selectedObject.transform.position = p1;
            i += 1;
        }
    }
    AnimationKeyframe kf = new AnimationKeyframe
    {
        position = selectedObject.transform.position,
        rotation = selectedObject.transform.rotation,
        time = maxTime,
        action = "move"
    };

    keyframes.Add(kf);
    actionHistory.Push(kf);

    keyframes.Sort((a, b) => a.time.CompareTo(b.time));

    trajectoryVisual.HideTrajectory();
}



    float GetTimeFromInput()
    {
        if (float.TryParse(timeInputField.text, out float result))
            return Mathf.Clamp(result, 0f, maxTime);
        Debug.LogWarning("Invalid time input.");
        return 0f;
    }

    public void RefreshKeyframeList()
    {
        if (suppressKeyframeUI)
        {
            return;
        }

        Debug.Log("Regenerez lista de keyframeuri");

        foreach (Transform child in keyframeListContainer)
            Destroy(child.gameObject);

        foreach (var kf in keyframes)
        {
            GameObject item = Instantiate(keyframeItemPrefab, keyframeListContainer);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(pointListContainer.GetComponent<RectTransform>());

            string label = $"Time: {kf.time:F2}";
            if (!string.IsNullOrEmpty(kf.action) && kf.action != "none")
                label += $"  [{kf.action.ToUpper()}]";
            item.GetComponent<TextMeshProUGUI>().text = label;
        }
    }


    public void SaveAnimation()
    {
        if (selectedObject == null) return;

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
        {
            data.keyframes = new List<AnimationKeyframe>(keyframes);
            Debug.Log("Animatie salvata pentru obiectul: " + selectedObject.name);
        }
        // În SaveAnimation
        foreach (var kf in keyframes)
        {
            if (kf.action == "jump")
                Debug.Log($"Jump salvat la t={kf.time} inaltime={kf.jumpHeight} distanta={kf.jumpDistance} durata={kf.jumpDuration}");
        }
        data.animationSound = chosenSound;

    }

    public void ShowEditor(GameObject target)
    {
        selectedObject = target;
        keyframes.Clear();

        var data = target.GetComponent<AnimatedObjectData>();
        if (data != null && data.keyframes != null && data.keyframes.Count > 0)
        {
            keyframes = new List<AnimationKeyframe>(data.keyframes);
        }
        else
        {
            if (keyframes == null)
                keyframes = new List<AnimationKeyframe>();
        }

        suppressKeyframeUI = false;
        animationPanel.SetActive(true);

        foreach (Transform child in keyframeListContainer)
            Destroy(child.gameObject);

        RefreshKeyframeList();
    }


    public void AddKeyframe()
    {
        if (selectedObject == null) return;

        float t = GetTimeFromInput();

        AnimationKeyframe kf = new AnimationKeyframe
        {
            position = selectedObject.transform.position,
            rotation = selectedObject.transform.rotation,
            time = t,
            action = "none"
        };

        keyframes.Add(kf);
        actionHistory.Push(kf);

        keyframes.Sort((a, b) => a.time.CompareTo(b.time));

        RefreshKeyframeList();
    }

    public void ClearLastKeyframe()
    {
        if (keyframes.Count > 0)
        {
            keyframes.RemoveAt(keyframes.Count - 1);
            RefreshKeyframeList();
            Debug.Log("Ultimul keyframe a fost sters");
        }
        else
        {
            Debug.Log("Nu exista keyframe-uri");
        }
    }

    public void UndoLastAction()
    {
        if (actionHistory.Count == 0)
        {
            return;
        }

        AnimationKeyframe last = actionHistory.Pop();
        string lastAction = last.action;

        if (lastAction == "move")
        {
            while (keyframes.Count > 0 && keyframes[keyframes.Count - 1].action == "move")
            {
                var removed = keyframes[keyframes.Count - 1];
                keyframes.RemoveAt(keyframes.Count - 1);
                if (actionHistory.Count > 0 && actionHistory.Peek() == removed)
                    actionHistory.Pop();
            }

            Debug.Log("Segment Bezier anulat.");
        }
        else
        {
            keyframes.Remove(last);
            Debug.Log($"Actiune {lastAction} anulata.");
        }

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
            data.keyframes = new List<AnimationKeyframe>(keyframes);

        RefreshKeyframeList();
    }



public void PlayAnimation()
{
   if (selectedObject == null) return;

    var data = selectedObject.GetComponent<AnimatedObjectData>();
    if (data != null && data.keyframes != null && data.keyframes.Count > 0)
    {
        keyframes = new List<AnimationKeyframe>(data.keyframes);
    }
    else
    {
        Debug.Log("Nu exista keyframes in AnimatedObjectData");
    }

    if (keyframes == null || keyframes.Count < 2)
    {
        Debug.LogWarning("Nu exista suficiente keyframes");
        return;
    }

    List<AnimationKeyframe> objectKeyframes = new List<AnimationKeyframe>(data.keyframes);
    objectKeyframes.Sort((a, b) => a.time.CompareTo(b.time));

        foreach (var kf in objectKeyframes)
    {
        if (kf.action == "jump")
            Debug.Log($"Jump la t={kf.time} inaltime={kf.jumpHeight} distanta={kf.jumpDistance} durata={kf.jumpDuration}");
    }

    for (int i = 1; i < objectKeyframes.Count; i++)
    {
        var prev = objectKeyframes[i - 1];
        var current = objectKeyframes[i];

        if (current.action == "rotate" && Mathf.Abs(current.customRotation) > 0.01f)
        {
            current.rotation = prev.rotation * Quaternion.AngleAxis(current.customRotation, current.rotationAxis);
        }
        else
        {
            current.rotation = prev.rotation;
        }
    }

    if (trajectoryVisual != null)
        trajectoryVisual.HideTrajectory();

    float playRotationAngle = 0f;
    if (angleInputField != null && float.TryParse(angleInputField.text, out float userAngle))
    {
        playRotationAngle = userAngle;
    }
    else
    {
        Debug.LogWarning("Valoare invalida pentru rotatie");
    }

    Quaternion delta = Quaternion.AngleAxis(playRotationAngle, Vector3.up);
    selectedObject.transform.rotation *= delta;

    // Lansează animația doar pentru obiectul selectat
    StartCoroutine(AnimateMovementWithExternalRotations(selectedObject, objectKeyframes));
}

    IEnumerator AnimateMovementWithExternalRotations(GameObject obj, List<AnimationKeyframe> objectKeyframes)
    {
        int i = 1;
        List<AnimationKeyframe> animKeyframes = new List<AnimationKeyframe>(objectKeyframes);
        animKeyframes.Sort((a, b) => a.time.CompareTo(b.time));
        
        while (i < animKeyframes.Count)
        {
            AnimationKeyframe prev = animKeyframes[i - 1];
            AnimationKeyframe next = animKeyframes[i];


            float duration = next.time - prev.time;
            if (duration <= 0f)
            {
                i++;
                continue;
            }

            float elapsed = 0f;
            Vector3 startPos = prev.position;
            Vector3 endPos = next.position;
            
            if (!string.IsNullOrEmpty(prev.action) && prev.action == "wait" && prev.waitDuration > 0f)
            {
                // Îngheață pe poziția reală la începutul stopului
                Vector3 freezePosition = prev.position;
                Quaternion freezeRotation = prev.rotation;

                // Actualizează keyframe-ul să rețină asta (ca să fie stabil la următorul Play)
                prev.position = freezePosition;
                prev.rotation = freezeRotation;

                Debug.Log($"STOP la t={prev.time}, durata={prev.waitDuration}, pos={freezePosition}");

                Rigidbody rb = selectedObject.GetComponent<Rigidbody>();
                bool hadPhysics = false;
                if (rb != null)
                {
                    hadPhysics = !rb.isKinematic;
                    rb.isKinematic = true;
                }

                float wait = 0f;
                while (wait < prev.waitDuration)
                {
                    selectedObject.transform.position = freezePosition;
                    selectedObject.transform.rotation = freezeRotation;
                    wait += Time.deltaTime;
                    yield return null;
                }

                if (rb != null && hadPhysics)
                {
                    rb.isKinematic = false;
                }

                i++;
                continue;
            }


        if (prev.action == "reverse")
            {
                float reverseDuration = prev.waitDuration; 
                float reverseElapsed = 0f; 
                Vector3 start = prev.position; 
                Vector3 end = next.position; 
                
                while (reverseElapsed < reverseDuration) 
                { 
                    float t = reverseElapsed / reverseDuration; 
                    selectedObject.transform.position = Vector3.Lerp(end, start, t); 
                    reverseElapsed += Time.deltaTime; 
                    yield return null; 
                } 
                selectedObject.transform.position = start; 
                i += 2; 
                continue;
            }

        if (!string.IsNullOrEmpty(next.action) && next.action == "jump")
            {
                if ((next.position - prev.position).magnitude < 0.01f)
                {
                    next.position += selectedObject.transform.forward * 0.1f;
                    Debug.Log($"Pozitia corectată pentru jump la t={next.time}, nouă poziție: {next.position}");
                }

                yield return StartCoroutine(JumpRoutine(selectedObject, next));
                i++;
                continue;
            }


            bool shouldRotate = !string.IsNullOrEmpty(next.action) && next.action == "rotate" && Mathf.Abs(next.customRotation) > 0.01f;
            bool isPureRotation = shouldRotate && prev.position == next.position;

            if (shouldRotate)
            {
                Quaternion fromRot = prev.rotation;
                Quaternion toRot = fromRot * Quaternion.AngleAxis(next.customRotation, next.rotationAxis);

                if (isPureRotation)
                {
                    // Daca pozitiile sunt identice rotesc pe loc
                    yield return StartCoroutine(RotateOverTime(fromRot, toRot, duration));
                    selectedObject.transform.rotation = toRot;
                }
                else
                {
                    // Daca se misca in acelasi timp, rotesc in paralel
                    StartCoroutine(RotateOverTime(fromRot, toRot, duration));
                }
            }


            if (!isPureRotation)
            {
                while (elapsed < duration)
                {
                    float t = elapsed / duration;
                    selectedObject.transform.position = Vector3.Lerp(startPos, endPos, t);
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                selectedObject.transform.position = endPos;
            }
            else
            {
                yield return new WaitForSeconds(duration);
            }

            i++;
        }
    }

    public void ShowJumpPanel()
    {
        if (jumpPanel != null)
            jumpPanel.SetActive(true);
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



    public void CloseEditor()
    {
        animationPanel.SetActive(false);
    }

    public AudioClip chosenSound;

    public void SetAnimationSound(AudioClip clip)
    {
        chosenSound = clip;
    }


    public void ToggleSound()
    {
        if (selectedObject == null) return;

        AudioSource audio = selectedObject.GetComponent<AudioSource>();
        if (audio != null)
        {
            audio.enabled = !audio.enabled;
            
        }
    }

    public void RemoveSoundFromObject()
    {
        if (selectedObject == null) return;

        AudioSource audio = selectedObject.GetComponent<AudioSource>();
        if (audio != null)
        {
            audio.Stop();
            audio.clip = null;
            audio.enabled = false;
        }

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
            data.animationSound = null;
    }


    public void AddSoundToObject()
    {
        if (selectedObject == null)
        {
            Debug.LogWarning("Nu exista obiect selectat pentru sunet");
            return;
        }

        if (defaultClip == null)
        {
            Debug.LogWarning("Nu exista default sound clip");
            return;
        }

        AudioSource audio = selectedObject.GetComponent<AudioSource>();
        if (audio == null)
        {
            audio = selectedObject.AddComponent<AudioSource>();
        }

        audio.clip = defaultClip;
        audio.playOnAwake = false;
        audio.enabled = true;

        var data = selectedObject.GetComponent<AnimatedObjectData>();
        if (data != null)
        {
            data.animationSound = defaultClip;
        }
    }

}

public enum EasingType {
    Linear,
    EaseIn,
    EaseOut,
    EaseInOut,
    CustomCurve
}

[System.Serializable]
public class AnimationKeyframe {
    public float time;
    public Vector3 position;
    public Quaternion rotation;
    public string action = "none";
    public float customRotation = 0f;
    public Vector3 rotationAxis = Vector3.up;
    public EasingType easing = EasingType.Linear;

    public float jumpHeight = 1f;
    public float jumpDistance = 0f;
    public float jumpDuration = 0.5f;
    public float waitDuration = 0f;

}