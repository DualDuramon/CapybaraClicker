using System.Collections.Generic;
using UnityEngine;

public class SupabaseNoticeTest : MonoBehaviour
{
    private async void Start()
    {
        List<NoticeDTO> notices = await SupabaseApi.GetAllAsync<NoticeDTO>();


        Debug.Log($"공지사항 갯수 : {notices.Count}");
        foreach (var notice in notices)
        {
            Debug.Log($"{notice.Id}: {notice.Title}");
        }
    }
}
