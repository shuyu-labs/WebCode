namespace WebCodeCli.Domain.Common;

/// <summary>
/// 跨平台路径展示工具。
/// CLI 输出、飞书卡片与历史会话里常出现另一种平台的路径（例如 Linux 上收到 Windows 路径），
/// 而 <see cref="Path.GetFileName(string)"/> 只识别当前平台的分隔符，因此展示用的“最后一段”
/// 需要同时识别 <c>/</c> 与 <c>\</c>。
/// </summary>
public static class CrossPlatformPath
{
    private static readonly char[] Separators = { '/', '\\' };

    /// <summary>
    /// 跨平台统一的文件名非法字符：取当前平台集合与 Windows 集合的并集，
    /// 保证同一份 ID 在 Windows 与 Linux 上生成相同的安全目录/文件名。
    /// </summary>
    private static readonly HashSet<char> InvalidFileNameChars = new(
        Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }));

    /// <summary>
    /// 若字符在跨平台非法集合中则替换为下划线。
    /// </summary>
    public static char SanitizeFileNameChar(char value) => InvalidFileNameChars.Contains(value) ? '_' : value;

    /// <summary>
    /// 判断字符是否为跨平台文件名非法字符。
    /// </summary>
    public static bool IsInvalidFileNameChar(char value) => InvalidFileNameChars.Contains(value);

    /// <summary>
    /// 取路径的最后一段（文件名或目录名），同时识别 <c>/</c> 与 <c>\</c>。
    /// </summary>
    public static string GetLastSegment(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var trimmed = path.Trim().TrimEnd(Separators);
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        var index = trimmed.LastIndexOfAny(Separators);
        return index < 0 ? trimmed : trimmed[(index + 1)..];
    }
}
