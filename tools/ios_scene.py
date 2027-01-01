"""Connect the Unity 6000.3.0f1 iOS player to its single UIKit window scene."""

import plistlib
import sys
from pathlib import Path


DELEGATE = """
// Single-window iPhone/iPad game. Unity owns the renderer and pause state.
@interface CrimsonSceneDelegate : UIResponder <UIWindowSceneDelegate>
@property(nonatomic, strong) UIWindow *window;
@end

@implementation CrimsonSceneDelegate
- (void)scene:(UIScene *)scene willConnectToSession:(UISceneSession *)session
      options:(UISceneConnectionOptions *)options
{
    if (![scene isKindOfClass:UIWindowScene.class]) return;
    UnityAppController *controller = GetAppController();
    [controller crimsonConnectWindow:(UIWindowScene *)scene];
    self.window = controller.window;
}
- (void)sceneDidBecomeActive:(UIScene *)scene
{
    [GetAppController() applicationDidBecomeActive:UIApplication.sharedApplication];
}
- (void)sceneWillResignActive:(UIScene *)scene
{
    [GetAppController() applicationWillResignActive:UIApplication.sharedApplication];
}
- (void)sceneDidEnterBackground:(UIScene *)scene
{
    [GetAppController() applicationDidEnterBackground:UIApplication.sharedApplication];
}
- (void)sceneWillEnterForeground:(UIScene *)scene
{
    [GetAppController() applicationWillEnterForeground:UIApplication.sharedApplication];
}
@end
"""

CONNECT = """    // UIKit supplies the window scene after application launch.
    return YES;
}

- (void)crimsonConnectWindow:(UIWindowScene *)scene
{
    if (_window != nil)
    {
        _window.windowScene = scene;
        [_window makeKeyAndVisible];
        return;
    }
    _window = [[UIWindow alloc] initWithWindowScene:scene];
    [self initUnityWithApplication:UIApplication.sharedApplication];
}"""


def adapt(project):
    info = project / "Info.plist"
    source = project / "Classes" / "UnityAppController.mm"
    settings = plistlib.loads(info.read_bytes())
    # Newer Unity players with native scene support own their entire lifecycle.
    if "UIApplicationSceneManifest" in settings:
        return
    code = source.read_text()
    launch = "    [self initUnityWithApplication: application];\n    return YES;\n}"
    window = "    _window = [[UIWindow alloc] initWithWindowScene: [self pickStartupWindowScene: application.connectedScenes]];"
    if code.count(launch) != 1 or code.count(window) != 1:
        raise RuntimeError("Unexpected UnityAppController. Check scene initialization before shipping.")
    code = code.replace(launch, CONNECT).replace(window, "    if (!_window) " + window.strip())
    settings["UIApplicationSceneManifest"] = {
        "UIApplicationSupportsMultipleScenes": False,
        "UISceneConfigurations": {
            "UIWindowSceneSessionRoleApplication": [{
                "UISceneConfigurationName": "CrimsonCampus",
                "UISceneClassName": "UIWindowScene",
                "UISceneDelegateClassName": "CrimsonSceneDelegate",
            }]
        },
    }
    source.write_text(code + "\n" + DELEGATE)
    info.write_bytes(plistlib.dumps(settings, sort_keys=False))


if __name__ == "__main__":
    adapt(Path(sys.argv[1]))
