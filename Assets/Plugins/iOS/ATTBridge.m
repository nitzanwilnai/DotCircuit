#import <AppTrackingTransparency/AppTrackingTransparency.h>

extern void UnitySendMessage(const char *, const char *, const char *);

void _RequestTrackingAuthorization() {
    if (@available(iOS 14, *)) {
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            NSString *statusStr;
            switch (status) {
                case ATTrackingManagerAuthorizationStatusAuthorized:
                    statusStr = @"authorized";
                    break;
                case ATTrackingManagerAuthorizationStatusDenied:
                    statusStr = @"denied";
                    break;
                case ATTrackingManagerAuthorizationStatusRestricted:
                    statusStr = @"restricted";
                    break;
                case ATTrackingManagerAuthorizationStatusNotDetermined:
                    statusStr = @"notDetermined";
                    break;
                default:
                    statusStr = @"unknown";
                    break;
            }
            // Dispatch back to main thread for Unity
            dispatch_async(dispatch_get_main_queue(), ^{
                UnitySendMessage("ATTHelper", "OnTrackingResponse", [statusStr UTF8String]);
            });
        }];
    } else {
        // iOS < 14 — no ATT needed, proceed immediately
        dispatch_async(dispatch_get_main_queue(), ^{
            UnitySendMessage("ATTHelper", "OnTrackingResponse", "notRequired");
        });
    }
}
