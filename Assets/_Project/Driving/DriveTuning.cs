using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ArcadeCarController))]
public sealed class DriveTuning : MonoBehaviour
{
    [SerializeField] string profileId = "";
    const string BaseHashSuffix = ".base";
    const string LegacyR32SaveKey = "papercup.R32.tune.v1";
    const string PreviousR32SaveKey = "papercup.papercup.tune.v2";
    static readonly string[] Tabs = { "Руль", "Шасси", "Нитро", "Звук" };
    ArcadeCarController car;
    CarConfigSO c;
    string saveKey;
    string baseHashKey;
    string currentBaseHash;
    int tab;
    bool open;
    string pendingSaveKey;
    bool isR32;
    string notice;
    float until;

    void Start()
    {
        car = GetComponent<ArcadeCarController>();
        c = car.Tune;
        string id = string.IsNullOrWhiteSpace(profileId) ? car.gameObject.name : profileId.Trim();
        isR32 = id == "R32" || id == "papercup";
        if (isR32) id = "R32";
        saveKey = $"papercup.{id}.tune.v2";
        baseHashKey = saveKey + BaseHashSuffix;
        string baseJson = JsonUtility.ToJson(car.BaseConfig ? car.BaseConfig : c);
        currentBaseHash = Fingerprint(baseJson);
        // Earlier v2 builds used the platform-dependent string hash before recharge fields existed.
        string previousJson = Regex.Replace(baseJson, ",\"nitro(?:Cruise|Drift)Recharge\":[^,}]+", "");
        string previousHash = previousJson.GetHashCode().ToString("X8");

        string source = PlayerPrefs.HasKey(saveKey) ? saveKey : null;
        if (source == null && isR32 && PlayerPrefs.HasKey(PreviousR32SaveKey))
            source = PreviousR32SaveKey;
        if (source == null && isR32 && PlayerPrefs.HasKey(LegacyR32SaveKey))
            source = LegacyR32SaveKey;
        if (source == null) return;

        string storedBase = PlayerPrefs.GetString(source + BaseHashSuffix, "");
        bool matchesBase = storedBase == currentBaseHash || storedBase == previousHash ||
                           storedBase == baseJson.GetHashCode().ToString("X8");
        if (source == LegacyR32SaveKey || matchesBase)
        {
            if (TryLoad(source))
            {
                car.RefillNitro();
                if (source != saveKey || storedBase != currentBaseHash)
                    SaveCurrent();
            }
        }
        else
        {
            pendingSaveKey = source;
            Notify("Конфиг обновлён — доступно старое сохранение");
        }
    }

