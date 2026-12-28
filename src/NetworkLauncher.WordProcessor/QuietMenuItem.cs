using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace AccessLauncher;

// Menu item whose automation peer reports no position in set,
// so NVDA speaks the item's name only instead of "Paste 3 of
// 3" (Kenneth, 2026-12-27). If a screen reader still counts
// siblings itself, the name is still first and plain.
public sealed class QuietMenuItem : MenuItem
{
    protected override AutomationPeer OnCreateAutomationPeer() =>
        new QuietMenuItemPeer(this);

    private sealed class QuietMenuItemPeer : MenuItemAutomationPeer
    {
        public QuietMenuItemPeer(MenuItem owner) : base(owner)
        {
        }

        protected override int GetPositionInSetCore() => -1;

        protected override int GetSizeOfSetCore() => -1;
    }
}
