using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

// 공지 목록을 읽는 저장소 계약을 정의한다.
public interface INoticeRepository
{
    UniTask<List<Notice>> LoadAllAsync(CancellationToken cancellationToken);
}