    static string Fingerprint(string json)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(json))).Replace("-", "");
    }

    bool TryLoad(string key)
    {
        var candidate = Instantiate(c);
        try
        {
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key), candidate);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(candidate), c);
            return true;
        }
        catch (ArgumentException)
        {
            Notify("Сохранение не удалось прочитать");
            return false;
        }
        finally
        {
            Destroy(candidate);
        }
    }

    void SaveCurrent()
    {
        PlayerPrefs.SetString(saveKey, Export());
        PlayerPrefs.SetString(baseHashKey, currentBaseHash);
        PlayerPrefs.Save();
        pendingSaveKey = null;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) open = !open;
    }

    void Field(string name, ref float value, float min, float max, string format = "0.00")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, GUILayout.Width(144));
        GUILayout.Space(4);
        GUILayout.BeginVertical();
        GUILayout.Space(5);
        value = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(116));
        GUILayout.EndVertical();
        GUI.contentColor = new Color(.38f, .94f, 1);
        GUILayout.Label(value.ToString(format), GUILayout.Width(54));
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
    }

    void Notify(string msg)
    {
        notice = msg;
        until = Time.unscaledTime + 3f;
    }

    public string Export() => JsonUtility.ToJson(c, true);

    void OnGUI()
    {
        if (!open || !c) return;
        var matrix = GUI.matrix;
        float scale = Mathf.Min(1.25f, Screen.width / 430f, Screen.height / 655f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        var bg = GUI.backgroundColor;
        GUI.color = new Color(.025f, .045f, .085f, .96f);
        GUI.DrawTexture(new Rect(16, 16, 366, 404), Texture2D.whiteTexture);
        GUI.color = new Color(.18f, .86f, .91f);
        GUI.DrawTexture(new Rect(16, 16, 366, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUILayout.BeginArea(new Rect(26, 22, 346, 392));
        GUI.backgroundColor = bg;
        GUILayout.Space(6);
        string title = string.IsNullOrWhiteSpace(profileId) ? car.gameObject.name : profileId.Trim();
        GUILayout.Label($"<b>  papercup    /    {title}</b>                  F3   скрыть");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < Tabs.Length; i++)
        {
            GUI.backgroundColor = tab == i ? new Color(.14f, .78f, .9f) : bg;
            if (GUILayout.Button(Tabs[i], GUILayout.Height(26))) tab = i;
        }
        GUI.backgroundColor = bg;
        GUILayout.EndHorizontal();
        GUILayout.Space(7);
        switch (tab)
        {
            case 0:
                Field("Выворот, °", ref c.steeringLock, 16, 42, "0.0");
                Field("Время поворота, с", ref c.steeringTime, .12f, .85f);
                Field("Руль на скорости", ref c.speedSteer, 6, 16);
                Field("Передний зацеп", ref c.frontGrip, .65f, 1.8f);
                Field("Задний зацеп", ref c.rearGrip, .65f, 1.8f);
                Field("Стабилизация", ref c.yawDamping, .25f, 5);
                Field("Срыв на ручнике", ref c.handbrakeSlip, .1f, .88f);
                Field("Тормоз ручником", ref c.handbrakeDrag, 1f, 10f);
                break;
            case 1:
                Field("Масса, кг", ref c.mass, 1050, 2100, "0");
                Field("Центр масс, м", ref c.centreHeight, .18f, .48f);
                Field("Тяга", ref c.acceleration, 4, 14);
                Field("Тормоз", ref c.brake, 6, 18);
                Field("Замедление", ref c.coast, .2f, 3);
                Field("Ход подвески, м", ref c.restLength, .35f, .95f);
                Field("Пружина, Н/м", ref c.spring, 26000, 60000, "0");
                Field("Амортизатор", ref c.damper, 2800, 6400, "0");
                Field("Стабилизатор", ref c.antiRoll, 0f, 80f, "0.0");
                Field("Макс. км/ч", ref c.maxSpeedKph, 120, 260, "0");
                break;
            case 2:
                Field("Тяга нитро", ref c.nitroAcceleration, 0f, 14f);
                Field("Запас, с", ref c.nitroSeconds, 0f, 12f, "0.0");
                Field("Множ. скорости", ref c.nitroSpeedMultiplier, 1f, 1.6f);
                break;
            default:
                Field("Громкость", ref c.volume, 0, 1);
                Field("Холостой ход", ref c.idleVolume, 0, 1);
                Field("Под нагрузкой", ref c.engineVolume, 0, 1);
                Field("Запуск мотора", ref c.blipVolume, 0, 1);
                Field("Шины", ref c.tireVolume, 0, 1);
                Field("Ветер", ref c.windVolume, 0, 1);
                Field("Высота тона", ref c.pitch, .68f, 1.35f);
                break;
        }
        GUILayout.FlexibleSpace();
        if (!string.IsNullOrEmpty(pendingSaveKey) && PlayerPrefs.HasKey(pendingSaveKey))
        {
            if (GUILayout.Button("Загрузить старое сохранение", GUILayout.Height(24)) && TryLoad(pendingSaveKey))
            {
                SaveCurrent();
                Notify("Старое сохранение применено");
            }
        }
        GUILayout.Label($"  {car.SpeedKph:0} км/ч     Руль {car.Steering:0.0}°     Снос {car.Slip:0.0} м/с");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Сохранить", GUILayout.Height(32)))
        {
            SaveCurrent();
            Notify("Сохранено на этом компьютере");
        }
        GUI.backgroundColor = new Color(.14f, .78f, .9f);
        if (GUILayout.Button("Копировать JSON", GUILayout.Height(32)))
        {
            GUIUtility.systemCopyBuffer = Export();
            Notify("JSON скопирован");
        }
        GUI.backgroundColor = bg;
        if (GUILayout.Button("Сброс", GUILayout.Height(32)))
        {
            car.RestoreDefaults();
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.DeleteKey(baseHashKey);
            if (isR32)
            {
                PlayerPrefs.DeleteKey(LegacyR32SaveKey);
                PlayerPrefs.DeleteKey(PreviousR32SaveKey);
                PlayerPrefs.DeleteKey(PreviousR32SaveKey + BaseHashSuffix);
            }
            PlayerPrefs.Save();
            pendingSaveKey = null;
            Notify("Заводские значения восстановлены");
        }
        GUILayout.EndHorizontal();
        GUILayout.Label(Time.unscaledTime < until ? notice : "Изменения применяются сразу");
        GUILayout.EndArea();
        GUI.backgroundColor = bg;
        GUI.matrix = matrix;
    }
}
