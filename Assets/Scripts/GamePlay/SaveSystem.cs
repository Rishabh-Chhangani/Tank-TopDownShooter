using System;
using System.Collections.Generic;
using UnityEngine;

public class SaveSystem : MonoBehaviour
{
    [SerializeField] private string playerHealthKey = "PlayerHealth";
    [SerializeField] private string sceneKey = "SceneIndex";
    [SerializeField] private string savePresentKey = "SavePresent";
    [SerializeField] private string ammoReserveKeyPrefix = "AmmoReserve_";

    public string PlayerHealthKey => playerHealthKey;
    public string SceneKey => sceneKey;
    public string SavePresentKey => savePresentKey;

    public LoadedData LoadedData { get; private set; }

    public event Action<bool> OnDataLoadedResult;

    public static SaveSystem Instance { get; private set; }

    private bool isInitialized = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (isInitialized)
            return;

        bool result = LoadData();
        OnDataLoadedResult?.Invoke(result);
        isInitialized = true;
    }

    private bool LoadData()
    {
        if (PlayerPrefs.GetInt(savePresentKey) == 1)
        {
            var data = new LoadedData
            {
                playerHealth = PlayerPrefs.GetInt(playerHealthKey),
                sceneIndex = PlayerPrefs.GetInt(sceneKey)
            };

            foreach (WeaponCategory category in Enum.GetValues(typeof(WeaponCategory)))
            {
                string key = ammoReserveKeyPrefix + category;
                if (PlayerPrefs.HasKey(key))
                {
                    data.WeaponReserves[category] = PlayerPrefs.GetInt(key);
                }
            }

            LoadedData = data;
            return true;
        }

        LoadedData = null;
        return false;
    }

    public void SaveData(int sceneIndex, int playerHealth, Dictionary<WeaponCategory, int> weaponReserves = null)
    {
        if (LoadedData == null)
            LoadedData = new LoadedData();

        LoadedData.playerHealth = playerHealth;
        LoadedData.sceneIndex = sceneIndex;

        PlayerPrefs.SetInt(playerHealthKey, playerHealth);
        PlayerPrefs.SetInt(sceneKey, sceneIndex);
        PlayerPrefs.SetInt(savePresentKey, 1);

        if (weaponReserves != null)
        {
            LoadedData.WeaponReserves.Clear();
            foreach (var kvp in weaponReserves)
            {
                LoadedData.WeaponReserves[kvp.Key] = kvp.Value;
                PlayerPrefs.SetInt(ammoReserveKeyPrefix + kvp.Key, kvp.Value);
            }
        }

        PlayerPrefs.Save();
    }

    public void ResetData()
    {
        PlayerPrefs.DeleteKey(playerHealthKey);
        PlayerPrefs.DeleteKey(sceneKey);
        PlayerPrefs.DeleteKey(savePresentKey);

        foreach (WeaponCategory category in Enum.GetValues(typeof(WeaponCategory)))
        {
            PlayerPrefs.DeleteKey(ammoReserveKeyPrefix + category);
        }

        PlayerPrefs.Save();
        LoadedData = null;
    }
}

public class LoadedData
{
    public int PlayerHealth { get; set; } = -1;
    public int SceneIndex { get; set; } = -1;
    public Dictionary<WeaponCategory, int> WeaponReserves { get; } = new Dictionary<WeaponCategory, int>();

    public int playerHealth { get => PlayerHealth; set => PlayerHealth = value; }
    public int sceneIndex { get => SceneIndex; set => SceneIndex = value; }
}
