using Game.UI.Editor;
using Unity.Entities;

namespace ActiveSaveScheduler.Systems
{
    /// <summary>
    /// Adds the reminder panel to the native Editor toolbar without taking
    /// ownership of an Editor panel or a placement/editing tool.
    /// </summary>
    public sealed class SchedulerEditorTool : EditorTool
    {
        public const string ToolId = "ActiveSaveScheduler_EditorReminders";

        private readonly World m_World;
        private bool m_IsActive;

        public SchedulerEditorTool(World world) : base(world)
        {
            m_World = world;
            id = ToolId;
            icon = "coui://ui-mods/images/active-save-scheduler-btn-icon-white.svg";
        }

        protected override bool IsActive()
        {
            return m_IsActive;
        }

        protected override void OnEnable()
        {
            m_IsActive = true;
            m_World.GetExistingSystemManaged<SchedulerUISystem>()?
                .SetPanelOpenFromEditorTool(true);
        }

        protected override void OnDisable()
        {
            m_IsActive = false;
            m_World.GetExistingSystemManaged<SchedulerUISystem>()?
                .SetPanelOpenFromEditorTool(false);
        }
    }
}
