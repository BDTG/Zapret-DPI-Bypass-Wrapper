namespace ZapretGUI.Models;

public class DomainProfile
{
    public string Domain { get; set; } = string.Empty;
    public string NetworkName { get; set; } = string.Empty;
    public string Strategy { get; set; } = string.Empty;   // "[HTTPS] --dpi-desync=..."
    public string RawArgs { get; set; } = string.Empty;     // "--dpi-desync=..."
    public DateTime ScannedAt { get; set; } = DateTime.Now;
}
