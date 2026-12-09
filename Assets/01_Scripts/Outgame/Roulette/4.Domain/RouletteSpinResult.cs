// 룰렛을 한 번 돌린 결과 값 객체. 휠이 멈출 칸과 실제로 바뀐 젬 양(받은 양 +, 잃은 양 −, 꽝 0)을 든다.
public readonly struct RouletteSpinResult
{
    public bool IsSuccess { get; }
    public int SlotIndex { get; }
    public double AppliedAmount { get; }

    public RouletteSpinResult(bool isSuccess, int slotIndex, double appliedAmount)
    {
        IsSuccess = isSuccess;
        SlotIndex = slotIndex;
        AppliedAmount = appliedAmount;
    }

    // 아무것도 바꾸지 못한 실패 결과.
    public static RouletteSpinResult Fail()
    {
        return new RouletteSpinResult(false, -1, 0);
    }
}
