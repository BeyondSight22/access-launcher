import appModuleHandler
import globalPluginHandler


class GlobalPlugin(globalPluginHandler.GlobalPlugin):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        appModuleHandler.registerExecutableWithAppModule(
            "access launcher", "accesslauncherbraille")

    def terminate(self, *args, **kwargs):
        super().terminate(*args, **kwargs)
        appModuleHandler.unregisterExecutable("access launcher")
