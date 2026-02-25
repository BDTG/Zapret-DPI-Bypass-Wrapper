using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using ZapretGUI.Models;

namespace ZapretGUI.Services;

public class ProfileManager
{
    private readonly string _profilePath;
    private List<DomainProfile> _profiles;

    public ProfileManager()
    {
        _profilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "profiles.json");
        _profiles = Load();
    }

    private List<DomainProfile> Load()
    {
        try
        {
            if (File.Exists(_profilePath))
            {
                string json = File.ReadAllText(_profilePath);
                return JsonSerializer.Deserialize<List<DomainProfile>>(json) ?? new List<DomainProfile>();
            }
        }
        catch { }
        return new List<DomainProfile>();
    }

    private void SaveAll()
    {
        var json = JsonSerializer.Serialize(_profiles, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_profilePath, json);
    }

    public void SaveProfile(DomainProfile profile)
    {
        // Xóa profile cũ cùng domain + network (nếu có) rồi thêm mới
        _profiles.RemoveAll(p =>
            p.Domain.Equals(profile.Domain, StringComparison.OrdinalIgnoreCase) &&
            p.NetworkName.Equals(profile.NetworkName, StringComparison.OrdinalIgnoreCase));
        _profiles.Add(profile);
        SaveAll();
    }

    public List<DomainProfile> GetProfilesForNetwork(string networkName)
    {
        return _profiles
            .Where(p => p.NetworkName.Equals(networkName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Domain)
            .ToList();
    }

    public List<DomainProfile> GetAllProfiles()
    {
        return _profiles.OrderBy(p => p.NetworkName).ThenBy(p => p.Domain).ToList();
    }

    public void DeleteProfile(DomainProfile profile)
    {
        _profiles.RemoveAll(p =>
            p.Domain.Equals(profile.Domain, StringComparison.OrdinalIgnoreCase) &&
            p.NetworkName.Equals(profile.NetworkName, StringComparison.OrdinalIgnoreCase));
        SaveAll();
    }

    /// <summary>
    /// Lấy tên mạng WiFi (SSID) đang kết nối, hoặc tên adapter nếu dùng Ethernet.
    /// </summary>
    public static string GetCurrentNetworkName()
    {
        try
        {
            // Dùng netsh để lấy SSID WiFi hiện tại
            var proc = new Process();
            proc.StartInfo.FileName = "netsh";
            proc.StartInfo.Arguments = "wlan show interfaces";
            proc.StartInfo.UseShellExecute = false;
            proc.StartInfo.RedirectStandardOutput = true;
            proc.StartInfo.CreateNoWindow = true;
            proc.Start();
            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();

            foreach (var line in output.Split('\n'))
            {
                string trimmed = line.Trim();
                // "SSID" nhưng không phải "BSSID"
                if (trimmed.StartsWith("SSID") && !trimmed.StartsWith("BSSID"))
                {
                    int colonIdx = trimmed.IndexOf(':');
                    if (colonIdx >= 0)
                    {
                        string ssid = trimmed.Substring(colonIdx + 1).Trim();
                        if (!string.IsNullOrEmpty(ssid))
                            return ssid;
                    }
                }
            }
        }
        catch { }

        // Fallback: nếu không có WiFi → dùng Ethernet
        return "Ethernet";
    }
}
