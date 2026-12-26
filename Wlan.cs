// Reads the WiFi profiles Windows already has saved, using the Windows WLAN API.
// Everything stays in memory: no file is written and nothing is sent anywhere.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class Wlan
{
    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint version, IntPtr reserved, out uint negotiated, out IntPtr handle);
    [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr handle, IntPtr reserved);
    [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);
    [DllImport("wlanapi.dll")] static extern int WlanGetProfileList(IntPtr handle, ref Guid iface, IntPtr reserved, out IntPtr list);
    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
    static extern int WlanGetProfile(IntPtr handle, ref Guid iface, string name, IntPtr reserved, out IntPtr xml, ref uint flags, out uint access);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr memory);

    const uint PLAINTEXT_KEY = 4;

    // One XML document per saved network
    public static List<string> Profiles()
    {
        var result = new List<string>();
        uint negotiated; IntPtr handle;
        int code = WlanOpenHandle(2, IntPtr.Zero, out negotiated, out handle);
        if (code != 0) throw new InvalidOperationException("The WiFi service is not available (error " + code + ").");
        try
        {
            IntPtr interfaces;
            code = WlanEnumInterfaces(handle, IntPtr.Zero, out interfaces);
            if (code != 0) throw new InvalidOperationException("Could not list WiFi adapters (error " + code + ").");
            try
            {
                int adapters = Marshal.ReadInt32(interfaces);
                if (adapters == 0) throw new InvalidOperationException("No WiFi adapter found. Turn WiFi on and try again.");
                for (int i = 0; i < adapters; i++)
                {
                    // Each entry: GUID (16), description (512), state (4)
                    var guid = (Guid)Marshal.PtrToStructure(IntPtr.Add(interfaces, 8 + i * 532), typeof(Guid));
                    IntPtr profiles;
                    if (WlanGetProfileList(handle, ref guid, IntPtr.Zero, out profiles) != 0) continue;
                    try
                    {
                        int count = Marshal.ReadInt32(profiles);
                        for (int p = 0; p < count; p++)
                        {
                            // Each entry: name (512), flags (4)
                            string name = Marshal.PtrToStringUni(IntPtr.Add(profiles, 8 + p * 516));
                            uint flags = PLAINTEXT_KEY, access; IntPtr xml;
                            if (WlanGetProfile(handle, ref guid, name, IntPtr.Zero, out xml, ref flags, out access) != 0) continue;
                            result.Add(Marshal.PtrToStringUni(xml));
                            WlanFreeMemory(xml);
                        }
                    }
                    finally { WlanFreeMemory(profiles); }
                }
            }
            finally { WlanFreeMemory(interfaces); }
        }
        finally { WlanCloseHandle(handle, IntPtr.Zero); }
        return result;
    }
}
