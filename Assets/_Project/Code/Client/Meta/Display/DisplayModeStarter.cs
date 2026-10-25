using System;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Meta.Display
{
    // Unity restores the last window mode from the registry; until the settings screen stores a mode,
    // every launch opens borderless fullscreen at the monitor resolution. Explicit -screen-* arguments still win.
    public sealed class DisplayModeStarter : IInitializable
    {
        private const string SCREEN_ARGUMENT_PREFIX = "-screen-";

        public void Initialize()
        {
            bool isWindowChosenElsewhere = Application.isEditor || Application.isBatchMode || HasScreenArgument(Environment.GetCommandLineArgs());

            if (isWindowChosenElsewhere)
                return;

            UnityEngine.Display monitor = UnityEngine.Display.main;
            Screen.SetResolution(monitor.systemWidth, monitor.systemHeight, FullScreenMode.FullScreenWindow);
        }

        private bool HasScreenArgument(string[] arguments)
        {
            foreach (string argument in arguments)
            {
                if (argument.StartsWith(SCREEN_ARGUMENT_PREFIX, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
