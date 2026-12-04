using System.Collections.Generic;
using UnityEngine;

// UpgradeSpec 목록을 들고 있는 ScriptableObject. Create 메뉴에서 에셋을 만들고 Inspector에서 기획 값을 채운다.
[CreateAssetMenu(fileName = "UpgradeSpecTable", menuName = "Capybara/Upgrade Spec Table")]
public class UpgradeSpecTableSO : ScriptableObject
{
    [SerializeField] private List<UpgradeSpec> _specs = new List<UpgradeSpec>();

    public IReadOnlyList<UpgradeSpec> Specs => _specs;
}
