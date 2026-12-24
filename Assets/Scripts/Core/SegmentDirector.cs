using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deterministic, seeded segment selection. Uses shuffled weighted bags,
/// avoids immediate repeats, caps hazard streaks with recovery segments,
/// and restricts selection to recovery segments during a SENTINEL encounter.
/// </summary>
public class SegmentDirector
{
    private readonly SegmentConfig[] configs;
    private readonly System.Random random;
    private readonly List<SegmentConfig> bag = new List<SegmentConfig>();
    private SegmentConfig lastPicked;
    private int hazardStreak;
    private bool encounterActive;

    public bool EncounterActive => encounterActive;

    public SegmentDirector(SegmentConfig[] configs, int seed)
    {
        this.configs = configs ?? Array.Empty<SegmentConfig>();
        random = new System.Random(seed);
    }

    public void RefreshBags()
    {
        bag.Clear();
    }

    public void SetEncounterActive(bool active)
    {
        encounterActive = active;
        bag.Clear();
    }

    public SegmentConfig NextSegment(float distance, int sentinelTier)
    {
        List<SegmentConfig> eligible = GetEligible(distance, sentinelTier);
        if (eligible.Count == 0)
            return null;

        SegmentConfig next = null;

        if (encounterActive)
        {
            next = PickFrom(eligible, recoveryOnly: true) ?? PickFrom(eligible, recoveryOnly: false);
        }
        else if (hazardStreak >= 3)
        {
            next = PickFrom(eligible, recoveryOnly: true);
        }

        if (next == null)
            next = DrawFromBag(eligible);

        if (next == null)
            next = eligible[random.Next(eligible.Count)];

        // Hard anti-repeat guard when an alternative exists.
        if (next == lastPicked && eligible.Count > 1)
        {
            foreach (SegmentConfig candidate in eligible)
            {
                if (candidate != lastPicked)
                {
                    next = candidate;
                    bag.Remove(candidate);
                    break;
                }
            }
        }

        lastPicked = next;
        if (next.isRecoverySegment)
            hazardStreak = 0;
        else if (next.isHazardSegment)
            hazardStreak++;
        else
            hazardStreak = 0;

        return next;
    }

    private SegmentConfig DrawFromBag(List<SegmentConfig> eligible)
    {
        bag.RemoveAll(config => !eligible.Contains(config));
        if (bag.Count == 0)
            RefillBag(eligible);

        for (int i = 0; i < bag.Count; i++)
        {
            if (bag[i] != lastPicked || eligible.Count == 1)
            {
                SegmentConfig picked = bag[i];
                bag.RemoveAt(i);
                return picked;
            }
        }

        if (bag.Count > 0)
        {
            SegmentConfig picked = bag[0];
            bag.RemoveAt(0);
            return picked;
        }

        return null;
    }

    private SegmentConfig PickFrom(List<SegmentConfig> eligible, bool recoveryOnly)
    {
        var matches = new List<SegmentConfig>();
        foreach (SegmentConfig config in eligible)
        {
            if (recoveryOnly && !config.isRecoverySegment) continue;
            if (config == lastPicked && eligible.Count > 1) continue;
            matches.Add(config);
        }

        if (matches.Count == 0)
            return null;

        SegmentConfig picked = matches[random.Next(matches.Count)];
        bag.Remove(picked);
        return picked;
    }

    private void RefillBag(List<SegmentConfig> eligible)
    {
        bag.Clear();
        foreach (SegmentConfig config in eligible)
        {
            int copies = Mathf.Clamp(Mathf.CeilToInt(config.spawnWeight / 20f), 1, 5);
            for (int i = 0; i < copies; i++)
                bag.Add(config);
        }

        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (bag[i], bag[j]) = (bag[j], bag[i]);
        }
    }

    private List<SegmentConfig> GetEligible(float distance, int sentinelTier)
    {
        var eligible = new List<SegmentConfig>();
        foreach (SegmentConfig config in configs)
        {
            if (config == null || config.segmentPrefab == null) continue;
            if (distance < config.minDistance) continue;
            if (sentinelTier < config.minSentinelTier) continue;
            eligible.Add(config);
        }
        return eligible;
    }
}
