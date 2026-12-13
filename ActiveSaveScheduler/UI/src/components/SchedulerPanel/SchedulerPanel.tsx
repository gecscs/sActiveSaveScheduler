
import React from "react";
import { trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Portal, Button } from "cs2/ui";

import { CHANNEL, panelOpen$ } from "../../bindings";
import { usePanelDrag } from "./usePanelDrag";
import * as styles from "./SchedulerPanel.module.scss";

const TITLE_KEY = "ActiveSaveScheduler.UI.Title";
const CLOSE_KEY = "ActiveSaveScheduler.UI.ClosePanel";

const SchedulerPanel = () => {
    const localization = useLocalization();
    const open = useValue(panelOpen$);

    const {
        panelRef,
        offset,
        handleDragStart
    } = usePanelDrag();

    if (!open) {
        return null;
    }

    return (
        <Portal>
            <div
                ref={panelRef}
                className={styles.panel}
                style={{
                    transform: `translate3d(${offset.x}px, ${offset.y}px, 0)`
                }}
            >
                <div
                    className={styles.header}
                    onMouseDown={handleDragStart}
                >
                    <span className={styles.title}>
                        {localization.translate(TITLE_KEY) ?? TITLE_KEY}
                    </span>

                    <Button
                        variant="icon"
                        onSelect={() => trigger(CHANNEL, "TogglePanel")}
                    >
                        {localization.translate(CLOSE_KEY) ?? CLOSE_KEY}
                    </Button>
                </div>

                <div className={styles.body} />
            </div>
        </Portal>
    );
};

export default SchedulerPanel;
