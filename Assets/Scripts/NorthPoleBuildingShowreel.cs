using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// The preview owns its construction and production clocks. The live economy stays paused.
internal sealed class NorthPoleBuildingShowreel
{
    const float DeliverySeconds = 6;
    const float OperationSeconds = 8;
    const float OutputDistance = 4.9f;
    const float ClearDistance = 3.2f;
    readonly Transform stage;
    readonly GameObject prefab;
    readonly GameObject snowmanPrefab;
    readonly float buildSeconds;
    readonly List<Transform> departing = new List<Transform>();
    GameObject run;
    BuildingEmergence emergence;
    CoalMineWheel wheel;
    SnowmanFactoryMachine factory;
    Transform snowman;
    float buildTime, productionTime;

    public Bounds Bounds { get; }

    public NorthPoleBuildingShowreel(GameObject prefab, Transform stage)
    {
        this.prefab = prefab;
        this.stage = stage;
        bool isPress = prefab.TryGetComponent<SnowmanFactoryMachine>(out _);
        buildSeconds = isPress ? DarkElfIndustry.BuildPressSeconds : DarkElfIndustry.BuildMineSeconds;
        if (isPress) snowmanPrefab = Resources.Load<GameObject>("Enemies/TopHatSnowman");
        Transform model = CreateModel();
        var bounds = new Bounds(model.position, Vector3.zero);
        foreach (var renderer in model.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        if (isPress)
            bounds.Encapsulate(stage.TransformPoint(Vector3.back * (OutputDistance + ClearDistance) + Vector3.up * 2.5f));
        Bounds = bounds;
    }

    Transform CreateModel()
    {
        Hide();
        run = new GameObject(prefab.name + " demonstration");
        run.transform.SetParent(stage, false);
        var model = Object.Instantiate(prefab, run.transform, false);
        wheel = model.GetComponentInChildren<CoalMineWheel>();
        factory = model.GetComponent<SnowmanFactoryMachine>();
        return model.transform;
    }

    public void Hide()
    {
        if (run == null) return;
        run.SetActive(false);
        Object.Destroy(run);
        run = null;
        departing.Clear();
    }

    public void RestorePortrait() => CreateModel();

    public void Restart()
    {
        Transform model = CreateModel();
        emergence = run.AddComponent<BuildingEmergence>();
        emergence.Begin(model, useUnscaledTime: true);
        buildTime = 0;
        productionTime = 0;
        snowman = null;
    }

    public void Advance(float seconds)
    {
        float dt = Mathf.Clamp(seconds, 0, .1f);
        if (!emergence.Complete)
        {
            buildTime += dt;
            emergence.Reveal(buildTime / buildSeconds);
            return;
        }

        if (wheel != null) wheel.Rotate(dt);
        if (factory == null || snowmanPrefab == null) return;

        for (int i = departing.Count - 1; i >= 0; i--)
        {
            var actor = departing[i];
            actor.position += Vector3.back * (ClearDistance / (OperationSeconds - DeliverySeconds) * dt);
            float distance = stage.position.z - actor.position.z;
            actor.rotation = Quaternion.Euler(0, 180, Mathf.Sin(distance * 10) * 2);
            if (distance < 24) continue;
            departing.RemoveAt(i);
            Object.Destroy(actor.gameObject);
        }

        Vector3 start = stage.position + Vector3.up * .96f;
        Vector3 outlet = stage.position + Vector3.back * OutputDistance + Vector3.up * .08f;
        if (snowman == null)
        {
            var actor = Object.Instantiate(snowmanPrefab, start, Quaternion.Euler(0, 180, 0), run.transform);
            foreach (var collider in actor.GetComponentsInChildren<Collider>()) collider.enabled = false;
            snowman = actor.transform;
        }

        productionTime = Mathf.Min(OperationSeconds, productionTime + dt);
        factory.ShowDelivery(snowman, start, outlet, productionTime);
        if (productionTime >= DeliverySeconds)
        {
            float walk = (productionTime - DeliverySeconds) / (OperationSeconds - DeliverySeconds);
            snowman.position = outlet + Vector3.back * (ClearDistance * walk);
            snowman.rotation = Quaternion.Euler(0, 180, Mathf.Sin(walk * 32) * 2);
        }
        if (productionTime >= OperationSeconds)
        {
            departing.Add(snowman);
            snowman = null;
            productionTime = 0;
        }
    }
}
