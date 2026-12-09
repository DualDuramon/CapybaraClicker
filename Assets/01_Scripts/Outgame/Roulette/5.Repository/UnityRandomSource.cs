using UnityEngine;

// UnityEngine.Random으로 난수를 주는 공급원. Random.value는 1도 돌려줄 수 있어 1 미만으로 맞춘다.
public class UnityRandomSource : IRandomSource
{
    public double NextDouble()
    {
        // 1 이상이면 1에 가장 가까운 1 미만의 값으로 맞춘다.
        double value = Random.value;
        return value >= 1.0 ? 0.9999999999999999 : value;
    }
}
