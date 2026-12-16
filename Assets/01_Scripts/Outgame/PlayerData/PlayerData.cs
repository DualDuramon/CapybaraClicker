//서버와 주고 받을 플레이어(유저) 데이터 클래스
using System.Collections.Generic;

//파이어베이스, 뒤끝은 데이터가 1mb 이상이면 과금이 4배씩 확 뛰므로 데이터를 적당히 쪼개야함.
[System.Serializable]
public class PlayerData
{
    public Dictionary<CurrencyType, double> currencies = new Dictionary<CurrencyType, double>();
    public Dictionary<UpgradeType, int> upgradeLevels = new Dictionary<UpgradeType, int>();

}