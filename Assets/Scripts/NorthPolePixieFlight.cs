using UnityEngine;

// Explicit sampling lets the isolated viewer freeze the complete pose while its camera moves.
public sealed class NorthPolePixieFlight : MonoBehaviour
{
    public void Sample(float seconds)
    {
        var model = transform.Find("Model");
        if (model == null) return;
        float beat = Mathf.Sin(seconds * Mathf.PI * 2 * 3.5f);
        model.Find("LeftWing").localRotation = Quaternion.Euler(0, 30 * beat, -5 * beat);
        model.Find("RightWing").localRotation = Quaternion.Euler(0, -30 * beat, 5 * beat);
    }
}
