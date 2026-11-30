using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeatherController : MonoBehaviour
{
    [Header("Объекты погоды")]
    [SerializeField] private ParticleSystem weatherParticles;
    [SerializeField] private Light directionalLight;

    [Header("Цикл погоды, секунды")]
    [SerializeField] private Vector2 clearWeatherDuration = new Vector2(8f, 15f);
    [SerializeField] private Vector2 activeWeatherDuration = new Vector2(8f, 15f);
    [SerializeField] private bool startWithWeather;

    [Header("Освещение")]
    [SerializeField] private float weatherLightIntensity = 0.55f;
    [SerializeField] private float lightChangeSpeed = 0.8f;

    private float clearLightIntensity;
    private float targetLightIntensity;
    private bool weatherIsActive;

    private void Awake()
    {
        if (weatherParticles == null)
        {
            weatherParticles = GetComponent<ParticleSystem>();
        }

        if (directionalLight == null)
        {
            Light[] sceneLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light sceneLight in sceneLights)
            {
                if (sceneLight.type == LightType.Directional)
                {
                    directionalLight = sceneLight;
                    break;
                }
            }
        }

        if (directionalLight != null)
        {
            clearLightIntensity = directionalLight.intensity;
        }
    }

    private void Start()
    {
        SetWeatherActive(startWithWeather);
        StartCoroutine(WeatherCycle());
    }

    private void Update()
    {
        if (directionalLight != null)
        {
            directionalLight.intensity = Mathf.MoveTowards(
                directionalLight.intensity,
                targetLightIntensity,
                lightChangeSpeed * Time.deltaTime);
        }
    }

    private IEnumerator WeatherCycle()
    {
        while (true)
        {
            Vector2 duration = weatherIsActive ? activeWeatherDuration : clearWeatherDuration;
            float waitTime = Random.Range(Mathf.Min(duration.x, duration.y), Mathf.Max(duration.x, duration.y));
            yield return new WaitForSeconds(waitTime);
            SetWeatherActive(!weatherIsActive);
        }
    }

    private void SetWeatherActive(bool isActive)
    {
        weatherIsActive = isActive;

        if (weatherParticles != null)
        {
            if (weatherIsActive)
            {
                weatherParticles.Play(true);
            }
            else
            {
                weatherParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        targetLightIntensity = weatherIsActive ? weatherLightIntensity : clearLightIntensity;
    }
}
