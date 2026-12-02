using System;
using UnityEngine;

public sealed class WorkspaceAmbientAnimation : MonoBehaviour
{
    private const double Delay = 5.0;
    private const double Duration = 3.0;
    private const double Cooldown = 3.0;

    private Action<float> applyPose;
    private double startedAt;
    private bool wasAnimating;

    public void PlayLoop(Action<float> apply)
    {
        applyPose = apply;
        startedAt = Time.timeAsDouble;
        wasAnimating = false;
        applyPose(0f);
    }

    private void Update()
    {
        if (applyPose == null)
            return;

        double cycleTime = (Time.timeAsDouble - startedAt) % (Delay + Duration + Cooldown);
        bool animating = cycleTime >= Delay && cycleTime < Delay + Duration;
        if (animating)
            applyPose((float)((cycleTime - Delay) / Duration));
        else if (wasAnimating)
            applyPose(1f);

        wasAnimating = animating;
    }
}
