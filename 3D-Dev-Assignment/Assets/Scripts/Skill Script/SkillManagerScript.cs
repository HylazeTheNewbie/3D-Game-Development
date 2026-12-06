using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//Holds skill points + unlocked skills. Survives scene changes (DontDestroyOnLoad) and quits (PlayerPrefs).
//Skill effects are PLACEHOLDERS rn
public class SkillManagerScript : MonoBehaviour
{
    public static SkillManagerScript Instance { get; private set; }

    //Skill IDs (saved to disk, never rename them after release)
    //also it the one inside "", not the variable name
    public const string ActiveSkill1 = "activeSkill1";
    public const string ActiveSkill2 = "activeSkill2";
    public const string PassiveSkill1 = "passiveSkill1"; // +max health (placeholder)
    public const string PassiveSkill2 = "passiveSkill2"; // +move speed (placeholder)

    public class SkillInfo
    {
        public string name;
        public string description; //used by active skills (passives build theirs from the numbers)
        public bool isActive; //true = active skill, false = passive skill

        public SkillInfo(string name, string description, bool isActive)
        {
            this.name = name;
            this.description = description;
            this.isActive = isActive;
        }
    }

    static readonly Dictionary<string, SkillInfo> skills = new Dictionary<string, SkillInfo>
    {
        { ActiveSkill1,  new SkillInfo("Throw Grenade",  "Active. Throw a grenade that explode on impact.", true) },
        { ActiveSkill2,  new SkillInfo("Fever",  "Active. Buffing yourself while debuffing enemies.", true) },
        { PassiveSkill1, new SkillInfo("Passive Skill 1", "", false) },
        { PassiveSkill2, new SkillInfo("Passive Skill 2", "", false) },
    };

    [Header("Points")]
    public int skillPoints = 0;
    [Tooltip("Points given the very first time (when there is no save yet).")]
    public int startingPoints = 3;

    [Header("Passive Skill 1 - Max Health")]
    [Min(1)] public int passiveSkill1MaxLevel = 10;
    public float passiveSkill1ValuePerLevel = 20f;
    [Min(0)] public int passiveSkill1CostPerLevel = 1;

    [Header("Passive Skill 2 - Move Speed")]
    [Min(1)] public int passiveSkill2MaxLevel = 10;
    public float passiveSkill2ValuePerLevel = 1f;
    [Min(0)] public int passiveSkill2CostPerLevel = 1;

    [Header("Debug")]
    [Tooltip("F8 = add 5 points, F9 = reset all skills")]
    public bool enableDebugKeys = true;

    public event Action OnChanged;   //the UI listens to this

    Dictionary<string, int> levels = new Dictionary<string, int>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    void Update()
    {
        if (!enableDebugKeys || Keyboard.current == null) return;

        if (Keyboard.current[Key.F8].wasPressedThisFrame) AddPoints(5);
        if (Keyboard.current[Key.F9].wasPressedThisFrame) ResetAll();
    }

    // ---------------------------------------------------------------- Queries

    public SkillInfo GetInfo(string id) => skills[id];

    public int GetMaxLevel(string id)
    {
        switch (id)
        {
            case PassiveSkill1: return Mathf.Max(1, passiveSkill1MaxLevel);
            case PassiveSkill2: return Mathf.Max(1, passiveSkill2MaxLevel);
            default: return 1;   //active skills: unlocked or not
        }
    }

    //Cost of the NEXT level (actives only have one level rn)
    public int GetCost(string id)
    {
        switch (id)
        {
            case ActiveSkill1: return 2;
            case ActiveSkill2: return 3;
            case PassiveSkill1: return Mathf.Max(0, passiveSkill1CostPerLevel);
            case PassiveSkill2: return Mathf.Max(0, passiveSkill2CostPerLevel);
            default: return 0;
        }
    }

    public float GetValuePerLevel(string id)
    {
        switch (id)
        {
            case PassiveSkill1: return passiveSkill1ValuePerLevel;
            case PassiveSkill2: return passiveSkill2ValuePerLevel;
            default: return 0f;
        }
    }

    public int GetLevel(string id)
    {
        int level;
        levels.TryGetValue(id, out level);
        return Mathf.Min(level, GetMaxLevel(id));//in case max level was lowered after saving
    }

    public bool IsUnlocked(string id) => GetLevel(id) > 0;
    public bool IsMaxed(string id) => GetLevel(id) >= GetMaxLevel(id);
    public bool CanUpgrade(string id) => !IsMaxed(id) && skillPoints >= GetCost(id);

