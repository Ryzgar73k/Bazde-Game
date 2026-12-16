using UnityEngine;

/// <summary>World XZ centre lines. Ignore vertical motion, moving props and individual zigzag steps.</summary>
public sealed class CourseCameraRoute
{
    readonly Vector2[][] paths;
    readonly PressureButton[] buttons;
    int lastPath = -1;
    int lastSegment = -1;

    /// <summary>
    /// Level 10 ve 11 labirentlerinde otomatik takip kamerası doğru yolu belli
    /// etmemesi için kapalıdır; oyuncu kamerayı yalnızca elle yönlendirir.
    /// </summary>
    public bool AutoGuidanceEnabled { get; }

    static Vector2[] Line(params Vector2[] turns) => turns;

    public CourseCameraRoute(string scene, PressureButton[] switches)
    {
        buttons = switches ?? System.Array.Empty<PressureButton>();
        AutoGuidanceEnabled = scene != "Level10" && scene != "Level11";
        Vector2 start = new(0,-2);
        // Points are in travel order. The maze spurs start at their shared junction.
        paths = scene switch
        {
            "Tutorial" => new[] { Line(start, new(0, 88)) },
            "Level1" => new[] { Line(start,new(0,59.4f),new(-3.8f,63.8f),new(-9.4f,65.2f),
                new(-14.8f,63.6f),new(-16.8f,58.6f),new(-16.8f,-6.2f)) },
            "Level2" => new[] { Line(start,new(0,37.6f),new(65.4f,37.6f),new(65.4f,73.6f)) },
            "Level3" => new[] { Line(start,new(0,145),new(3,160.2f),new(0,167.6f),new(0,213)) },
            "Level4" => new[] { Line(start,new(0,48),new(50,48),new(50,98.5f),new(-1,98.5f),new(-1,127.5f)) },
            "Level5" => new[] { Line(start,new(0,43.2f),new(37.5f,43.2f),new(39.5f,49),
                new(39.5f,66.8f),new(1.5f,66.8f),new(1.5f,82.6f),new(51.6f,82.6f),
                new(51.6f,98),new(37.5f,98),new(34,101),new(34,109.8f)) },
            "Level6" => new[] { Line(start,new(0,25.4f),new(14.4f,25.4f),new(14.4f,40.6f),
                new(-27,40.6f),new(-27,89.6f),new(22.8f,89.6f),new(22.8f,104.8f),
                new(36.8f,104.8f),new(36.8f,120)) },
            "Level7" => new[] { Line(start,new(0,34.6f),new(-35.6f,34.6f),new(-35.6f,83.6f),
                new(5.2f,83.6f),new(5.2f,132)) },
            "Level8" => new[] { Line(start,new(0,43.2f),new(40.8f,43.2f),new(40.8f,96),
                new(-16.2f,96),new(-16.2f,150.6f)) },
            "Level9" => new[] { Line(start,new(0,47.4f),new(-52,47.4f),new(-52,108.8f),
                new(14.8f,108.8f),new(14.8f,179)) },
            "Level10" => new[] {
                Line(start,new(0,22),new(23.6f,22),new(23.6f,86),new(-8,86),new(-8,102.8f)),
                Line(new(0,22),new(-23.6f,22),new(-23.6f,42.6f)),
                Line(new(0,22),new(0,55.6f),new(-8,55.6f)) },
            "Level11" => new[] {
                Line(start,new(0,22),new(-32.4f,22),new(-32.4f,143.4f)),
                Line(new(0,22),new(33.8f,22),new(33.8f,36.2f)),
                Line(new(0,22),new(0,54)),
                Line(new(-32.4f,61.6f),new(-54.2f,61.6f)),
                Line(new(-32.4f,61.6f),new(-14.2f,61.6f)) },
            "Level12" => new[] { Line(start,new(0,40),new(41.2f,40),new(41.2f,86.4f),
                new(-6,86.4f),new(-6,170.4f)) },
            _ => System.Array.Empty<Vector2[]>()
        };
    }

    public void Reset() { lastPath = lastSegment = -1; }

    public bool TryHeading(Vector3 position, out float yaw)
    {
        yaw = 0;
        var p = new Vector2(position.x,position.z);
        float best = float.PositiveInfinity;
        int path = -1, segment = -1;
        Vector2 nearest = default;
        for (int k = 0; k < paths.Length; k++)
        {
            var points = paths[k];
            for (int i = 0; i < points.Length-1; i++)
            {
                var delta = points[i+1]-points[i];
                var t = Mathf.Clamp01(Vector2.Dot(p-points[i],delta)/delta.sqrMagnitude);
                var q = points[i]+delta*t;
                float score = (p-q).sqrMagnitude;
                // A metre of hysteresis prevents bouncing between close lanes.
                if (lastPath == k && lastSegment == i) score -= 1f;
                if (score >= best) continue;
                best = score;
                nearest = q;
                path = k;
                segment = i;
            }
        }
        if (path < 0 || best > 100f) return false;
        lastPath = path;
        lastSegment = segment;
        var line = paths[path];
        var end = line[segment+1];
        var forward = (end-line[segment]).normalized;
        float remaining = Vector2.Distance(end,nearest);
        // A small heading correction stops a held forward stick from drifting
        // off a narrow exit after a bend. Leave optional side platforms alone.
        var toLine = nearest-p;
        float cross = forward.y*toLine.x-forward.x*toLine.y;
        float correction = Mathf.Clamp(cross*10f,-14f,14f)
            * Mathf.InverseLerp(5f,2.5f,Mathf.Abs(cross));
        yaw = Heading(forward) + correction;
        if (segment+2 < line.Length)
        {
            var next = (line[segment+2]-end).normalized;
            float turn = Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.3f,.45f,remaining));
            yaw = Mathf.LerpAngle(yaw,Heading(next),turn);
        }

        // Frame a closed bridge's side switch without spinning around on activation.
        foreach (var button in buttons)
        {
            if (!button || !button.isActiveAndEnabled) continue;
            var b = button.transform.position;
            var offset = new Vector2(b.x,b.z)-nearest;
            float along = Vector2.Dot(offset,forward);
            float lateral = forward.y*offset.x-forward.x*offset.y;
            if (Mathf.Abs(lateral)<3 || Mathf.Abs(lateral)>10 || along < -2 || along > 7) continue;
            bool open = button.IsPressed;
            foreach (var bridge in button.targets)
                if (bridge && bridge.IsActivated) { open = true; break; }
            float side = Mathf.Sign(lateral);
            float amount = open ? -Mathf.InverseLerp(0,5,-cross*side)
                : Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,0,Mathf.Abs(along)));
            yaw += side*55f*amount;
        }
        return true;
    }

    static float Heading(Vector2 direction) => Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg;
}
