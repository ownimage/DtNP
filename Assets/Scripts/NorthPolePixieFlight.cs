using UnityEngine;

// Host flight is sampled by NorthPolePixies; client presentation never spawns dust or moves AI.
public sealed class NorthPolePixieFlight : MonoBehaviour, INorthPoleLocalUI
{
    Transform leftWing, rightWing;
    bool replica, receivedPose;
    Vector3 fromPosition, position, fromScale, scale;
    Quaternion fromRotation, rotation;
    float received;
    internal void ApplyReplicaPose(Vector3 nextPosition, Quaternion nextRotation, Vector3 nextScale)
    {
        replica = true;
        enabled = true;
        fromPosition = transform.localPosition; fromRotation = transform.localRotation; fromScale = transform.localScale;
        position = nextPosition; rotation = nextRotation; scale = nextScale; received = Time.unscaledTime;
        if (!receivedPose)
        {
            transform.localPosition = position; transform.localRotation = rotation; transform.localScale = scale;
            fromPosition = position; fromRotation = rotation; fromScale = scale;
        }
        receivedPose = true;
    }
    void LateUpdate() => Present(Time.unscaledTime, Time.unscaledDeltaTime);
    internal void Present(float now, float frameSeconds)
    {
        if (!replica || !receivedPose || NorthPoleMatch.Finished) return;
        float fraction = NorthPoleWorldSync.InterpolationFraction(now - received, frameSeconds);
        transform.localPosition = Vector3.Lerp(fromPosition, position, fraction);
        transform.localRotation = Quaternion.Slerp(fromRotation, rotation, fraction);
        transform.localScale = Vector3.Lerp(fromScale, scale, fraction);
        Sample(now);
    }
    public void Sample(float seconds)
    {
        if (leftWing == null || rightWing == null)
        {
            var model = transform.Find("Model");
            if (model == null) return;
            leftWing = model.Find("LeftWing"); rightWing = model.Find("RightWing");
            if (leftWing == null || rightWing == null) return;
        }
        float beat = Mathf.Sin(seconds * Mathf.PI * 2 * 3.5f);
        leftWing.localRotation = Quaternion.Euler(0, 30 * beat, -5 * beat);
        rightWing.localRotation = Quaternion.Euler(0, -30 * beat, 5 * beat);
    }
}
