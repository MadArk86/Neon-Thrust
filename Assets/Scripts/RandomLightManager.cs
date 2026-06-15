using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class RandomLightManager : MonoBehaviour
{
    [Header("Light Settings")]
    public List<Light> lights = new List<Light>();

    [Header("Auto-find")]
    public bool autoFindLights = true;

    [Header("Queue Settings")]
    [Tooltip("How many lights can be ON at the same time")]
    [Range(1, 20)]
    public int maxActiveLights = 3;

    [Tooltip("How long each light stays ON before being removed (seconds)")]
    public float minLightDuration = 3.0f;
    public float maxLightDuration = 4.0f;

    [Tooltip("Delay between adding each new light to the queue (seconds)")]
    public float minSpawnDelay = 0.5f;
    public float maxSpawnDelay = 1.5f;

    [Header("Fade effect")]
    public bool useFade = false;
    public float fadeDuration = 0.3f;
    public float targetIntensity = 1.0f;
    private Queue<Light> activeQueue = new Queue<Light>();
    private HashSet<Light> activeSet = new HashSet<Light>();

    private bool isRunning = false;

    void Start()
    {
        if (autoFindLights && lights.Count == 0)
            FindLightsInChildren();

        if (lights.Count == 0)
        {
            Debug.LogWarning("No lights found!");
            return;
        }

        foreach (Light l in lights)
            if (l != null) { l.enabled = false; l.intensity = targetIntensity; }

        isRunning = true;
        StartCoroutine(LightQueueLoop());
    }

    IEnumerator LightQueueLoop()
    {
        while (isRunning)
        {
            Light next = GetRandomInactiveLight();

            if (next != null)
            {
                if (activeQueue.Count >= maxActiveLights)
                {
                    Light oldest = activeQueue.Dequeue();
                    activeSet.Remove(oldest);
                    StartCoroutine(TurnOff(oldest));
                }

                activeQueue.Enqueue(next);
                activeSet.Add(next);
                StartCoroutine(TurnOn(next));
            }

            yield return new WaitForSeconds(Random.Range(minSpawnDelay, maxSpawnDelay));
        }
    }

    Light GetRandomInactiveLight()
    {
        List<Light> inactive = new List<Light>();
        foreach (Light l in lights)
            if (l != null && !activeSet.Contains(l))
                inactive.Add(l);

        if (inactive.Count == 0) return null;
        return inactive[Random.Range(0, inactive.Count)];
    }

    IEnumerator TurnOn(Light light)
    {
        if (useFade)
        {
            light.intensity = 0f;
            light.enabled = true;
            yield return StartCoroutine(FadeIntensity(light, 0f, targetIntensity, fadeDuration));
        }
        else
        {
            light.intensity = targetIntensity;
            light.enabled = true;
        }
    }

    IEnumerator TurnOff(Light light)
    {
        if (useFade)
        {
            yield return StartCoroutine(FadeIntensity(light, light.intensity, 0f, fadeDuration));
            light.enabled = false;
        }
        else
        {
            light.enabled = false;
        }
    }

    IEnumerator FadeIntensity(Light light, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            light.intensity = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        light.intensity = to;
    }


    void FindLightsInChildren()
    {
        lights.Clear();
        foreach (Light l in GetComponentsInChildren<Light>(true))
            if (l.gameObject != gameObject)
                lights.Add(l);
        Debug.Log($"Found {lights.Count} lights.");
    }

    public void StopCycle()
    {
        isRunning = false;
        StopAllCoroutines();
        foreach (Light l in lights)
            if (l != null) l.enabled = false;
        activeQueue.Clear();
        activeSet.Clear();
    }

    public void StartCycle()
    {
        if (!isRunning)
        {
            isRunning = true;
            StartCoroutine(LightQueueLoop());
        }
    }

    public void RefreshLights() => FindLightsInChildren();
}
