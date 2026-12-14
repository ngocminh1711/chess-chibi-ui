#import <Foundation/Foundation.h>
#import <Security/Security.h>
static NSDictionary *query(const char *scope)
{
    return @{
        (__bridge id)kSecClass : (__bridge id)kSecClassGenericPassword,
        (__bridge id)kSecAttrService : @"ChibiRealmsGuestV1",
        (__bridge id)kSecAttrAccount : [NSString stringWithUTF8String:scope]
    };
}
extern "C" char *GuestRead(const char *scope)
{
    NSMutableDictionary *q = [query(scope) mutableCopy];
    q[(__bridge id)kSecReturnData] = @YES;
    CFTypeRef item = NULL;
    OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)q, &item);
    if (status == errSecItemNotFound)
        return strdup("");
    if (status != errSecSuccess)
        return NULL;
    NSString *value = [[NSString alloc] initWithData:(__bridge NSData *)item encoding:NSUTF8StringEncoding];
    CFRelease(item);
    return strdup(value.UTF8String);
}
extern "C" int GuestWrite(const char *scope, const char *value)
{
    NSMutableDictionary *q = [query(scope) mutableCopy];
    NSDictionary *attrs = @{
        (__bridge id)kSecValueData : [[NSString stringWithUTF8String:value] dataUsingEncoding:NSUTF8StringEncoding],
        (__bridge id)kSecAttrAccessible : (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
    };
    OSStatus status = SecItemUpdate((__bridge CFDictionaryRef)q, (__bridge CFDictionaryRef)attrs);
    if (status != errSecItemNotFound)
        return status;
    [q addEntriesFromDictionary:attrs];
    return SecItemAdd((__bridge CFDictionaryRef)q, NULL);
}
