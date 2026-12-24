using System.Collections.Generic;
using UnityEngine;

public enum TimeScaleChannel
{
    Pause,
    Terminal,
    Exfil,
    HitStop,
    TimeSlow
}

/// <summary>
/// Single owner for Time.timeScale / fixedDeltaTime. Pause wins; otherwise the
/// lowest active nonzero request wins. Releasing one channel never clears another.
/// </summary>
public class TimeScaleManager : MonoBehaviour
{
    public static TimeScaleManager Instance { get; private set; }

    private readonly Dictionary<TimeScaleChannel, float> requests = new Dictionary<TimeScaleChannel, float>();
    private float baseFixedDeltaTime;
    private bool hasBaseFixedDeltaTime;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (!hasBaseFixedDeltaTime)
        {
            baseFixedDeltaTime = Time.fixedDeltaTime;
            hasBaseFixedDeltaTime = true;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            requests.Clear();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = BaseFixedDeltaTime;
        }
    }

    public static TimeScaleManager EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        var go = new GameObject("TimeScaleManager");
        return go.AddComponent<TimeScaleManager>();
    }

    public float BaseFixedDeltaTime => hasBaseFixedDeltaTime ? baseFixedDeltaTime : 0.02f;
    public float CurrentScale => Time.timeScale;
    public bool HasRequest(TimeScaleChannel channel) => requests.ContainsKey(channel);

    public void Request(TimeScaleChannel channel, float scale)
    {
        if (!hasBaseFixedDeltaTime)
        {
            baseFixedDeltaTime = Time.fixedDeltaTime;
            hasBaseFixedDeltaTime = true;
        }

        requests[channel] = Mathf.Max(0f, scale);
        ApplyResolvedScale();
    }

    public void Release(TimeScaleChannel channel)
    {
        requests.Remove(channel);
        ApplyResolvedScale();
    }

    public void ClearAll()
    {
        requests.Clear();
        ApplyResolvedScale();
    }

    public void ResetToBaseline()
    {
        ClearAll();
    }

    private void ApplyResolvedScale()
    {
        float resolved = 1f;
        if (requests.TryGetValue(TimeScaleChannel.Pause, out float pauseScale))
        {
            resolved = pauseScale;
        }
        else
        {
            float lowest = float.MaxValue;
            foreach (KeyValuePair<TimeScaleChannel, float> request in requests)
            {
                if (request.Value > 0f && request.Value < lowest)
                    lowest = request.Value;
            }
            if (lowest != float.MaxValue)
                resolved = lowest;
            else if (requests.Count > 0)
                resolved = 0f;
        }

        Time.timeScale = resolved;
        Time.fixedDeltaTime = BaseFixedDeltaTime * resolved;
    }
}
