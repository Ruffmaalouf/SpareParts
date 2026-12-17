using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Changes only what is different, so the screen does not jump when a message comes in.</summary>
    internal static class WhatsAppListSync
    {
        public static void Apply<T>(ObservableCollection<T> shown, IReadOnlyList<T> wanted)
            where T : class
        {
            for (var index = 0; index < wanted.Count; index++)
            {
                if (index < shown.Count && ReferenceEquals(shown[index], wanted[index]))
                {
                    continue;
                }

                var place = IndexOf(shown, wanted[index], index + 1);
                if (place > index)
                {
                    shown.Move(place, index);
                }
                else
                {
                    shown.Insert(index, wanted[index]);
                }
            }

            while (shown.Count > wanted.Count)
            {
                shown.RemoveAt(shown.Count - 1);
            }
        }

        private static int IndexOf<T>(ObservableCollection<T> items, T item, int from)
            where T : class
        {
            for (var index = from; index < items.Count; index++)
            {
                if (ReferenceEquals(items[index], item))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
