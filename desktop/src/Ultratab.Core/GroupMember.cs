namespace Ultratab.Core;

public sealed class GroupMember
{
    public GroupMember(long handle, string title, string processName)
    {
        Handle = handle;
        Title = title;
        ProcessName = processName;
    }

    public long Handle { get; }
    public string Title { get; set; }
    public string ProcessName { get; }

    public string TabLabel
    {
        get
        {
            var title = string.IsNullOrWhiteSpace(Title) ? ProcessName : Title.Trim();
            if (title.Length <= 42)
            {
                return title;
            }

            return title[..39] + "...";
        }
    }
}
