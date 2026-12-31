namespace UserPortal.Web.Models;

/// <summary>
/// The stored status of a goal. "Overdue" is not stored; it is worked out from the expiry date.
/// </summary>
public enum GoalStatus
{
    /// <summary>New or in progress (shown as Overdue once the expiry date has passed).</summary>
    Active = 0,

    /// <summary>Done; shown in the Completed column.</summary>
    Completed = 1
}