    public string GetDescription(string id)
    {
        SkillInfo info = skills[id];
        if (info.isActive) return info.description;

        string stat = (id == PassiveSkill1) ? "max health" : "move speed";
        return "Passive. +" + GetValuePerLevel(id) + " " + stat + " per level.";
    }

    //Passive stat bonuses (read these from the player scripts later)
    public float MaxHealthBonus => GetLevel(PassiveSkill1) * passiveSkill1ValuePerLevel;
    public float MoveSpeedBonus => GetLevel(PassiveSkill2) * passiveSkill2ValuePerLevel;

    // ---------------------------------------------------------------- Actions

    //Unlocks an active skill, or raises a passive skill by one level
    public bool TryUpgrade(string id)
    {
        if (!CanUpgrade(id)) return false;

        skillPoints -= GetCost(id);
        levels[id] = GetLevel(id) + 1;
        Save();

        OnSkillUpgraded(id);
        OnChanged?.Invoke();
        return true;
    }

    public void AddPoints(int amount)
    {
        skillPoints += amount;
        Save();
        OnChanged?.Invoke();
        Debug.Log("[Skills] Points: " + skillPoints);
    }

    //Called when the player presses the hotkey of an ACTIVE skill
    public bool UseActive(string id)
    {
        if (!skills.ContainsKey(id) || !skills[id].isActive) return false;

        if (!IsUnlocked(id))
        {
            Debug.Log("[Skills] " + skills[id].name + " is still locked.");
            return false;
        }

        //PLACEHOLDER: replace with the real ability later
        if (id == ActiveSkill1)
        {
            GrenadeThrowScript grenadeThrower = FindAnyObjectByType<GrenadeThrowScript>();

            if (grenadeThrower == null)
            {
                Debug.LogWarning("[Skills] No GrenadeThrowScript found in the scene.");
                return false;
            }

            grenadeThrower.ThrowGrenade();
        }
        else if (id == ActiveSkill2) { 
            Debug.Log("<color=orange>[Skills] Fever activated (placeholder)</color>"); 
        }
        Debug.Log("<color=orange>[Skills] " + skills[id].name + " USED</color>");
        return true;
    }

    [ContextMenu("Reset All Skills")]
    public void ResetAll()
    {
        levels.Clear();
        skillPoints = startingPoints;
        PlayerPrefs.DeleteKey("skills");
        Save();
        OnChanged?.Invoke();
        Debug.Log("[Skills] Reset. Points: " + skillPoints);
    }

    // ---------------------------------------------------------------- Placeholder effects

    void OnSkillUpgraded(string id)
    {
        int level = GetLevel(id);
        int max = GetMaxLevel(id);

        switch (id)
        {
            case ActiveSkill1:
                Debug.Log("<color=orange>[Skills] Active Skill 1 ACTIVATED</color>");
                break;
            case ActiveSkill2:
                Debug.Log("<color=orange>[Skills] Active Skill 2 ACTIVATED</color>");
                break;
            case PassiveSkill1:
                Debug.Log("<color=lime>[Skills] Passive Skill 1 ACTIVATED (Lv " + level + "/" + max +
                          "): max health bonus is now +" + MaxHealthBonus + " (placeholder)</color>");
                break;
            case PassiveSkill2:
                Debug.Log("<color=lime>[Skills] Passive Skill 2 ACTIVATED (Lv " + level + "/" + max +
                          "): move speed bonus is now +" + MoveSpeedBonus + " (placeholder)</color>");
                break;
        }
    }

    // ---------------------------------------------------------------- Saving

    [Serializable]
    class SaveData
    {
        public int points;
        public List<string> ids = new List<string>();
        public List<int> levels = new List<int>();
    }

    void Save()
    {
        SaveData data = new SaveData { points = skillPoints };
        foreach (KeyValuePair<string, int> pair in levels)
        {
            data.ids.Add(pair.Key);
            data.levels.Add(pair.Value);
        }

        PlayerPrefs.SetString("skills", JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    void Load()
    {
        if (!PlayerPrefs.HasKey("skills"))
        {
            skillPoints = startingPoints;
            return;
        }

        SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString("skills"));
        skillPoints = data.points;

        levels.Clear();
        int count = Mathf.Min(data.ids.Count, data.levels.Count);
        for (int i = 0; i < count; i++)
        {
            levels[data.ids[i]] = data.levels[i];
        }
    }
}
