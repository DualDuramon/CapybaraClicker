using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 게임 서버에서 업그레이드 기획 테이블 JSON을 비동기로 받아 DTO로 바꾼다. 요청은 ServerAPI에 맡기고, 값 검증은 하지 않는다.
public sealed class HttpUpgradeSpecTableRepository : IUpgradeSpecTableRepository
{
    private const string Path = "/table/upgrade_specs";

    public async UniTask<UpgradeSpecTableDTO> LoadAsync()
    {
        // 서버에 테이블을 요청한다.
        ServerResponse response = await ServerAPI.GetAsync(Path);

        // ServerAPI는 실패해도 예외를 던지지 않으므로, 상태 코드를 보고 실패를 예외로 알린다. 연결 실패는 상태 코드 0이다.
        if (!response.IsSuccess)
        {
            throw new InvalidOperationException($"HTTP {response.StatusCode} {Path}");
        }

        // 본문 JSON을 DTO로 바꾼다. 빈 본문이거나 specs 키가 없으면 테이블이 없으므로 실패로 본다.
        UpgradeSpecTableDTO dto = JsonUtility.FromJson<UpgradeSpecTableDTO>(response.Body);
        if (dto == null || dto.specs == null)
        {
            throw new FormatException("업그레이드 기획 JSON 본문이 비어 있거나 specs가 없습니다.");
        }

        return dto;
    }
}
