using UnityEngine;

public class GameManager : SingletonBehaviour<GameManager>
{
    [SerializeField] private double _clickPower = 1f;
    [SerializeField] private double _autoClickPower = 1f;

    public double ClickPower => _clickPower;
    public double AutoClickPower => _autoClickPower;

    private void Update()
    {

    }
}
