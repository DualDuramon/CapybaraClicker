// 0 이상 1 미만의 난수를 주는 약속. 뽑기 결과를 테스트에서 고정하려고 둔다.
public interface IRandomSource
{
    double NextDouble();
}
