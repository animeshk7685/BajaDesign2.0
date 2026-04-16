#import <UIKit/UIKit.h>

extern "C" {
    void ShowIOSPasskeyDialog(const char* title) {
        dispatch_async(dispatch_get_main_queue(), ^{
            UIAlertController* alert = [UIAlertController alertControllerWithTitle:[NSString stringWithUTF8String:title]
                                                                           message:@"Enter Passkey"
                                                                    preferredStyle:UIAlertControllerStyleAlert];
            [alert addTextFieldWithConfigurationHandler:nil];

            UIAlertAction* ok = [UIAlertAction actionWithTitle:@"OK" style:UIAlertActionStyleDefault handler:^(UIAlertAction* action) {
                UITextField* field = alert.textFields.firstObject;
                NSString* input = field.text;
                const char* utf8 = [input UTF8String];
                UnitySendMessage("SPODBridge", "OnIOSPasskeyEntered", utf8); // Call Unity
            }];

            UIAlertAction* cancel = [UIAlertAction actionWithTitle:@"Cancel" style:UIAlertActionStyleCancel handler:nil];
            [alert addAction:ok];
            [alert addAction:cancel];

            UIViewController* root = [UIApplication sharedApplication].keyWindow.rootViewController;
            [root presentViewController:alert animated:YES completion:nil];
        });
    }
}
