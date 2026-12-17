namespace SpareParts.Desktop.Wpf.ViewModels
{
    public enum WhatsAppReplyState
    {
        /// <summary>They never wrote to the shop.</summary>
        Never,

        /// <summary>Their last message is more than 24 hours old.</summary>
        Closed,

        /// <summary>Three hours or less are left.</summary>
        Low,

        Open
    }
}
