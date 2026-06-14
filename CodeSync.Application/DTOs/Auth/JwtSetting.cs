public class JwtSetting
{
    public string key { get; set; } = "";
    public string issure { get; set; } = "";
    public string audience { get; set; } = "";
    public int ExpiryMinutes { get; set; }
}