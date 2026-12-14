package com.chibirealms.game;
import android.content.Context;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import java.security.KeyStore;
import javax.crypto.*;
import javax.crypto.spec.GCMParameterSpec;

public final class GuestVault
{
    private static final String ALIAS = "ChibiRealmsGuestV1";
    private static synchronized SecretKey key() throws Exception
    {
        KeyStore store = KeyStore.getInstance("AndroidKeyStore");
        store.load(null);
        if (store.containsAlias(ALIAS))
            return (SecretKey)store.getKey(ALIAS, null);
        KeyGenerator gen = KeyGenerator.getInstance("AES", "AndroidKeyStore");
        gen.init(new KeyGenParameterSpec.Builder(ALIAS, KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                     .setBlockModes("GCM")
                     .setEncryptionPaddings("NoPadding")
                     .build());
        return gen.generateKey();
    }
    public static void write(Context context, String scope, String value) throws Exception
    {
        Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
        c.init(Cipher.ENCRYPT_MODE, key());
        String data =
            Base64.encodeToString(c.getIV(), 2) + "." + Base64.encodeToString(c.doFinal(value.getBytes("UTF-8")), 2);
        if (!context.getSharedPreferences(ALIAS, 0).edit().putString(scope, data).commit())
            throw new java.io.IOException();
    }
    public static String read(Context context, String scope) throws Exception
    {
        String data = context.getSharedPreferences(ALIAS, 0).getString(scope, null);
        if (data == null)
            return "";
        String[] parts = data.split("\\.");
        Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
        c.init(Cipher.DECRYPT_MODE, key(), new GCMParameterSpec(128, Base64.decode(parts[0], 2)));
        return new String(c.doFinal(Base64.decode(parts[1], 2)), "UTF-8");
    }
}
