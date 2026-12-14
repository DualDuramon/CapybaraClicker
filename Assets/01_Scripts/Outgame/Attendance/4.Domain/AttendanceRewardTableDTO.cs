using System;
using System.Collections.Generic;

// 출석 보상 한 칸(일차, 재화 종류, 수량). 서버 JSON과 SO가 함께 쓰는 직렬화 형식이다.
// JsonUtility는 필드 이름이 JSON 키와 대소문자까지 같아야 읽으므로 서버 키(day, type, amount) 그대로 public 필드로 둔다.
[Serializable]
public class AttendanceReward
{
    public int day;
    public string type;
    public int amount;
}

// 서버가 내려주는 출석 보상 테이블 JSON을 그대로 옮겨 담는 DTO(Data Transfer Object). 서버 키 "rewards"와 이름을 맞춘다.
[Serializable]
public class AttendanceRewardTableDTO
{
    public List<AttendanceReward> rewards;
}
