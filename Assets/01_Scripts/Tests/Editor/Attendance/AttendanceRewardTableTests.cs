using System;
using NUnit.Framework;

// 서버 형식의 CSV를 읽고 잘못된 출석 보상 테이블을 거부하는지 검사한다.
public class AttendanceRewardTableTests
{
    private const string ServerCsv = "day,type,amount\n1,Gem,10\n2,Gem,10\n3,Gold,100\n4,Gold,100\n5,Gold,200\n6,Gem,10\n7,Gem,30";

    [Test]
    public void Parse_ReadsServerRewardsByDay()
    {
        // 서버 응답과 같은 형식의 7일치 데이터를 읽는다.
        AttendanceRewardTable table = AttendanceRewardTable.Parse(ServerCsv);

        Assert.That(table.GetReward(1), Is.EqualTo(new Currency(CurrencyType.Gem, 10)));
        Assert.That(table.GetReward(3), Is.EqualTo(new Currency(CurrencyType.Gold, 100)));
        Assert.That(table.GetReward(7), Is.EqualTo(new Currency(CurrencyType.Gem, 30)));
        Assert.Throws<ArgumentOutOfRangeException>(() => table.GetReward(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => table.GetReward(8));
    }

    [Test]
    public void Parse_AcceptsBomQuotedFieldsAndUnsortedDays()
    {
        // BOM, CRLF, 따옴표가 포함되고 7일차가 첫 줄에 있는 응답을 읽는다.
        string csv = "\uFEFF\"day\",\"type\",\"amount\"\r\n\"7\",\"Gem\",\"30.5\"\r\n" +
            ServerCsv.Substring(ServerCsv.IndexOf('\n') + 1).Replace("\n7,Gem,30", "\r\n");

        AttendanceRewardTable table = AttendanceRewardTable.Parse(csv);

        Assert.That(table.GetReward(1), Is.EqualTo(new Currency(CurrencyType.Gem, 10)));
        Assert.That(table.GetReward(7), Is.EqualTo(new Currency(CurrencyType.Gem, 30.5)));
    }

    [TestCase("", "7일치")]
    [TestCase("1,Gem,30", "중복")]
    [TestCase("8,Gem,30", "일차")]
    [TestCase("7,Ruby,30", "재화 종류")]
    [TestCase("7,1,30", "재화 종류")]
    [TestCase("7,Gem,0", "유한한 수")]
    [TestCase("7,Gem,-1", "유한한 수")]
    [TestCase("7,Gem,NaN", "유한한 수")]
    [TestCase("7,Gem,Infinity", "유한한 수")]
    [TestCase("7,Gem", "열 개수")]
    [TestCase("7,Gem,30,extra", "열 개수")]
    [TestCase("7,Gem,30\"", "따옴표")]
    [TestCase("7,Gem,\"30", "따옴표")]
    public void Parse_RejectsInvalidRewardRow(string row, string message)
    {
        // 마지막 줄을 교체해 잘못된 값이 테이블 전체를 무효화하는지 확인한다.
        string csv = ServerCsv.Replace("7,Gem,30", row);
        Assert.That(Assert.Throws<FormatException>(() => AttendanceRewardTable.Parse(csv)).Message,
            Does.Contain(message));
    }

    [TestCase("")]
    [TestCase("<html>Server error</html>")]
    [TestCase("day,amount,type")]
    public void Parse_RejectsInvalidHeader(string csv)
    {
        // 빈 응답, CSV가 아닌 응답, 열 순서가 다른 테이블은 거부한다.
        Assert.Throws<FormatException>(() => AttendanceRewardTable.Parse(csv));
    }
}
