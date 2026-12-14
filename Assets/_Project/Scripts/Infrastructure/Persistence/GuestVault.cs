using System;
using System.Runtime.InteropServices;
using UnityEngine;
namespace ChibiRealms.Infrastructure
{
internal static class GuestVault
{
#if UNITY_ANDROID && !UNITY_EDITOR
    private static T WithContext<T>(Func<AndroidJavaClass, AndroidJavaObject, T> run)
    {
        using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var context = unity.GetStatic<AndroidJavaObject>("currentActivity");
        using var vault = new AndroidJavaClass("com.chibirealms.game.GuestVault");
        return run(vault, context);
    }
    internal static string Read(string scope) => WithContext((v, c) => v.CallStatic<string>("read", c, scope));
    internal static void Write(string scope, string token) => WithContext((v, c) =>
                                                                          {
                                                                              v.CallStatic("write", c, scope, token);
                                                                              return true;
                                                                          });
#elif UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern string GuestRead(string scope);
    [DllImport("__Internal")]
    private static extern int GuestWrite(string scope, string token);
    internal static string Read(string scope) => GuestRead(scope) ??
                                                 throw new InvalidOperationException("Keychain unavailable");
    internal static void Write(string scope, string token)
    {
        if (GuestWrite(scope, token) != 0)
            throw new InvalidOperationException("Keychain unavailable");
    }
#else
    private static readonly System.Collections.Generic.Dictionary<string, string> sessions =
        new System.Collections.Generic.Dictionary<string, string>();
    internal static string Read(string scope) => sessions.TryGetValue(scope, out var token) ? token : "";
    internal static void Write(string scope, string token) => sessions[scope] = token;
#endif
}
}
