using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 서버의 공지 데이터를 유효한 도메인 값으로 읽는다.
public sealed class SupabaseNoticeRepository : INoticeRepository
{
    public async UniTask<List<Notice>> LoadAllAsync(CancellationToken cancellationToken)
    {
        // 서버의 행을 읽고 잘못된 값을 보정한다.
        var rows = await SupabaseApi.GetAllAsync<NoticeDTO>(cancellationToken);
        var notices = new List<Notice>();
        foreach (var dto in rows)
        {
            if (string.IsNullOrWhiteSpace(dto.Type) || int.TryParse(dto.Type, out _) || !Enum.TryParse<NoticeType>(dto.Type, true, out var type) || !Enum.IsDefined(typeof(NoticeType), type))
            {
                Debug.LogWarning($"공지 {dto.Id}의 종류가 잘못되어 공지로 표시한다: {dto.Type}");
                type = NoticeType.Notice;
            }
            string title = dto.Title;
            if (title == null)
            {
                Debug.LogWarning($"공지 {dto.Id}의 제목이 없어 빈 제목으로 표시한다.");
                title = "";
            }
            // 본문이 없으면 빈 문자열로 둔다.
            string description = dto.Description ?? "";
            notices.Add(new Notice(dto.Id, title, type, description));
        }
        // 식별자 오름차순으로 정렬한다.
        notices.Sort((left, right) => left.Id.CompareTo(right.Id));
        return notices;
    }
}
