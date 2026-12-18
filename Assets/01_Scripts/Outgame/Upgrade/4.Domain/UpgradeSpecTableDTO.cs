using System;
using System.Collections.Generic;

// 서버가 내려주는 업그레이드 기획 테이블 JSON을 그대로 옮겨 담는 DTO(Data Transfer Object). 서버 키 "specs"와 이름을 맞춘다.
[Serializable]
public class UpgradeSpecTableDTO
{
    public List<UpgradeSpecDTO> specs;
}
