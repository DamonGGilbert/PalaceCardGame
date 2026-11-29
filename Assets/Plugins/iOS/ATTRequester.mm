// Apple's App Tracking Transparency prompt, called from Scripts/Shop/IosTracking.cs (iPhone builds only).
#import <AppTrackingTransparency/AppTrackingTransparency.h>

typedef void (*ATTCallback)(int status);

extern "C"
{
    // 0 = not asked yet, 1 = restricted, 2 = denied, 3 = allowed. Doesn't prompt.
    int _ATT_GetStatus()
    {
        if (@available(iOS 14, *))
        {
            return (int)[ATTrackingManager trackingAuthorizationStatus];
        }
        return 3; // before iOS 14 there was no prompt
    }

    // Shows the prompt, then calls back on Unity's main thread with the answer.
    void _ATT_RequestPermission(ATTCallback callback)
    {
        if (@available(iOS 14, *))
        {
            [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status)
            {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (callback) callback((int)status);
                });
            }];
        }
        else
        {
            if (callback) callback(3);
        }
    }
}
