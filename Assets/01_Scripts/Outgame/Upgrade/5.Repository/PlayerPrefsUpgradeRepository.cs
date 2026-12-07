using System;
using UnityEngine;

// PlayerPrefs에 업그레이드 레벨을 저장하고 불러오는 저장소. 기획 값은 저장하지 않고 레벨만 저장하며, 모든 키 앞에 이메일을 붙여 계정마다 따로 저장한다.
public class PlayerPrefsUpgradeRepository : IUpgradeRepository
{
    private const string KeyPrefix = "Upgrade_";

    // 키 앞에 붙일 로그인한 계정의 이메일.
    private readonly string _email;

    public PlayerPrefsUpgradeRepository(string email)
    {
        // 이메일이 비어 있으면 계정을 구분할 수 없으므로 만들지 않는다.
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        _email = email;
    }

    public void Save(Upgrade upgrade)
    {
        // 업그레이드 종류별 키에 레벨을 저장한다. 디스크에는 Unity가 종료·일시정지할 때 기록한다.
        PlayerPrefs.SetInt(GetKey(upgrade.Type), upgrade.Level);
    }

    public Upgrade Load(UpgradeSpec spec)
    {
        // 저장된 값이 없으면 처음 시작하는 것이므로 레벨 0의 업그레이드를 돌려준다.
        string key = GetKey(spec.Type);
        if (!PlayerPrefs.HasKey(key))
        {
            return new Upgrade(spec);
        }

        // 기획에서 최대 레벨을 낮췄거나 값이 잘못됐으면 0 ~ 최대 레벨 안으로 맞춘다.
        int savedLevel = PlayerPrefs.GetInt(key);
        int level = Math.Max(0, Math.Min(savedLevel, spec.MaxLevel));
        if (level != savedLevel)
        {
            Debug.LogWarning($"저장된 업그레이드 레벨이 범위를 벗어나 맞춰서 불러온다. type : {spec.Type}, saved : {savedLevel}, loaded : {level}");
        }

        // 맞춘 레벨로 업그레이드를 만든다.
        return new Upgrade(spec, level);
    }

    private string GetKey(UpgradeType type)
    {
        // 이메일을 맨 앞에 붙여 {이메일}_Upgrade_ClickFlat 꼴의 키를 만든다.
        return $"{_email}_{KeyPrefix}{type}";
    }
}
