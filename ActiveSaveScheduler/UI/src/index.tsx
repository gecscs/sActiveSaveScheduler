import React from "react";
import { trigger } from "cs2/api";
import type { ModRegistrar } from "cs2/modding";
import { Button, Tooltip } from "cs2/ui";
import { useLocalization } from "cs2/l10n";
import { preloadImages } from "cs2/utils";

import { CHANNEL } from "./bindings";
import SchedulerPanel from "./components/SchedulerPanel/SchedulerPanel";
import icon from "./active-save-scheduler-btn-icon-white.svg";

// The Editor toolbar requests the same image through the ui-mods host.
preloadImages(["coui://ui-mods/images/active-save-scheduler-btn-icon-white.svg"]);

const OPEN_KEY = "ActiveSaveScheduler.UI.OpenPanel";

let nativePanelClass = "";

const Launcher = () => {
    const localization = useLocalization();
    const label = localization.translate(OPEN_KEY) ?? OPEN_KEY;

    return (
        <Tooltip tooltip={label}>
            <Button
                variant="floating"
                src={icon}
                onSelect={() => trigger(CHANNEL, "TogglePanel")}
            />
        </Tooltip>
    );
};

const register: ModRegistrar = (registry) => {
    const base = registry.registry.get(
        "game-ui/common/panel/panel.module.scss"
    ) as Record<string, string> | undefined;

    const theme = registry.registry.get(
        "game-ui/common/panel/themes/default.module.scss"
    ) as Record<string, string> | undefined;

    nativePanelClass = [
        base?.panel,
        theme?.panel
    ].filter(Boolean).join(" ");

    registry.append("GameTopRight", Launcher);

    // registry.append("Game", () => (
    //     <SchedulerPanel nativePanelClass={nativePanelClass} />
    // ));
    registry.append("Game", SchedulerPanel);

    // The Editor launcher is registered as a native EditorTool by SchedulerSystem.
    registry.append("Editor", SchedulerPanel);
};

export default register;