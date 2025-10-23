using System.Collections.Generic;
using UnityEngine;

public class BezierTrajectoryVisual : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public AnimationEditor editor;
    public int resolution = 50;

    public void ShowTrajectory()
    {
        if (editor == null || editor.bezierPoints.Count < 2) return;

        List<Vector3> points = editor.bezierPoints;
        List<Vector3> curvePoints = new List<Vector3>();

        for (int i = 0; i < points.Count - 1;)
        {
            if (i + 3 < points.Count)
            {
                for (int j = 0; j <= resolution; j++)
                {
                    float t = j / (float)resolution;
                    curvePoints.Add(editor.CubicBezier(points[i], points[i + 1], points[i + 2], points[i + 3], t));
                }
                i += 3;
            }
            else if (i + 2 < points.Count)
            {
                for (int j = 0; j <= resolution; j++)
                {
                    float t = j / (float)resolution;
                    curvePoints.Add(editor.QuadraticBezier(points[i], points[i + 1], points[i + 2], t));
                }
                i += 2;
            }
            else
            {
                for (int j = 0; j <= resolution; j++)
                {
                    float t = j / (float)resolution;
                    curvePoints.Add(Vector3.Lerp(points[i], points[i + 1], t));
                }
                i += 1;
            }
        }

        lineRenderer.positionCount = curvePoints.Count;
        lineRenderer.SetPositions(curvePoints.ToArray());
        lineRenderer.enabled = true;
    }

    public void HideTrajectory()
    {
        lineRenderer.enabled = false;
    }
}

