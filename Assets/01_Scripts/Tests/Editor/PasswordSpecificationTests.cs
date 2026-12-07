using NUnit.Framework;

// 비밀번호 명세가 규칙대로 답하는지 확인하는 테스트.
public class PasswordSpecificationTests
{
    [Test]
    public void 영문과_숫자가_있는_8자는_통과한다()
    {
        // 준비: 명세를 만든다.
        PasswordSpecification spec = new PasswordSpecification();

        // 실행: 8자 비밀번호를 묻는다.
        bool result = spec.IsSatisfiedBy("capy1234");

        // 확인: 통과해야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 영문과_숫자가_있는_7자는_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        PasswordSpecification spec = new PasswordSpecification();

        // 실행: 7자 비밀번호를 묻는다.
        bool result = spec.IsSatisfiedBy("capy123");

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 영문과_숫자가_있는_30자는_통과한다()
    {
        // 준비: 명세를 만들고 영문 29자에 숫자 1자를 붙여 30자를 만든다.
        PasswordSpecification spec = new PasswordSpecification();
        string password = new string('a', 29) + "1";

        // 실행: 30자 비밀번호를 묻는다.
        bool result = spec.IsSatisfiedBy(password);

        // 확인: 통과해야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 영문과_숫자가_있는_31자는_통과하지_못한다()
    {
        // 준비: 명세를 만들고 영문 30자에 숫자 1자를 붙여 31자를 만든다.
        PasswordSpecification spec = new PasswordSpecification();
        string password = new string('a', 30) + "1";

        // 실행: 31자 비밀번호를 묻는다.
        bool result = spec.IsSatisfiedBy(password);

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 영문만_있는_8자는_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        PasswordSpecification spec = new PasswordSpecification();

        // 실행: 숫자 없이 영문만 있는 8자 비밀번호를 묻는다.
        bool result = spec.IsSatisfiedBy("capybara");

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 숫자만_있는_8자는_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        PasswordSpecification spec = new PasswordSpecification();

        // 실행: 영문 없이 숫자만 있는 8자 비밀번호를 묻는다.
        bool result = spec.IsSatisfiedBy("12345678");

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void null이면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        PasswordSpecification spec = new PasswordSpecification();

        // 실행: null을 묻는다.
        bool result = spec.IsSatisfiedBy(null);

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 빈_글자이면_통과하지_못한다()
    {
        // 준비: 명세를 만든다.
        PasswordSpecification spec = new PasswordSpecification();

        // 실행: 빈 글자를 묻는다.
        bool result = spec.IsSatisfiedBy(string.Empty);

        // 확인: 통과하지 못해야 한다.
        Assert.That(result, Is.False);
    }
}