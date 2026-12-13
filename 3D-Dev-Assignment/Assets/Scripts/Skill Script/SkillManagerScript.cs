using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//Holds skill points + skill levels + cooldowns. Survives scene changes (DontDestroyOnLoad) and quits (PlayerPrefs).
//Active skills: level 0 (locked) or 1 (unlocked).
//Passive skills: level 0 up to a configurable max level, each level adds "value per level".
public class SkillManagerScript : MonoBehaviour
{
    public static SkillManagerScript Instance { get; private set; }

    //Skill IDs (saved to disk, never rename them after release)
    //also it the one inside "", not the variable name
    public const string ActiveSkill1 = "activeSkill1";   // Throw Grenade
    public const string ActiveSkill2 = "activeSkill2";   // Fever
    public const string ActiveSkill3 = "activeSkill3";   // Heal
    public const string PassiveSkill1 = "passiveSkill1"; // +% max health
    public const string PassiveSkill2 = "passiveSkill2"; // +% damage dealt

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
        { ActiveSkill3,  new SkillInfo("Heal",  "Active. Restore a part of your max health.", true) },
        { PassiveSkill1, new SkillInfo("Passive Skill 1", "", false) },
        { PassiveSkill2, new SkillInfo("Passive Skill 2", "", false) },
    };

    [Header("Points")]
    public int skillPoints = 0;
    [Tooltip("Points given the very first time (when there is no save yet).")]
    public int startingPoints = 3;

    [Header("Active Skill Cooldowns (seconds)")]
    [Min(0f)] public float activeSkill1Cooldown = 5f;    // Throw Grenade
    [Min(0f)] public float activeSkill2Cooldown = 30f;   // Fever
    [Min(0f)] public float activeSkill3Cooldown = 15f;   // Heal

    [Header("Active Skill 3 - Heal")]
    [Range(0f, 1f)] public float activeSkill3HealPercent = 0.25f;   // 0.25 = 25% of max health

    [Header("Passive Skill 1 - Max Health")]
    [Min(1)] public int passiveSkill1MaxLevel = 10;
    [Tooltip("Percent of the BASE max health added per level. 5 = +5% per level.")]
    public float passiveSkill1PercentPerLevel = 5f;
    [Min(0)] public int passiveSkill1CostPerLevel = 1;

    [Header("Passive Skill 2 - Damage Dealt")]
    [Min(1)] public int passiveSkill2MaxLevel = 10;
    [Tooltip("Percent of damage added per level. 5 = +5% damage per level.")]
    public float passiveSkill2PercentPerLevel = 5f;
    [Min(0)] public int passiveSkill2CostPerLevel = 1;

    [Header("Debug")]
    [Tooltip("F8 = add 5 points, F9 = reset all skills")]
    public bool enableDebugKeys = true;

    public event Action OnChanged;   //the UI listens to this

    Dictionary<string, int> levels = new Dictionary<string, int>();
    Dictionary<string, float> readyTime = new Dictionary<string, float>();   //Time.time when a skill can be used again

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
            case ActiveSkill3: return 2;
            case PassiveSkill1: return Mathf.Max(0, passiveSkill1CostPerLevel);
            case PassiveSkill2: return Mathf.Max(0, passiveSkill2CostPerLevel);
            default: return 0;
        }
    }

    public float GetValuePerLevel(string id)
    {
        switch (id)
        {
            case PassiveSkill1: return passiveSkill1PercentPerLevel;
            case PassiveSkill2: return passiveSkill2PercentPerLevel;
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

    // ---- Cooldowns (they pause while the game is paused, because they use Time.time)

    public float GetCooldown(string id)
    {
        switch (id)
        {
            case ActiveSkill1: return activeSkill1Cooldown;
            case ActiveSkill2: return activeSkill2Cooldown;
            case ActiveSkill3: return activeSkill3Cooldown;
            default: return 0f;
        }
    }

    public float GetRemainingCooldown(string id)
    {
        float ready;
        if (!readyTime.TryGetValue(id, out ready)) return 0f;
        return Mathf.Max(0f, ready - Time.time);
    }

    public bool IsReady(string id) => GetRemainingCooldown(id) <= 0f;

    public string GetDescription(string id)
    {
        SkillInfo info = skills[id];

        if (info.isActive)
        {
            string text = info.description;
            if (id == ActiveSkill3)
                text = "Active. Restore " + Mathf.RoundToInt(activeSkill3HealPercent * 100f) + "% of your max health.";

            return text + " Cooldown: " + GetCooldown(id) + "s.";
        }

        string stat = (id == PassiveSkill1) ? "max health" : "damage dealt";
        return "Passive. +" + GetValuePerLevel(id) + "% " + stat + " per level.";
    }

    //Passive multipliers. 1 = no bonus, 1.25 = +25%.
    //MaxHealthMultiplier is applied by PlayerPassiveScript, DamageMultiplier by EnemyScript.OnHit and GrenadeScript.
    public float MaxHealthMultiplier => 1f + GetLevel(PassiveSkill1) * passiveSkill1PercentPerLevel / 100f;
    public float DamageMultiplier => 1f + GetLevel(PassiveSkill2) * passiveSkill2PercentPerLevel / 100f;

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

        if (!IsReady(id))
        {
            Debug.Log("[Skills] " + skills[id].name + " is cooling down: " + GetRemainingCooldown(id).ToString("0.0") + "s left.");
            return false;
        }

        bool used = false;
        if (id == ActiveSkill1) used = ThrowGrenade();
        else if (id == ActiveSkill2) used = ActivateFever();
        else if (id == ActiveSkill3) used = HealPlayer();

        if (!used) return false;   //nothing happened, so no cooldown

        readyTime[id] = Time.time + GetCooldown(id);
        Debug.Log("<color=orange>[Skills] " + skills[id].name + " USED</color>");
        return true;
    }

    // ---------------------------------------------------------------- The skills themselves

    bool ThrowGrenade()
    {
        GrenadeThrowScript grenadeThrower = FindAnyObjectByType<GrenadeThrowScript>();

        if (grenadeThrower == null)
        {
            Debug.LogWarning("[Skills] No GrenadeThrowScript found in the scene.");
            return false;
        }

        grenadeThrower.ThrowGrenade();
        return true;
    }

    bool ActivateFever()
    {
        FeverSkillScript fever = FindAnyObjectByType<FeverSkillScript>();

        if (fever == null)
        {
            Debug.LogWarning("[Skills] No FeverSkillScript found in the scene. Put it on the Player.");
            return false;
        }

        fever.Activate();
        return true;
    }

    //Uses the existing PlayerStateScript.Heal, which also updates the health bar
    bool HealPlayer()
    {
        PlayerStateScript player = FindAnyObjectByType<PlayerStateScript>();

        if (player == null)
        {
            Debug.LogWarning("[Skills] No PlayerStateScript found in the scene.");
            return false;
        }

        if (player.IsDead) return false;

        if (player.CurrentHealth >= player.maxHealth)
        {
            Debug.Log("[Skills] Health is already full.");
            return false;
        }

        float amount = player.maxHealth * activeSkill3HealPercent;
        player.Heal(amount);
        Debug.Log("<color=lime>[Skills] Healed " + amount + " HP</color>");
        return true;
    }
    //Call this when a NEW game starts (e.g. the Start button in the main menu).
    //Works even if the manager does not exist yet (it is created later, in the first level).
    public static void StartNewGame()
    {
        if (Instance != null)
        {
            Instance.ResetAll();
        }
        else
        {
            PlayerPrefs.DeleteKey("skills");   //the next manager finds no save and starts from the starting points
            PlayerPrefs.Save();
        }
    }

    [ContextMenu("Reset All Skills")]
    public void ResetAll()
    {
        levels.Clear();
        readyTime.Clear();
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
            case ActiveSkill3:
                Debug.Log("<color=orange>[Skills] Active Skill 3 ACTIVATED</color>");
                break;
            case PassiveSkill1:
                Debug.Log("<color=lime>[Skills] Passive Skill 1 ACTIVATED (Lv " + level + "/" + max +
                          "): max health is now x" + MaxHealthMultiplier + "</color>");
                break;
            case PassiveSkill2:
                Debug.Log("<color=lime>[Skills] Passive Skill 2 ACTIVATED (Lv " + level + "/" + max +
                          "): damage dealt is now x" + DamageMultiplier + "</color>");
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