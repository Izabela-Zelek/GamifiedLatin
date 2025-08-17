using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public enum Seasons
{
    Spring,
    Summer,
    Autumn,
    Winter
}
//Handles time and the changing skybox
public class SeasonChangeTime 
{ 
    public string changeName; 
    public int time; 
}
public class TimeManager : MonoBehaviour
{
    [SerializeField] private Texture2D skyboxNight;
    [SerializeField] private Texture2D skyboxSunrise;
    [SerializeField] private Texture2D skyboxDay;
    [SerializeField] private Texture2D skyboxSunset;

    [SerializeField] private Gradient graddientNightToSunrise;
    [SerializeField] private Gradient graddientSunriseToDay;
    [SerializeField] private Gradient graddientDayToSunset;
    [SerializeField] private Gradient graddientSunsetToNight;

    [SerializeField] private Light globalLight;

    private int minutes;

    private int currentSeasonNr = 0;
    private string currentSeason;
    private SeasonChangeTime[] seasonArray= new SeasonChangeTime[16];
    public int Minutes
    { get { return minutes; } set { minutes = value; OnMinutesChange(value); } }

    private int hours = 8;

    public int Hours
    { get { return hours; } set { hours = value; OnHoursChange(value); } }

    private int days;

    public int Days
    { get { return days; } set { days = value; } }

    private float tempSecond;

    public Terrain terrain;

    private void Start()
    {
        if (terrain == null)
            terrain = Terrain.activeTerrain; // Auto-detect terrain if not set

        if (terrain != null)
        {
            terrain.Flush();  // Forces the terrain system to update all objects
        }

        // Refresh all colliders in the scene
        Collider[] colliders = FindObjectsOfType<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
            col.enabled = true;
        }

        //Debug.Log("Terrain and Colliders Reloaded!");

        currentSeason = Enum.GetName(typeof(Seasons), currentSeasonNr);
        AddSeasonChangeTimes();
        OnHoursChange(hours);
    }
    public void Update()
    {
        tempSecond += Time.deltaTime;

        if (tempSecond >= 1)
        {
            Minutes += 1;
            tempSecond = 0;
        }
    }

    private void OnMinutesChange(int value)
    {
        globalLight.transform.Rotate(Vector3.up, (1f / (1440f / 4f)) * 360f, Space.World);
        if (value >= 5)
        {
            Hours++;
            minutes = 0;
        }
        if (Hours >= 24)
        {
            Hours = 0;
            Days++;
        }
    }

    private void OnHoursChange(int value)
    {
        if (value == GetValueByName(currentSeason+"Sunrise"))
        {
            StartCoroutine(LerpSkybox(skyboxNight, skyboxSunrise, 30f));
            StartCoroutine(LerpLight(graddientNightToSunrise, 30f));
        }
        else if (value == GetValueByName(currentSeason + "Day"))
        {
            StartCoroutine(LerpSkybox(skyboxSunrise, skyboxDay, 30f));
            StartCoroutine(LerpLight(graddientSunriseToDay, 30f));
        }
        else if (value == GetValueByName(currentSeason + "Sunset"))
        {
            StartCoroutine(LerpSkybox(skyboxDay, skyboxSunset, 30f));
            StartCoroutine(LerpLight(graddientDayToSunset, 30f));
        }
        else if (value == GetValueByName(currentSeason + "Night"))
        {
            StartCoroutine(LerpSkybox(skyboxSunset, skyboxNight, 30f));
            StartCoroutine(LerpLight(graddientSunsetToNight, 30f));
        }
    }

    private IEnumerator LerpSkybox(Texture2D a, Texture2D b, float time)
    {
        RenderSettings.skybox.SetTexture("_Texture1", a);
        RenderSettings.skybox.SetTexture("_Texture2", b);
        RenderSettings.skybox.SetFloat("_Blend", 0);
        for (float i = 0; i < time; i += Time.deltaTime)
        {
            RenderSettings.skybox.SetFloat("_Blend", i / time);
            yield return null;
        }
        RenderSettings.skybox.SetTexture("_Texture1", b);
    }

    private IEnumerator LerpLight(Gradient lightGradient, float time)
    {
        for (float i = 0; i < time; i += Time.deltaTime)
        {
            globalLight.color = lightGradient.Evaluate(i / time);
            RenderSettings.fogColor = globalLight.color;
            yield return null;
        }
    }

    private void AddSeasonChangeTimes()
    {
        int arrayNum = 0;
        var tempSeason = new SeasonChangeTime();

        tempSeason.changeName = "SpringSunrise";
        tempSeason.time = 2;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SpringDay";
        tempSeason.time = 8;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SpringSunset";
        tempSeason.time = 14;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SpringNight";
        tempSeason.time = 20;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SummerSunrise";
        tempSeason.time = 24;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SummerDay";
        tempSeason.time = 6;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SummerSunset";
        tempSeason.time = 16;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "SummerNight";
        tempSeason.time = 20;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "AutumnSunrise";
        tempSeason.time = 2;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "AutumnDay";
        tempSeason.time = 7;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "AutumnSunset";
        tempSeason.time = 14;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "AutumnNight";
        tempSeason.time = 18;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "WinterSunrise";
        tempSeason.time = 4;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "WinterDay";
        tempSeason.time = 9;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "WinterSunset";
        tempSeason.time = 13;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
        arrayNum++;

        tempSeason.changeName = "WinterNight";
        tempSeason.time = 17;
        seasonArray[arrayNum] = new SeasonChangeTime { changeName = tempSeason.changeName, time = tempSeason.time };
    }
    public int? GetValueByName(string name)
    {
        foreach (var cell in seasonArray)
        {
            if (cell.changeName == name)
            {
                return cell.time;
            }
        }
        return null;
    }
}
