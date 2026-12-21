using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

//ORM 기법 : 오브젝트를 DB에 맵핑하는 기법
[Table("notices")]
public class NoticeDTO : BaseModel
{
    [PrimaryKey("id")] public long Id { get; set; }
    [Column("title")] public string Title { get; set; }
    [Column("type")] public string Type { get; set; }
    [Column("description")] public string Description { get; set; }
}