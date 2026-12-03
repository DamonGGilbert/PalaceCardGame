// Small iPhone helpers called from Scripts/App/NativeShare.cs and Scripts/App/RatePrompt.cs (iPhone builds only):
// the share sheet (send the join code by Messages, WhatsApp...) and Apple's own "rate this app" box.
#import <UIKit/UIKit.h>
#import <StoreKit/StoreKit.h>

extern UIViewController* UnityGetGLViewController();

extern "C"
{
    void _Shedhead_Share(const char* text)
    {
        if (text == NULL) return;
        NSString* message = [NSString stringWithUTF8String:text];
        UIViewController* root = UnityGetGLViewController();
        if (root == nil) return;
        UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:@[message] applicationActivities:nil];
        // iPads show the sheet as a pop-over, which needs somewhere to point.
        if (sheet.popoverPresentationController != nil)
        {
            sheet.popoverPresentationController.sourceView = root.view;
            sheet.popoverPresentationController.sourceRect = CGRectMake(root.view.bounds.size.width / 2, root.view.bounds.size.height / 2, 1, 1);
            sheet.popoverPresentationController.permittedArrowDirections = 0;
        }
        [root presentViewController:sheet animated:YES completion:nil];
    }

    // Apple decides whether the box actually appears (at most three times a year per person).
    void _Shedhead_RequestReview()
    {
        if (@available(iOS 14, *))
        {
            UIWindowScene* scene = UnityGetGLViewController().view.window.windowScene;
            if (scene != nil) { [SKStoreReviewController requestReviewInScene:scene]; return; }
        }
        [SKStoreReviewController requestReview];
    }
}
