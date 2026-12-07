//값이 규칙을 지키는 지 답하고, 틀렸을때 블라블라

internal interface ISpecification<in T>
{
    //틀렸을 때 보여줄 안내문
    string ErrorMessage { get; }

    //규칙을 지키면 true, 아니면 false
    bool IsSatisfiedBy(T candidate);
}